# MealPlans (manager)

**Formål:** Familiens madplan: ugens middage med forret, hovedret og dessert, og hvor mange familien laver mad til. Delt mellem alle skærme (singleton) med `event Action? Changed`.
**Brug det når:** opgaven handler om at planlægge, flytte eller fjerne en middag, om antal personer, om retter, familien har fået før, eller om madplanens regler (uger, aftenens middag, retternes rækkefølge).
**Brug det ikke til:** opskrifterne selv (manageren `Recipes`) eller indkøbslisten (manageren `ShoppingLists`).
**Bruger:** `repositories/Dinners/` (`IDinnerRepository`) og `repositories/MealPlanPreferences/` (`IMealPlanPreferenceRepository`).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `Servings` | Hvor mange familien laver mad til (1-20, standard 4). Indkøbslisten, rettens dialog, den udskrevne opskrift og forhåndsvisningen af en ret fra Mambeno regner mængderne om til det med `RecipeMath`. |
| `LoadAsync()` | Læser antallet fra `app.db`. Kaldes én gang i `Program.cs` ved opstart. Intet gemt = 4. |
| `SetServingsAsync(int count)` | Gemmer antallet inden for 1-20 og returnerer det gemte. Sender `Changed`. Bruges af **Madplan-indstillinger**. |
| `SetDayServingsAsync(DateOnly date, int servings)` | Antal personer for én dags middag (alle dagens retter), fx "kun 4 i dag". Inden for 1-20. Familiens eget antal gemmes som `null`, så dagen følger familien igen. `false` (og intet gemt), når dagen ingen retter har. Sender `Changed`. |
| `GetDishesAsync(DateOnly from, DateOnly toExclusive)` | Retterne i perioden pr. dag i menu-rækkefølge (forret, hovedret, dessert). Dage uden retter er udeladt. |
| `GetEatenAsync(DateOnly today)` | »Fået før«: én `EatenDish` (`Dtos/`) pr. ret på madplanen fra 3 måneder før `today` til og med i går (dagens og de kommende retter er ikke spist endnu) med titel, sidste dag, antal dage og bogens id eller Mambenos gemte opskrift. Senest spist først. Som gemt: **Vælg ret** slår dem op i opskriftsbogen med `DinnerHistory.Resolve`. Madplanens egne retter er historikken, så intet andet gemmes. |
| `PlanRecipeAsync(DateOnly date, DinnerCourse course, RecipeDto recipe)` | Planlægger en opskrift som dagens ret. Erstatter retten, hvis den var planlagt. En opskrift fra Mambeno (`MambenoId` sat) gemmes hel med retten (`MambenoRecipe`, ingen `RecipeId`) i stedet for at blive kopieret ind i opskriftsbogen. |
| `FillEmptyDaysAsync(IReadOnlyList<PlannedRecipe> recipes)` | AI-forslagenes udfyldning (`Dtos/PlannedRecipe`: dato, opskrift og titel): gemmer hver opskrift som dagens hovedret (uden opskrift en egen ret med titlen, renset som familiens egne retter), kun hvis dagen stadig ikke har en hovedret, når der gemmes. En dag, familien har udfyldt undervejs, røres ikke, og en forret eller dessert bliver stående. Den første opskrift pr. dato gælder. En ny hovedret får dagens antal personer (`ServingsWhenSaved`), og en opskrift fra Mambeno gemmes hel som i `PlanRecipeAsync`. Returnerer de gemte retter (til **Fortryd** på **Madplan**) og sender `Changed` én gang, hvis noget blev gemt. Kaldes af `MealPlanAiWorker`. |
| `RemoveIfUnchangedAsync(IReadOnlyList<DinnerDto> dishes)` | **Fortryd** efter AI-knappen: fjerner hver ret, der stadig står på sin dag og ret, som den blev gemt (`dish.IsSameDishAs`: samme opskrift og titel, antal personer tæller ikke). En ret, familien har ændret, flyttet eller fjernet siden, bliver stående. Returnerer, hvor mange der blev fjernet, og sender `Changed` én gang, hvis nogen blev. |
| `PlanTextAsync(DateOnly date, DinnerCourse course, string title)` | Planlægger familiens egen ret ("Rester"). `ArgumentException` uden tekst. |
| `RemoveAsync(DateOnly date, DinnerCourse course)` | Fjerner én ret med det samme og returnerer den til **Fortryd**, eller `null`. |
| `RestoreAsync(DinnerDto dish)` | **Fortryd**: lægger en fjernet ret tilbage. |
| `MoveAsync(DateOnly from, DateOnly to)` | Flytter hele dagens middag. Har den anden dag retter, bytter de to dage. Gemmes i én gemning. |

