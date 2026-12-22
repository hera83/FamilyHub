using System.Diagnostics;
using System.Net;
using System.Text.Json;
using web.Data.Models;
using web.Infrastructure.Time;
using web.Managers.MealPlanAi.Dtos;
using web.Managers.MealPlanAi.Rules;
using web.Managers.MealPlans.Rules;
using web.Managers.Recipes.Dtos;
using web.Managers.Recipes.Rules;
using web.Repositories.Dinners.Dtos;
using web.Repositories.Dinners.Interfaces;
using web.Repositories.MealPlanPreferences.Interfaces;
using web.Repositories.RecipeBookSnapshots.Dtos;
using web.Services.Mambeno.Dtos;
using web.Services.Mambeno.Interface;
using web.Services.OpenAIService.Dtos;
using web.Services.OpenAIService.Interfaces;

namespace web.Managers.MealPlanAi;

/// <summary>
/// The agent: given a week, the model searches for dishes (<c>search_recipes</c>), hands in a proposal (<c>submit_plan</c>), and the code
/// checks it against the rules (<see cref="AiPlanValidation"/>). A valid proposal is then judged against the family's wishes by a
/// second call. The agent tries again until both are met, within <see cref="MealPlanAiRules.MaxCalls"/> calls and
/// <see cref="MealPlanAiRules.MaxDuration"/>; then the best valid proposal is used. Nothing is saved here.
/// </summary>
public sealed partial class MealPlanAiManager
{
    // One job at a time: the AI server answers one at a time anyway, and the status is one value.
    private readonly SemaphoreSlim agentGate = new(1, 1);

    private volatile AiPlanStatus status = AiPlanStatus.Idle;

    public AiPlanStatus Status => status;

    public async Task<AiPlanResult> ProposeAsync(AiPlanJob job, IReadOnlyList<RecipeDto> book, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(job);
        ArgumentNullException.ThrowIfNull(book);
        var monday = MealPlanRules.WeekStart(job.Week);
        var cleaned = job with { Settings = job.Settings.Normalized(), Ingredients = MealPlanAiRules.CleanIngredients(job.Ingredients) };
        var run = new AgentRun(this, cleaned, monday, book);

        await agentGate.WaitAsync(cancellationToken);
        var stopwatch = Stopwatch.StartNew();
        AiPlanResult result;
        try
        {
            SetStatus(new AiPlanStatus { Week = monday, Trigger = job.Trigger, Phase = AiPlanPhase.Preparing });
            result = await run.RunAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            SetStatus(new AiPlanStatus { Week = monday, Trigger = job.Trigger, Calls = run.Calls });
            throw;
        }
        catch (Exception ex)
        {
            // A mistake in the code (or the database): the job ends without a proposal, and the screens stop showing it as running.
            logger.LogError(ex, "The meal plan AI proposal for the week of {Week} failed", monday);
            result = run.Result(AiPlanProblem.Failed);
        }
        finally
        {
            agentGate.Release();
        }

        result = result with { Elapsed = stopwatch.Elapsed };

        // Never the wishes, the ingredients, the task, the model's answers or titles: only numbers and yes/no.
        logger.LogInformation(
            "Meal plan AI proposal for the week of {Week} ({Trigger}): {Days} days to fill, {Calls} calls, {Seconds:0} s, {Tokens} tokens " +
            "(largest prompt {PromptTokens}), ingredients {HasIngredients}, proposal {HasProposal}, wishes met {WishesMet}, limit reached {Limit}, problem {Problem}",
            monday, job.Trigger, result.Days.Count, result.Calls, result.Elapsed.TotalSeconds, result.Tokens, run.LargestPrompt,
            run.HasIngredients, result.HasProposal, result.WishesMet, run.Limit, result.Problem);

        SetStatus(new AiPlanStatus { Week = monday, Trigger = job.Trigger, Calls = result.Calls, Problem = result.Problem });
        return result;
    }

    // The nested AgentRun cannot see the primary constructor's parameters.
    private IHubClock Clock => clock;

    private IDinnerRepository Dinners => dinnerRepository;

