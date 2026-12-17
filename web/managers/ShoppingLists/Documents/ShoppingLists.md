# ShoppingLists (manager)

**Formål:** Familiens indkøbsliste: beregner ugens liste ud fra madplanen og opskriftsbogen og gemmer det, familien selv tilføjer (faste varer, deres egen måde at købe en vare på og ugens afkrydsninger). Delt mellem alle skærme (singleton) med `event Action? Changed`.
**Brug det når:** opgaven handler om indkøbslisten, faste varer, basisvarer, pakkestørrelser eller afkrydsninger.
**Brug det ikke til:** at planlægge middage (manageren `MealPlans`) eller at hente opskrifter (manageren `Recipes`).
**Bruger:** `repositories/Dinners/` (kun læsning), `repositories/MealPlanPreferences/` (kun læsning: antal personer), `repositories/FixedItems/`, `repositories/GroceryRules/` og `repositories/ShoppingMarks/`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAsync(DateOnly week, DateOnly from, IEnumerable<RecipeDto> recipes)` | Ugens indkøbsliste med retterne fra `from` (resten af ugen). `recipes` er opskriftsbogen (`IRecipeManager.Recipes`), så manageren ikke kalder en anden manager. Mængderne regnes om fra hver opskrifts eget antal personer til familiens (læst fra `MealPlanPreferences`, standard 4). `ShoppingList.Servings` er antallet, og `NotScaled` er retter, hvis opskrift intet antal har, så deres mængder er som i opskriften. |
| `AddItemAsync(FixedItemDraft draft)` | Tilføjer en fast vare. `ArgumentException` uden navn. |
| `UpdateItemAsync(Guid id, FixedItemDraft draft)` | Retter en fast vare, eller `null`, hvis den er slettet på en anden skærm. |
| `RemoveItemAsync(Guid id)` | Sletter en fast vare med det samme og returnerer den til **Fortryd**. |
| `RestoreItemAsync(FixedItemDto item)` | **Fortryd**: lægger en slettet fast vare tilbage (med et nyt id). |
| `SetRuleAsync(GroceryRuleDto rule)` | Gemmer familiens egen måde at købe en vare på. `ArgumentException` uden nøgle. |
| `ResetRuleAsync(string key)` | **Brug standard**: glemmer familiens regel, så varekatalogets bruges igen. |
| `SetMarkAsync(DateOnly week, string key, ShoppingMarkFlags mark, bool on)` | Streger en vare ud (`Done`) eller markerer en basisvare som manglende (`Needed`), eller fortryder det. |

## Regler (`Rules/`)
- `ShoppingCalculator`: regner hver opskrift om til familiens antal personer (`RecipeMath.Factor`, også intervaller som "400-500 g", hvor det største tal bruges), lægger ugens ingredienser og faste varer sammen pr. vare og siger, hvad der skal købes. Faste varer regnes ikke om.
- `GroceryCatalog` og `GrocerySections`: de varer, appen kender, og butikkens rækkefølge.
- `ShoppingUnits` og `PackPlanner`: enheder, omregning og hele pakker.
- `FixedItemRules`: grænser, enheder, mængdetekst (`item.AmountText`, `item.IsEveryWeek`) og oprydning af en fast vare (`draft.Normalized()`).
- `BuyingRules`: `MaxPackSizes` (3), `rule.UsesPacks` og oprydning af en regel (`rule.Normalized()`).

## Faldgruber
- Skrivninger sker under én lås. Efter hver skrivning slettes afkrydsninger og faste varer for én uge, der er mere end 8 uger gamle (`KeepWeeks`).
- `Changed` kan komme fra enhver tråd. Skærmen lytter også på madplanens og opskriftsbogens `Changed`. Madplanens `Changed` kommer også, når antallet af personer ændres, så en åben indkøbsliste regner om.
- Faste varer har `Guid`-id'er. **Fortryd** giver et nyt id.
