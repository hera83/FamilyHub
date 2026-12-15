# FixedItems (repository)

**Formål:** Indkøbslistens faste varer: varer, familien køber hver uge ("Mælk", "Skyr"), eller som kun skal på listen én bestemt uge.
**Brug det når:** indkøbslisten skal læse, tilføje, rette eller fjerne faste varer.
**Brug det ikke til:** varer fra ugens retter (de regnes ud af `ShoppingCalculator` ud fra opskrifterne) eller familiens måde at købe en vare på (repositoriet `GroceryRules`).
**Tabeller/filer:** `FixedItems` (indeks på `Week`)

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetForWeekAsync(DateOnly monday)` | Ugens faste varer: dem for hver uge og ugens egne. Indkøbslisten sorterer dem selv. |
| `CreateAsync(CreateFixedItemDto dto)` | Tilføjer en vare og returnerer den med sit nye id. |
| `UpdateAsync(Guid id, UpdateFixedItemDto dto)` | Retter alle felter, eller `null`, hvis varen ikke findes (fjernet på en anden skærm). |
| `DeleteAsync(Guid id)` | Fjerner varen og returnerer den (til "Fortryd"), eller `null`. |
| `DeleteWeeksBeforeAsync(DateOnly monday)` | Fjerner varer, der kun gjaldt uger før `monday`. Varer for hver uge bliver. |
| `AnyAsync()` | Findes der faste varer? Bruges af importen af den gamle `madplan.db`. |
| `AddRangeAsync(items)` | Tilføjer varerne i én gemning. Bruges af importen. |

## Faldgruber
- Værdierne renses af `ShoppingListManager` (`FixedItemRules`), før de gemmes: navnet med stort forbogstav og højst 60 tegn, antal mellem 0 og 50 og en enhed fra listen. Repositoriet gemmer, hvad det får.
- `Week` er altid ugens mandag. `Quantity` er et decimaltal (fx 1,5 l) og gemmes som tekst af SQLite.
