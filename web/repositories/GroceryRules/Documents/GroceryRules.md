# GroceryRules (repository)

**Formål:** Familiens egen måde at købe en vare på ("Sådan køber I …"): hele pakker eller den samlede mængde, pakkestørrelser og afdeling. Den erstatter varekatalogets standard for varen. Om varen er en basisvare, bestemmer Mambenos ingrediensliste, ikke familiens regel.
**Brug det når:** indkøbslisten skal læse, gemme eller glemme familiens regler.
**Brug det ikke til:** varekataloget (det er kode i `managers/ShoppingLists/Rules/GroceryCatalog`) eller ugens afkrydsninger (repositoriet `ShoppingMarks`).
**Tabeller/filer:** `GroceryRules` (unikt indeks på `Key`)

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync()` | Alle familiens regler. |
| `SaveAsync(GroceryRuleDto rule)` | Gemmer reglen for varen (opretter eller erstatter efter nøglen). |
| `DeleteAsync(string key)` | Glemmer reglen ("Brug standard"). `false`, hvis der ikke var nogen. |
| `AnyAsync()` | Findes der regler? Bruges af importen af den gamle `madplan.db`. |
| `AddRangeAsync(rules)` | Tilføjer reglerne i én gemning. Bruges af importen. |

## Faldgruber
- Nøglen er varens rensede navn med små bogstaver (`GroceryCatalog.Clean`), fx "mælk".
- Kolonnen `IsStaple` er familiens gamle valg fra før basisvarerne kom fra Mambeno. Den bliver i tabellen, men læses og skrives ikke (`GroceryRuleDto` har den ikke).
- Pakkestørrelserne gemmes som én tekst i grundenheder adskilt af ";" ("400;500"), altid med punktum som decimaltegn. `Mode`, `PackMeasure` og `Section` gemmes som tekst.
- Reglen renses af `ShoppingListManager` (`BuyingRules.Normalized`), før den gemmes: højst 3 størrelser, største først, og hele pakker kun med mindst én størrelse.