    private IMealPlanPreferenceRepository MealPlanPreferences => mealPlanPreferenceRepository;

    private ILogger Log => logger;

    private IOpenAIService NewAi() => ai();

    private IMambeno NewMambeno() => mambeno();

    private void SetStatus(AiPlanStatus next)
    {
        status = next;
        NotifyChanged();
    }

    /// <summary>Ends the job with a problem (the AI server or Mambeno failed). Caught by <see cref="AgentRun.RunAsync"/>.</summary>
    private sealed class AgentStopException(AiPlanProblem problem) : Exception(problem.ToString())
    {
        public AiPlanProblem Problem { get; } = problem;
    }

    /// <summary>One job: its conversation, what it has found and the best proposal so far.</summary>
    private sealed class AgentRun(MealPlanAiManager owner, AiPlanJob job, DateOnly monday, IReadOnlyList<RecipeDto> book)
    {
        private readonly Dictionary<int, MambenoRecipe?> mambenoRecipes = [];
        private readonly Dictionary<(string Query, int? MaxMinutes), int> mambenoPages = [];
        private List<ChatMessage> messages = [];
        private MealPlanAiSetup setup = new();
        private CancellationToken token;
        private IReadOnlyList<DateOnly> days = [];
        private IReadOnlyList<DinnerDto> weekDishes = [];
        private AiReusePlan reuse = new();
        private int? mambenoCategory;
        private AiPlanProposal? accepted;
        private (AiPlanProposal Proposal, IReadOnlyList<string> Problems, int Score)? best;
        private AiPlanProblem? stopped;

        public int Calls { get; private set; }

        /// <summary>The family wants ingredients used (the AI button's dialog): the task asks for them, and the review judges them.</summary>
        public bool HasIngredients => job.Ingredients.Length > 0;

        // The words of the ingredients: the matching ingredients come first on a dish's line, so the model can see them.
        private readonly IReadOnlyList<string> ingredientWords = AiRecipeLines.IngredientWords(job.Ingredients);

        // The book's recipes AI may take as new dishes: none when the family has switched the recipe book off. The whole book is
        // still used to know the dishes on the meal plan (the taken and the 12 weeks).
        private IReadOnlyList<RecipeDto> NewFromBook => job.Settings.UseRecipeBook ? book : [];

        public int Tokens { get; private set; }

        public int LargestPrompt { get; private set; }

        /// <summary>"calls" or "time" when a limit ended the job, else "no".</summary>
        public string Limit { get; private set; } = "no";

