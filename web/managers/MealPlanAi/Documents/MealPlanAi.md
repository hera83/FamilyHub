# MealPlanAi (manager)

**Formål:** AI-forslag på madplanen: familiens indstillinger (**AI-autoforslag**, **Ønsker til madplanen** og **Genbrug**), om AI-serveren og Mambeno er sat op, og om de svarer.
**Brug det når:** en skærm eller et baggrundsjob skal læse eller gemme AI-indstillingerne eller vide, om AI-forslagene kan bruges.
**Brug det ikke til:** madplanens retter og hvor mange familien laver mad til (`MealPlanManager`) eller opskrifterne (`RecipeManager`). Managers kalder ikke andre managers, så det, der skal bruge flere af dem, ligger i en worker eller en skærm.
**Bruger:** `repositories/MealPlanAiPreferences/` (den eneste, der skriver rækken), `services/OpenAIService/` (en ny service pr. kald via `Func<IOpenAIService>`, kun når den er sat op) og `services/Mambeno/` (en ny klient pr. kald via `Func<IMambeno>`).

## Metoder og egenskaber
| Medlem | Beskrivelse |
|---|---|
| `LoadAsync()` | Læser indstillingerne fra `app.db` ved opstart. Ingen række = slået fra, ingen ønsker og genbrug 2. |
| `Settings` | Familiens indstillinger (`MealPlanAiSettings`), altid inden for grænserne. |
| `SaveSettingsAsync(MealPlanAiSettings settings)` | Gemmer inden for grænserne (genbrug 0-7, ønsker trimmet og højst 500 tegn) og returnerer det gemte. Resten af rækken (hvor langt søndagens kørsel er nået) bevares. Sender `Changed`. Logger kun ja/nej og antal, aldrig ønskerne. |
| `Setup` | `MealPlanAiSetup`: om AI-serveren (`OpenAI`, gyldig efter `OpenAIOptions.IsValid`) og Mambeno (`MambenoSetup`) er sat op, og hvilken model madplanen bruger (`MealPlanAi:Model`, tom = `OpenAI:Model`). |
| `IsConfigured` | Begge er sat op. **Madplan-indstillinger** viser kun afsnittet **AI-forslag**, når den er sand. |
| `Health` | `MealPlanAiHealth`: hvornår serverne sidst blev spurgt, AI-serverens problem (`AiServerProblem`), om modellen findes, og Mambenos problem (`MambenoProblem`). Kun i hukommelsen. |
| `CheckAsync(bool force = false)` | Spørger AI-serveren om dens modeller (højst 10 sekunder) og Mambeno om kategorierne (kræver nøglen, timeout fra `Mambeno:RequestTimeoutSeconds`) på samme tid. Højst hvert 5. minut, medmindre `force`. Ikke sat op = intet kald. Kaster aldrig for en server, der ikke svarer. Svaret står i `Health`. Logger, når et problem er nyt, og når begge svarer igen. Sender `Changed`, når tilstanden ændres. |

## Regler (`Rules/`)
- `MealPlanAiSetup`: opsætningen ud fra `OpenAIOptions` og konfigurationen.
- `MealPlanAiRules`: grænserne (`MinReuse` 0, `MaxReuse` 7, `DefaultReuse` 2, `ReuseWeeks` 12, `MaxWishLength` 500), `CheckInterval`, `AiCheckTimeout`, `ReuseText` ("2 af 7 aftener", "Kun nye retter"), `CleanWish`, `HealthText` (InfoBoxens tekst) og extension members `settings.Normalized()`, `preference.ToSettings()` og `health.IsOk`.
- `AiServerErrors`: AI-serverens fejl som `AiServerProblem` (`Offline`, `Unauthorized`, `Failed`) med en kort dansk tekst. `OpenAIApiException.ErrorBody` logges aldrig.

Reglerne for et forslag håndhæves af koden, aldrig af modellen. Modellen vælger retter, og koden afviser et forslag, der bryder reglerne, med en forklaring, som agenten kan rette efter:

- `AiDishKeys`: en ret, som AI kan foreslå (`AiDishKey` med `AiDishSource` `Book` eller `Mambeno` og id'et dér), som tekst til modellen (`key.Text`: "bog:12", "mambeno:345") og tilbage (`TryParse`, også med andre store og små bogstaver, mellemrum eller en bindestreg). `Of(recipe)` og `Of(eatenDish)` (null for familiens egne retter, som AI aldrig foreslår).
- `AiPlanDays`: `ToFill(week, dishes, today, now)` er ugens dage uden hovedret, der ikke er spist endnu (fra i dag, i dag kun til kl. 19 som aftenens middag på forsiden). En dag med kun forret eller dessert udfyldes også. En uge, der er gået, har ingen.
- `AiReuse`: genbrug. `Plan(week, dishes, book, today, reuseCount, emptyDays, random)` giver en `AiReusePlan`:
  - Kandidater er opskrifter (bogens eller Mambenos), der var hovedret fra denne uges mandag minus 12 uger (`WindowStart`) til dagen før sidste uges mandag (`RecentFrom`). Familiens egne retter og opskrifter, bogen ikke har mere, kommer aldrig med. Samme ret kendes som i »fået før« (`DinnerHistory.Group` og `Resolve`).
  - Alt på madplanen fra sidste uges mandag til og med målugen er taget (`TakenKeys`, `TakenTitles`), også kommende uger, der allerede er planlagt, så ingen ret kommer to uger i træk.
  - Rækkefølgen er færrest dage først, så længst siden og så tilfældigt.
  - `Needed` er **Genbrug** minus ugens egne hovedretter fra de 12 uger (`AlreadyReused`), højst antallet af tomme dage og de kandidater, der er. Resten bliver nye retter.
  - `Offered` er de mindst valgte: dobbelt så mange som `Needed` (mindst 2 flere) eller alle.
  - `RecentKeys` og `RecentTitles` er de 12 ugers retter, som kun må bruges som en af `Offered`.
  - Madplanen skal læses fra `WindowStart(today)` til `ReadThrough(week)`.
- `AiPlanValidation`: `Check(proposal, days, reuse, findTitle)` giver en `AiPlanCheck` med fejlene som korte danske sætninger (dato med dagnavn og ISO-dato, fx "Tirsdag 2030-01-22 mangler en ret.") og antallet af genbrug. Forslaget (`AiPlanProposal` med en `AiProposedDish` pr. dag) skal have præcis én ret pr. dag, der skal udfyldes, og ingen andre dage. Hver ret skal findes (`findTitle`, eller fra `Offered`), præcis `Needed` skal være fra `Offered`, ingen anden ret må være taget eller fra de 12 uger (også på titlen), og ingen ret må stå to gange. `check.IsValid` er sand uden fejl.
- `AiSchedule`: søndagens kørsel. `RunAt` (06:00 i husstandens tid), `LatestSunday(now, zone)` (den seneste søndag, hvor kl. 6 er passeret, og den søndag, der markeres som kørt, når **AI-autoforslag** slås til), `Due(now, zone, lastRun)` (søndagen, der skal køres for, eller null. En søndag, serveren missede, køres, når den er oppe igen, af flere kun den seneste), `Weeks(sunday, plannedThrough, today)` (næste uge og ugen efter, undtagen uger, der allerede er planlagt automatisk, så første kørsel planlægger begge og resten kun ugen efter næste, og aldrig en uge, der er gået) og `NextRun(now, zone, lastRun)` (nu, når en kørsel venter, ellers søndagen efter den seneste kørsel kl. 6 med sommer- eller vintertidens forskydning, `At(day, zone)`).

## Faldgruber
- `IOpenAIService` kaster `ArgumentException` i constructoren, når `OpenAI` ikke er sat op. Bed kun om den efter `Setup.AiConfigured`.
- Mambenos `Health/Get` er anonym og opdager ikke en forkert nøgle. Derfor spørger tjekket om kategorierne.
- Ønskerne er familiens egne ord. De må aldrig stå i loggen.
- `AiReuse.Plan` har brug for opskriftsbogen. Uden den (ikke hentet endnu) falder bogens retter ud af genbrugen, fordi `DinnerHistory.Resolve` kun beholder opskrifter, bogen har.
- Tilfældigheden i `AiReuse.Plan` kommer fra en `Random`, som kalderen giver med, så testene kan styre den.
