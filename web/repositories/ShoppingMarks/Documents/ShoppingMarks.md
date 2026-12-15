# ShoppingMarks (repository)

**Formål:** Indkøbslistens afkrydsninger pr. uge: varer, der er streget ud, og basisvarer, familien har markeret som manglende.
**Brug det når:** indkøbslisten skal læse eller gemme ugens afkrydsninger.
**Brug det ikke til:** familiens måde at købe en vare på (repositoriet `GroceryRules`) eller de faste varer (repositoriet `FixedItems`).
**Tabeller/filer:** `ShoppingMarks` (unikt indeks på `Week` og `Key`)

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetForWeekAsync(DateOnly monday)` | Ugens afkrydsninger. |
| `GetAsync(DateOnly monday, string key)` | Afkrydsningerne på én vare i ugen, eller `None`. |
| `SetAsync(DateOnly monday, string key, ShoppingMarkFlags marks)` | Gemmer afkrydsningerne på én vare. `None` fjerner rækken. |
| `DeleteWeeksBeforeAsync(DateOnly monday)` | Fjerner afkrydsninger for uger før `monday`. |
| `AnyAsync()` | Findes der afkrydsninger? Bruges af importen af den gamle `madplan.db`. |
| `AddRangeAsync(marks)` | Tilføjer afkrydsningerne i én gemning (rækker med `None` springes over). Bruges af importen. |

## Faldgruber
- `Week` er altid ugens mandag, og `Key` er varens nøgle fra varekataloget (fx "mælk").
- `Marks` er flag og gemmes som tekst: `Done`, `Needed` eller `Done, Needed`.
- `ShoppingListManager` sletter afkrydsninger, der er mere end 8 uger gamle, ved hver ændring.
