# MealPlans (manager)

**Formål:** Familiens madplan: ugens middage med forret, hovedret og dessert. Delt mellem alle skærme (singleton) med `event Action? Changed`.
**Brug det når:** opgaven handler om at planlægge, flytte eller fjerne en middag, eller om madplanens regler (uger, aftenens middag, retternes rækkefølge).
**Brug det ikke til:** opskrifterne selv (manageren `Recipes`) eller indkøbslisten (manageren `ShoppingLists`).
**Bruger:** `repositories/Dinners/` (`IDinnerRepository`).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetDishesAsync(DateOnly from, DateOnly toExclusive)` | Retterne i perioden pr. dag i menu-rækkefølge (forret, hovedret, dessert). Dage uden retter er udeladt. |
| `PlanRecipeAsync(DateOnly date, DinnerCourse course, RecipeDto recipe)` | Planlægger en opskrift som dagens ret. Erstatter retten, hvis den var planlagt. |
| `PlanTextAsync(DateOnly date, DinnerCourse course, string title)` | Planlægger familiens egen ret ("Rester"). `ArgumentException` uden tekst. |
| `RemoveAsync(DateOnly date, DinnerCourse course)` | Fjerner én ret med det samme og returnerer den til **Fortryd**, eller `null`. |
| `RestoreAsync(DinnerDto dish)` | **Fortryd**: lægger en fjernet ret tilbage. |
| `MoveAsync(DateOnly from, DateOnly to)` | Flytter hele dagens middag. Har den anden dag retter, bytter de to dage. Gemmes i én gemning. |

## Regler (`Rules/`)
- `MealPlanRules`: `MaxTitleLength` (100) og `CleanTitle` til egne retter, uger (`WeekStart`, `WeekDays`, `WeekTitle`, `WeekDetail`), aftenens middag på forsiden (`ShowTonight` 06:00-19:00, `Headline`), flytning (`Move`), ledige retter (`FreeCourses`, `NextCourse`), opskriftsbogens kategori til en ret (`CategoryFor`) og extension-property'en `dish.IsFromRecipeBook`.
- `DinnerCourses`: rækkefølgen (`MenuOrder`), navnene (`Label`) og sortering (`Position`).

## Faldgruber
- Skrivninger sker under én lås, så to skærme ikke blander deres flytninger.
- `Changed` kan komme fra enhver tråd. Komponenter bruger `InvokeAsync`.
- En opskrift gemmes med sin titel (højst 200 tegn), så madplanen kan vise retten, selv om opskriften senere slettes i opskriftsbogen.
