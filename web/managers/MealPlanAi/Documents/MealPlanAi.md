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

## Faldgruber
- `IOpenAIService` kaster `ArgumentException` i constructoren, når `OpenAI` ikke er sat op. Bed kun om den efter `Setup.AiConfigured`.
- Mambenos `Health/Get` er anonym og opdager ikke en forkert nøgle. Derfor spørger tjekket om kategorierne.
- Ønskerne er familiens egne ord. De må aldrig stå i loggen.
