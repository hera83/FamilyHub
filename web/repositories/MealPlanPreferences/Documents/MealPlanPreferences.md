# MealPlanPreferences (repository)

**Formål:** Familiens indstillinger for madplanen: hvor mange de laver mad til. Delt af alle skærme.
**Brug det når:** madplanen skal læse eller gemme sine indstillinger, eller indkøbslisten skal vide, hvor mange den regner mængderne om til.
**Brug det ikke til:** madplanens retter (repositoriet `Dinners`) eller opskrifterne (repositoriet `RecipeBookSnapshots`).
**Tabeller/filer:** `MealPlanPreferences` (én række)

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAsync()` | Indstillingerne, eller `null`, hvis der ikke er gemt nogen (så bruges standarden: 4 personer, `MealPlanRules.DefaultServings`). |
| `SaveAsync(MealPlanPreferenceDto preference)` | Erstatter indstillingerne. Rækken oprettes første gang. |

## Faldgruber
- Repositoriet tjekker ikke grænserne. `MealPlanManager` holder antallet inden for `MealPlanRules.MinServings`–`MaxServings` (1-20), før det gemmes, og retter det igen, når det læses (`MealPlanRules.ClampServings`, hvor 0 eller mindre er standarden). `ShoppingListManager` læser rækken direkte og retter den på samme måde.
