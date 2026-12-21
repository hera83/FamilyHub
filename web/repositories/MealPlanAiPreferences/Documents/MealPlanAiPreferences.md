# MealPlanAiPreferences (repository)

**Formål:** Familiens indstillinger for AI-forslag på madplanen (**AI-autoforslag**, ønskerne og genbrug) og hvor langt søndagens kørsel er nået. Delt af alle skærme.
**Brug det når:** AI-forslagene skal læse eller gemme deres indstillinger, eller søndagens kørsel skal huske, hvilke uger den har planlagt.
**Brug det ikke til:** hvor mange familien laver mad til (repositoriet `MealPlanPreferences`) eller madplanens retter (repositoriet `Dinners`).
**Tabeller/filer:** `MealPlanAiPreferences` (én række)

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAsync()` | Indstillingerne, eller `null`, hvis der ikke er gemt nogen (så bruges standarden: slået fra, ingen ønsker og genbrug 2, `MealPlanAiRules.Default`). |
| `SaveAsync(MealPlanAiPreferenceDto preference)` | Erstatter hele rækken. Rækken oprettes første gang. |

## Faldgruber
- Kun `MealPlanAiManager` skriver rækken. Den holder hele rækken i hukommelsen og gemmer alle felter, så indstillingerne og søndagens kørsel aldrig overskriver hinanden. Skriv den ikke andre steder fra.
- Repositoriet tjekker ikke grænserne. Manageren holder genbrug inden for 0-7 og ønskerne på højst 500 tegn (`MealPlanAiRules`), før de gemmes, og retter dem igen, når de læses.
- Ønskerne er familiens egne ord. Log dem aldrig.
