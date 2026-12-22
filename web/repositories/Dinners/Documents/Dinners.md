# Dinners (repository)

**Formål:** Madplanens retter: pr. dag en hovedret og eventuelt en forret, en dessert og en ekstra, enten en opskrift fra opskriftsbogen, en ret fra Mambeno med hele opskriften gemt på retten, familiens egen tekst ("Rester") eller en ekstras varer (gnavegrønt).
**Brug det når:** madplanen eller indkøbslisten skal læse eller gemme ugens retter.
**Brug det ikke til:** opskrifterne selv (det er repositoriet `RecipeBookSnapshots` og servicen `RecipeBook`).
**Tabeller/filer:** `Dinners` (unikt indeks på `Date` og `Course`)

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetRangeAsync(DateOnly from, DateOnly toExclusive)` | Retterne i perioden, sorteret efter dato. |
| `SaveAsync(DinnerDto dish)` | Gemmer retten som dagens ret af den type. Erstatter en ret, der stod der. |
| `DeleteAsync(DateOnly date, DinnerCourse course)` | Fjerner én ret og returnerer den (til "Fortryd"), eller `null`, hvis der ikke stod noget. |
| `ReplaceDaysAsync(dates, dishes)` | Gør `dishes` til hele menuen på hver af `dates` i én gemning. Bruges, når to dage bytter menu. |
| `SetServingsAsync(DateOnly date, int? servings)` | Sætter dagens antal personer (`null` = familiens) på alle dagens retter i én gemning og returnerer, hvor mange retter dagen har (0 = intet at sætte). |
| `AnyAsync()` | Findes der retter? Bruges af importen af den gamle `madplan.db`. |
| `AddRangeAsync(dishes)` | Tilføjer retterne i én gemning. Bruges af importen. |

## Faldgruber
- Dato og ret-type er unikke. `ReplaceDaysAsync` lader rækkerne beholde dato og ret-type og skifter kun indholdet, så indekset aldrig brydes midt i en gemning.
- `Servings` er dagens eget antal personer, når det ikke er familiens (`null` = familiens fra `MealPlanPreferences`). Det står på alle dagens retter, så det følger menuen, når dage flyttes eller byttes, og forsvinder med dagens sidste ret. `MealPlanManager` holder det ens på dagens retter. `SaveAsync` gemmer det, der står i Dto'en.
- `Course` gemmes som tekst (`Main`, `Starter`, `Dessert`, `Extra`). `RecipeId` er opskriftsbogens id uden fremmednøgle. En slettet opskrift står stadig med sin titel.
- `MambenoRecipe` er en ret fra Mambeno: hele opskriften (`RecipeDto` med `MambenoId`) som JSON i samme format som opskriftsbogens kopi, og `RecipeId` er da `null`. Den følger retten, når den flyttes, og fortryd giver den tilbage. JSON, der ikke kan læses, giver `null`, så retten står med sin titel som en egen ret. Mambeno-retter kopieres aldrig ind i opskriftsbogen.
- `Items` er en ekstras varer (`Course` = `Extra`) som et JSON-array med navne (`["Agurk","Cherrytomater"]`), og `Title` er varerne som én linje. Andre retter har `null`. Varerne følger ekstraen, når dagen flyttes eller byttes, og fortryd giver dem tilbage. JSON, der ikke kan læses, giver `null`, så ekstraen står med sin titel og giver intet på indkøbslisten. `DinnerDto` er en record med en liste, så sammenlign retter med `IsSameDishAs` og ikke med `==`.