## Regler (`Rules/`)
- `MealPlanRules`: antal personer (`MinServings` 1, `MaxServings` 20, `DefaultServings` 4, `ClampServings` til et gemt antal, hvor 0 er "ikke valgt", og `ServingsText` "5 personer"), dagens antal (`dish.ServingsOr(family)`, `DayOverride`, `DayServings`, `ServingsWhenSaved` og `StoredDayServings`), `MaxTitleLength` (100) og `CleanTitle` til egne retter, uger (`WeekStart`, `WeekDays`, `WeekTitle`, `WeekDetail`), aftenens middag på forsiden (`ShowTonight` 06:00-19:00, `Headline`), flytning (`Move`), ledige retter (`FreeCourses`, `NextCourse`), opskriftsbogens kategori til en ret (`CategoryFor`) og extension-members på retten: `dish.IsFromRecipeBook`, `dish.IsFromMambeno`, `dish.IsSameDishAs(other)` (samme dag, ret, opskrift og titel, til **Fortryd** efter AI) og `dish.RecipeFrom(find)` (rettens opskrift: Mambenos, der er gemt med retten, ellers bogens opslået med `find`), som ugen, dialogen, forsidekortet og indkøbslisten bruger.
- `DinnerCourses`: rækkefølgen (`MenuOrder`), navnene (`Label`) og sortering (`Position`).
- `DinnerHistory`: »fået før« til **Vælg ret**. `MonthsBack` (3) og `Since(today)`, `Eaten(dishes, today)` (én pr. ret: bogens id, Mambenos id eller den egne rets titel uden forskel på store og små bogstaver og mellemrum, senest først), `Group(dishes)` (det samme uden datoer, så AI-forslagene kan bruge deres egne perioder), `Resolve(eaten, book)` (en ret fra Mambeno eller en egen ret med samme titel som en opskrift i bogen er bogens, som når en ret vælges fra Mambeno, en slettet opskrift falder væk, og to retter, der nu er den samme, lægges sammen), `Matching(eaten, search, categoryId, find)` (dem, der passer til en søgning: en opskrift som bogens søgning (`RecipeSearch.Matches`), en egen ret på titlen, og en af bogens kategorier viser kun bogens opskrifter. Intet uden søgning) og `OwnDish(eaten, title)` (samme egne ret, så **Brug »…«** ikke vises to gange).

## Faldgruber
- Skrivninger sker under én lås, så to skærme ikke blander deres flytninger. `FillEmptyDaysAsync` læser og gemmer under den samme lås, så en ret, familien sætter på, mens AI arbejder, aldrig overskrives.
- Dagens antal personer står på alle dagens retter (`DinnerDto.Servings`). En ny ret på dagen og **Skift ret** får dagens antal (`MealPlanRules.ServingsWhenSaved`), og en ret, der lægges tilbage med **Fortryd**, får det antal, resten af dagen har nu, eller sit eget, hvis den er dagens eneste. Flyt og byt tager antallet med menuen.
- Antallet ligger i hukommelsen efter `LoadAsync`. `ShoppingListManager` læser det selv fra repositoriet ved hver beregning (den kalder ikke en anden manager), så indkøbslisten bruger altid det gemte antal.
- `Changed` kan komme fra enhver tråd. Komponenter bruger `InvokeAsync`.
- En opskrift gemmes med sin titel (højst 200 tegn), så madplanen kan vise retten, selv om opskriften senere slettes i opskriftsbogen.
- »Fået før« læser madplanen, når **Vælg ret** åbnes, ikke ved hvert tastetryk. En fejl giver bare en liste uden stjerner (skærmen logger den). Retter slettes aldrig fra madplanen, så historikken er der også efter en genstart.
