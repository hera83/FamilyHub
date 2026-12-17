# MambenoIngredientSnapshots (repository)

**Formål:** Den lokale kopi af Mambenos ingrediensliste (id, navn og om ingrediensen er en basisvare), så indkøbslisten følger Mambenos basisvarer, også efter en genstart uden internet.
**Brug det når:** indkøbslisten skal læse eller gemme kopien af ingredienslisten.
**Brug det ikke til:** at hente listen fra Mambeno (det gør `ShoppingListManager` med Mambeno-klienten) eller opskrifterne (repositoriet `RecipeBookSnapshots`).
**Tabeller/filer:** `MambenoIngredientSnapshots` (én række, JSON)

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAsync()` | Kopien, eller `null`, hvis der ikke er gemt nogen. Kaster `JsonException`, hvis den ikke kan læses. |
| `SaveAsync(MambenoIngredientSnapshotDto snapshot)` | Erstatter kopien. Rækken oprettes første gang. |

## Faldgruber
- Kopien læses og gemmes altid samlet. `ShoppingListManager` gemmer kun, når listen fra Mambeno er ændret, så `FetchedAt` er tidspunktet for den hentning, der sidst ændrede noget.
- Kan kopien ikke læses ved opstart, skriver `ShoppingListManager.LoadAsync` en advarsel, varekataloget bestemmer basisvarerne, og den næste hentning gemmer en ny kopi.