        public async Task<AiPlanResult> RunAsync(CancellationToken cancellationToken)
        {
            setup = owner.Setup;
            if (!setup.IsConfigured)
            {
                return Result(AiPlanProblem.NotConfigured);
            }

            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            limit.CancelAfter(MealPlanAiRules.MaxDuration);
            token = limit.Token;
            try
            {
                await PrepareAsync();
                if (days.Count > 0)
                {
                    await LoopAsync();
                }
            }
            catch (OperationCanceledException) when (limit.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
            {
                Limit = "time";
            }
            catch (AgentStopException stop)
            {
                stopped = stop.Problem;
            }

            return Finish();
        }

        /// <summary>The result without a proposal.</summary>
        public AiPlanResult Result(AiPlanProblem? problem) => new()
        {
            Week = monday,
            Days = days,
            Problem = problem,
            Calls = Calls,
            Tokens = Tokens,
        };

        // The meal plan around the week, the days to fill, the dishes to reuse and Mambeno's category for dinners.
        private async Task PrepareAsync()
        {
            var now = owner.Clock.Now;
            var today = owner.Clock.Today;
            var sunday = monday.AddDays(6);
            var from = AiReuse.WindowStart(today) < monday ? AiReuse.WindowStart(today) : monday;

            // To the end of the week after: a dish there is taken, so it never comes in two weeks in a row.
            var dishes = await owner.Dinners.GetRangeAsync(from, AiReuse.ReadThrough(monday).AddDays(1), token);
            weekDishes = [.. dishes.Where(d => d.Date >= monday && d.Date <= sunday)];
            days = AiPlanDays.ToFill(monday, weekDishes, today, TimeOnly.FromDateTime(now.DateTime));
            if (days.Count == 0)
            {
                return;
            }

            reuse = AiReuse.Plan(monday, dishes, book, today, job.Settings, days.Count, Random.Shared);
            var servings = MealPlanRules.ClampServings((await owner.MealPlanPreferences.GetAsync(token))?.Servings ?? 0);

            // Mambeno switched off: never asked, and without its category for dinners no search or recipe from it is used.
            if (job.Settings.UseMambeno)
            {
                var categories = await MambenoAsync((client, t) => client.GetAllCategoriesAsync(new GetAllCategoriesRequestDto(), t));
                mambenoCategory = Inspiration.CategoryFor(DinnerCourse.Main, categories.ToCategories());
                if (mambenoCategory is null)
                {
                    // Only dinners: without the category, a search would give desserts, cakes and drinks too, so Mambeno is left out.
                    owner.Log.LogWarning("Mambeno has no category for dinners, so the meal plan proposal uses no new dishes from Mambeno");
                }
            }

            var planned = weekDishes.Where(d => d.Course == DinnerCourse.Main).Select(d => (d.Date, d.Title)).ToList();
            var reuseLines = reuse.Offered.Select(c => AiRecipeLines.Line(c, RecipeOf(c), ingredientWords)).ToList();
            messages =
            [
                ChatMessage.System(AiPrompts.System),
                ChatMessage.User(AiPrompts.Task(monday, days, planned, servings, job.Settings.Wish, reuse.Needed, reuseLines,
                    searchBook: job.Settings.UseRecipeBook, searchMambeno: job.Settings.UseMambeno, ingredients: job.Ingredients)),
            ];
        }

        private async Task LoopAsync()
        {
            while (accepted is null)
            {
                if (Calls >= MealPlanAiRules.MaxCalls)
                {
                    Limit = "calls";
                    return;
                }

                Phase(AiPlanPhase.Searching);
                messages = AiPrompts.Compact(messages, MealPlanAiRules.MaxConversationCharacters);
                var answer = await AskAsync(new ChatRequest
                {
                    Model = setup.Model,
                    Messages = messages,
                    Tools = AiPrompts.Tools,
                    Temperature = MealPlanAiRules.AgentTemperature,
                });

                var message = answer.Choices.FirstOrDefault()?.Message;
                var toolCalls = (message?.ToolCalls ?? []).Where(c => c.Function is not null).ToList();
                if (toolCalls.Count == 0)
                {
                    // A small model sometimes writes the plan as text instead of calling the tool.
                    messages.Add(ChatMessage.Assistant(message?.Text ?? string.Empty));
                    messages.Add(ChatMessage.User(AiToolArguments.PlanInText(message?.Text) is { } plan
                        ? await SubmitAsync(plan)
                        : AiPrompts.UseTools));
                    continue;
                }

                // Every call needs an id for its answer: some servers leave it out.
                var calls = toolCalls.Select((c, i) => c with
                {
                    Id = string.IsNullOrWhiteSpace(c.Id) ? $"call_{Calls}_{i}" : c.Id,
                    Type = c.Type ?? "function",
                }).ToList();
                messages.Add(new ChatMessage { Role = "assistant", Content = message?.Text ?? string.Empty, ToolCalls = calls });
                foreach (var call in calls)
                {
                    var reply = accepted is not null
                        ? "Springes over: forslaget er allerede godkendt."
                        : call.Function!.Name switch
                        {
                            AiPrompts.SearchTool => await SearchAsync(call.Function.Arguments),
                            AiPrompts.SubmitTool => await SubmitAsync(call.Function.Arguments),
                            var other => AiPrompts.UnknownTool(other),
                        };
                    messages.Add(ChatMessage.Tool(call.Id!, reply));
                }
            }
        }

        private async Task<string> SearchAsync(string? arguments)
        {
            var (query, maxMinutes) = AiToolArguments.ReadSearch(arguments);
            var bookHits = AiRecipeLines.SearchBook(NewFromBook, query, maxMinutes);
            var mambenoHits = await SearchMambenoAsync(query, maxMinutes);
            var lines = AiRecipeLines.Results(bookHits, mambenoHits, NewFromBook, reuse, Random.Shared,
                MealPlanAiRules.BookSearchLines, MealPlanAiRules.SearchLines, ingredientWords);
            return AiPrompts.SearchResult(query, lines);
        }

        /// <summary>
        /// One page of Mambeno's dinners. A search seen before starts on a random page (of the first <see cref="MealPlanAiRules.MaxRandomPage"/>),
        /// so the weeks are not all alike; the first time, page 1 tells how many there are. Every recipe found is kept for the check.
        /// </summary>
        private async Task<IReadOnlyList<MambenoRecipe>> SearchMambenoAsync(string query, int? maxMinutes)
        {
            if (mambenoCategory is null)
            {
                return [];
            }

            var key = (query.ToLowerInvariant(), maxMinutes);
            var known = mambenoPages.TryGetValue(key, out var pages);
            var page = known ? RandomPage(pages) : 1;
            var found = await SearchMambenoPageAsync(query, maxMinutes, page);
            if (!known)
            {
                mambenoPages[key] = found.TotalPages;
                if (RandomPage(found.TotalPages) is var next && next != page)
                {
                    found = await SearchMambenoPageAsync(query, maxMinutes, next);
                }
            }

            foreach (var recipe in found.Items)
            {
                mambenoRecipes[recipe.Id] = recipe;
            }

            var items = found.Items.ToArray();
            Random.Shared.Shuffle(items);
            return items;
        }

        private static int RandomPage(int totalPages) =>
            totalPages > 1 ? Random.Shared.Next(1, Math.Min(totalPages, MealPlanAiRules.MaxRandomPage) + 1) : 1;

        private async Task<MambenoRecipePage> SearchMambenoPageAsync(string query, int? maxMinutes, int page)
        {
            var request = new MambenoQuery
            {
                Search = query,
                CategoryId = mambenoCategory,
                MaxTotalMinutes = maxMinutes,
                Page = page,
                PageSize = MealPlanAiRules.MambenoPageSize,
            }.ToRequest();
            return (await MambenoAsync((client, t) => client.SearchRecipesAsync(request, t))).ToPage();
        }

        private async Task<string> SubmitAsync(string? arguments)
        {
            Phase(AiPlanPhase.Checking);
            var (proposal, readErrors) = AiToolArguments.ReadPlan(arguments);
            var offered = reuse.Offered.Select(c => c.Key).ToHashSet();
            foreach (var key in proposal.Dishes.Select(d => d.Key).Where(k => k.Source == AiDishSource.Mambeno && !offered.Contains(k)).Distinct())
            {
                await FindMambenoAsync(key.Id);
            }

            // With ingredients, Genbrug is a ceiling: the ingredients go first.
            var check = AiPlanValidation.Check(proposal, days, reuse, FindTitle, reuseAtMost: HasIngredients);
            if (readErrors.Count > 0 || !check.IsValid)
            {
                return AiPrompts.Rejected([.. readErrors, .. check.Errors]);
            }

            if (job.Settings.Wish.Length == 0 && !HasIngredients)
            {
                accepted = proposal;
                return AiPrompts.Accepted;
            }

            // Kept as valid but not judged, so it is used if the review cannot be made (no call left, or the AI server stops answering).
            Keep(proposal, [], int.MaxValue);
            if (Calls >= MealPlanAiRules.MaxCalls)
            {
                return AiPrompts.Accepted;
            }

            Phase(AiPlanPhase.Reviewing);
            var review = await ReviewAsync(proposal);
            if (review is null || review.Met)
            {
                accepted = proposal;
                return AiPrompts.Accepted;
            }

            Keep(proposal, review.Problems, review.Problems.Count);
            return AiPrompts.WishesNotMet(review.Problems, wishes: job.Settings.Wish.Length > 0, ingredients: HasIngredients);
        }

        // The best valid proposal so far: the fewest wishes not met, the first of equals.
        private void Keep(AiPlanProposal proposal, IReadOnlyList<string> problems, int score)
        {
            if (best is not { } current || score < current.Score)
            {
                best = (proposal, problems, score);
            }
        }

        /// <summary>
        /// The model's judgement of the whole week (what was already planned and the proposal) against the wishes and the ingredients the
        /// family wants used (then with more of each dish's ingredients), as JSON with temperature 0. Null when the answer cannot be
        /// read: the proposal keeps the rules, so it is used.
        /// </summary>
        private async Task<AiWishReview?> ReviewAsync(AiPlanProposal proposal)
        {
            var week = weekDishes.Where(d => d.Course == DinnerCourse.Main)
                .Select(d => (d.Date, d.RecipeFrom(FindBook) is { } recipe ? AiRecipeLines.Describe(recipe, HasIngredients) : d.Title))
                .Concat(proposal.Dishes.Select(d => Planned(d) is var dish && dish.Recipe is { } recipe
                    ? (d.Date, AiRecipeLines.Describe(recipe, HasIngredients))
                    : (d.Date, dish.Title)))
                .ToList();
            var answer = await AskAsync(new ChatRequest
            {
                Model = setup.Model,
                Messages = [ChatMessage.System(AiPrompts.ReviewSystem), ChatMessage.User(AiPrompts.ReviewTask(job.Settings.Wish, week, job.Ingredients))],
                Temperature = 0,
                ResponseFormat = new ResponseFormatDto { Type = "json_schema", JsonSchema = AiPrompts.ReviewSchema },
            });

            var text = answer.Text ?? string.Empty;
            var start = text.IndexOf('{');
            var end = text.LastIndexOf('}');
            try
            {
                return start >= 0 && end > start ? JsonSerializer.Deserialize<AiWishReview>(text[start..(end + 1)]) : null;
            }
            catch (JsonException)
            {
                // Never the answer itself.
                owner.Log.LogInformation("The AI server's judgement of the wishes could not be read, so the valid proposal is used");
                return null;
            }
        }

        private AiPlanResult Finish()
        {
            if (accepted is { } proposal)
            {
                return Result(null) with { Dishes = Planned(proposal), WishesMet = true };
            }

            if (best is { } kept)
            {
                return Result(null) with { Dishes = Planned(kept.Proposal), WishesMet = false, WishProblems = kept.Problems };
            }

            return Result(days.Count == 0 ? stopped : stopped ?? AiPlanProblem.NoValidPlan);
        }

        private IReadOnlyList<AiPlannedDish> Planned(AiPlanProposal proposal) =>
            [.. proposal.Dishes.OrderBy(d => d.Date).Select(Planned)];

        /// <summary>
        /// The dish as the meal plan will keep it: the book's recipe, the recipe from Mambeno (the one saved with the dish before, for
        /// a reused one) or the family's own dish by its title. A recipe from Mambeno the book has (same title) is the book's
        /// (<see cref="Inspiration.FindInBook"/>), when AI may take from the book.
        /// </summary>
        private AiPlannedDish Planned(AiProposedDish dish)
        {
            if (reuse.Offered.FirstOrDefault(c => c.Key == dish.Key) is { } candidate)
            {
                if (candidate.Key.Source == AiDishSource.Own)
                {
                    return new AiPlannedDish(dish.Date, dish.Key, null, candidate.Title);
                }

                if (RecipeOf(candidate) is { } reused)
                {
                    return new AiPlannedDish(dish.Date, dish.Key, reused, reused.Title);
                }
            }

            if (dish.Key.Source == AiDishSource.Book)
            {
                var fromBook = FindBook(dish.Key.Id)!;
                return new AiPlannedDish(dish.Date, dish.Key, fromBook, fromBook.Title);
            }

            var recipe = mambenoRecipes[dish.Key.Id]!;
            if (Inspiration.FindInBook(recipe, NewFromBook) is { } own)
            {
                return new AiPlannedDish(dish.Date, AiDishKeys.Of(own), own, own.Title);
            }

            var planned = Inspiration.ToRecipe(recipe);
            return new AiPlannedDish(dish.Date, dish.Key, planned, planned.Title);
        }

        private RecipeDto? RecipeOf(AiReuseCandidate candidate) => candidate.Key.Source switch
        {
            AiDishSource.Book => FindBook(candidate.Key.Id),
            AiDishSource.Mambeno => candidate.MambenoRecipe,
            _ => null,
        };

        private RecipeDto? FindBook(int id) => book.FirstOrDefault(r => r.Id == id && r.MambenoId is null);

        // A new dish (one not offered for reuse, which the validation looks up itself): from the book only when AI may take from it and
        // only in its category for dinners, so the model cannot take a cake by its id. An own dish is only ever one offered for reuse.
        private string? FindTitle(AiDishKey key) => key.Source switch
        {
            AiDishSource.Book => NewFromBook.FirstOrDefault(r => r.Id == key.Id && r.MambenoId is null) is { } recipe && AiRecipeLines.IsDinner(recipe)
                ? recipe.Title
                : null,
            AiDishSource.Mambeno => mambenoRecipes.GetValueOrDefault(key.Id)?.Title,
            _ => null,
        };

        /// <summary>
        /// A recipe from Mambeno by its id (without servings, which would replace its picture), when the model knows an id it did not
        /// search for. Null when Mambeno does not have it, or it is not one of Mambeno's dinners – only dinners are suggested.
        /// </summary>
        private async Task<MambenoRecipe?> FindMambenoAsync(int id)
        {
            if (mambenoRecipes.TryGetValue(id, out var known))
            {
                return known;
            }

            if (mambenoCategory is null)
            {
                mambenoRecipes[id] = null;
                return null;
            }

            var recipe = await MambenoAsync(async (client, t) =>
            {
                try
                {
                    return (await client.GetRecipeByIdAsync(new GetRecipeByIdRequestDto { Id = id }, t)).TryToRecipe();
                }
                catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
                {
                    return null;
                }
            });
            recipe = recipe is not null && AiRecipeLines.IsMambenoDinner(recipe, mambenoCategory) ? recipe : null;
            mambenoRecipes[id] = recipe;
            return recipe;
        }

        /// <summary>One call to the model. A failure of the AI server ends the job (logged once, never the server's error body).</summary>
        private async Task<ChatResponse> AskAsync(ChatRequest request)
        {
            Calls++;
            owner.SetStatus(owner.status with { Calls = Calls });
            try
            {
                var answer = await owner.NewAi().ChatAsync(request, token);
                if (answer.Usage is { } usage)
                {
                    Tokens += usage.TotalTokens ?? (usage.PromptTokens ?? 0) + (usage.CompletionTokens ?? 0);
                    LargestPrompt = Math.Max(LargestPrompt, usage.PromptTokens ?? 0);
                }

                return answer;
            }
            catch (Exception ex) when (AiServerErrors.Translate(ex, token.IsCancellationRequested) is { } problem)
            {
                owner.Log.LogWarning(ex, "The AI server failed during a meal plan proposal ({Problem})", problem);
                throw new AgentStopException(problem == AiServerProblem.Offline ? AiPlanProblem.AiOffline : AiPlanProblem.Failed);
            }
        }

        /// <summary>One call to Mambeno with its own timeout (Mambeno:RequestTimeoutSeconds). A failure ends the job (logged once).</summary>
        private async Task<T> MambenoAsync<T>(Func<IMambeno, CancellationToken, Task<T>> call)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(setup.Mambeno.RequestTimeout);
            try
            {
                return await call(owner.NewMambeno(), timeout.Token);
            }
            catch (Exception ex) when (MambenoErrors.Translate(ex, token.IsCancellationRequested) is { } failure)
            {
                owner.Log.LogWarning(failure, "Mambeno failed during a meal plan proposal ({Problem}, {StatusCode})",
                    failure.Problem, (int?)failure.UpstreamStatusCode);
                throw new AgentStopException(failure.Problem == MambenoProblem.Offline ? AiPlanProblem.MambenoOffline : AiPlanProblem.Failed);
            }
        }

        private void Phase(AiPlanPhase phase)
        {
            if (owner.status.Phase != phase)
            {
                owner.SetStatus(owner.status with { Phase = phase });
            }
        }
    }
}
