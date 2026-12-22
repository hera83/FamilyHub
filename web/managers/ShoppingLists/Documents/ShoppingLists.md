# ShoppingLists (manager)

**Formål:** Familiens indkøbsliste: beregner ugens liste ud fra madplanen og opskriftsbogen og gemmer det, familien selv tilføjer (faste varer, deres egen måde at købe en vare på og ugens afkrydsninger). Hvilke varer der er basisvarer, kommer fra Mambenos ingrediensliste, som manageren henter og gemmer en kopi af. Delt mellem alle skærme (singleton) med `event Action? Changed`.
**Brug det når:** opgaven handler om indkøbslisten, faste varer, basisvarer, pakkestørrelser eller afkrydsninger.
**Brug det ikke til:** at planlægge middage (manageren `MealPlans`) eller at hente opskrifter (manageren `Recipes`).
**Bruger:** `repositories/Dinners/` (kun læsning), `repositories/MealPlanPreferences/` (kun læsning: antal personer), `repositories/FixedItems/`, `repositories/GroceryRules/`, `repositories/ShoppingMarks/`, `repositories/MambenoIngredientSnapshots/` (kopien af Mambenos ingrediensliste) og Mambeno-klienten (`services/Mambeno/`, en ny klient pr. hentning via `Func<IMambeno>`, kun `SearchIngredientsAsync`).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAsync(DateOnly week, DateOnly from, IEnumerable<RecipeDto> recipes)` | Ugens indkøbsliste med retterne fra `from` (resten af ugen). `recipes` er opskriftsbogen (`IRecipeManager.Recipes`), så manageren ikke kalder en anden manager. En ret fra Mambeno har sin egen opskrift med (`DinnerDto.MambenoRecipe`) og bruger den i stedet for bogen. Mængderne regnes om fra hver opskrifts eget antal personer til familiens (læst fra `MealPlanPreferences`, standard 4). `ShoppingList.Servings` er antallet, og `NotScaled` er retter, hvis opskrift intet antal har, så deres mængder er som i opskriften. En ekstra (`DinnerCourse.Extra`) giver sine varer uden mængde med kilden »Ekstra« og står i `ShoppingList.Extras`, ikke i `Dishes` eller `WithoutIngredients`. |
| `AddItemAsync(FixedItemDraft draft)` | Tilføjer en fast vare. `ArgumentException` uden navn. |
| `UpdateItemAsync(Guid id, FixedItemDraft draft)` | Retter en fast vare, eller `null`, hvis den er slettet på en anden skærm. |
| `RemoveItemAsync(Guid id)` | Sletter en fast vare med det samme og returnerer den til **Fortryd**. |
| `RestoreItemAsync(FixedItemDto item)` | **Fortryd**: lægger en slettet fast vare tilbage (med et nyt id). |
| `SetRuleAsync(GroceryRuleDto rule)` | Gemmer familiens egen måde at købe en vare på. `ArgumentException` uden nøgle. |
| `ResetRuleAsync(string key)` | **Brug standard**: glemmer familiens regel, så varekatalogets bruges igen. |
| `SetMarkAsync(DateOnly week, string key, ShoppingMarkFlags mark, bool on)` | Streger en vare ud (`Done`) eller markerer en basisvare som manglende (`Needed`), eller fortryder det. |
| `StapleStatus` | Hvor basisvarerne kommer fra (`StapleSyncStatus`): antal ingredienser og basisvarer i kopien, sidst hentet, sidste forsøg og problemet (`MambenoProblem` og den danske tekst). Vises på **Madplan-indstillinger**. |
| `LoadAsync()` | Læser kopien af Mambenos ingrediensliste fra `app.db`. Kaldes én gang ved opstart (`Program.cs`). |
| `RefreshStaplesAsync()` | Henter hele ingredienslisten (`SearchIngredientsAsync`, 500 pr. side, alle sider, hvert kald med timeout fra `Mambeno:RequestTimeoutSeconds`) og gemmer kopien, når den er ændret. `false`, når Mambeno ikke er sat op (intet kald), ikke kan nås, afviser nøglen, svarer med en fejl eller sender en tom liste: kopien beholdes, og fejlen logges én gang pr. nyt problem. Sender `Changed` efter hvert forsøg. Bruges af `IngredientSyncWorker` og **Hent nu**. |

## Regler (`Rules/`)
- `ShoppingCalculator`: regner hver opskrift om til dens dags antal personer (`DinnerDto.Servings`, ellers familiens) (`RecipeMath.Factor`, også intervaller som "400-500 g", hvor det største tal bruges), lægger ugens ingredienser og faste varer sammen pr. vare og siger, hvad der skal købes. Faste varer regnes ikke om. `ShoppingList.OtherServings` er de dage med retter på listen, hvis middag er til et andet antal end familiens (`DinnerServings`). En ekstras varer bliver behov uden mængde (`NeedsFrom(dish)`, kilden `ExtraSource` »Ekstra«) og købes altid ligesom en fast vare (`GroceryNeed.IsFixed`), også når Mambeno kalder varen en basisvare. Står den samme vare i en opskrift, står de på samme linje med begge kilder.
- `GroceryCatalog` og `GrocerySections`: de varer, appen kender, og butikkens rækkefølge. Gnavegrønt til en ekstra (`DinnerExtras.Suggestions`) står alle under Frugt og grønt, også **Sukkerærter** og **Radiser**.
- `ShoppingUnits` og `PackPlanner`: enheder, omregning og hele pakker.
- `FixedItemRules`: grænser, enheder, mængdetekst (`item.AmountText`, `item.IsEveryWeek`) og oprydning af en fast vare (`draft.Normalized()`).
- `BuyingRules`: `MaxPackSizes` (3), `rule.UsesPacks` og oprydning af en regel (`rule.Normalized()`).
- `StapleRules`: hvilke ingredienser der er basisvarer. `Index` laver et opslag over Mambenos ingredienser på navnet og på navnet uden Mambenos note ("grillost - også kaldet halloumi"). `IsStaple` slår en ingrediens op på navnet, uden note, renset som i varekataloget og på varekatalogets navne for varen. Mambeno ukendt eller ingen hentet liste = varekatalogets `Grocery.IsStaple`. `ShoppingCalculator` gør en linje til basisvare, når alle rettenes ingredienser i den er basisvarer, og en fast vare eller en ekstras vare er det aldrig.

## Faldgruber
- Skrivninger sker under én lås. Efter hver skrivning slettes afkrydsninger og faste varer for én uge, der er mere end 8 uger gamle (`KeepWeeks`).
- `Changed` kan komme fra enhver tråd. Skærmen lytter også på madplanens og opskriftsbogens `Changed`. Madplanens `Changed` kommer også, når antallet af personer ændres, så en åben indkøbsliste regner om.
- Faste varer har `Guid`-id'er. **Fortryd** giver et nyt id.
- Familiens egen regel (`GroceryRuleDto`) kan ikke gøre en vare til basisvare. Det bestemmer Mambenos ingrediensliste. Kolonnen `IsStaple` i `GroceryRules` bliver stående med familiens gamle valg, men læses ikke.
- Opskriftsbogen har ikke Mambenos ingrediens-id, så ingredienserne slås op på navnet. Den rigtige Mambeno har ca. 1.760 ingredienser, heraf ca. 144 basisvarer (4 sider).
- Hentningerne sker én ad gangen (egen lås), adskilt fra skrivningernes lås. Den hentede liste og opslaget skiftes samlet, så en beregning aldrig ser en halv liste.
