# Recipes (manager)

**Formål:** Familiens opskriftsbog, som alle skærme deler: en lokal kopi af alle opskrifter og opslag i `app.db`, så madplanen viser opskrifterne med det samme, også efter en genstart uden internet. Læsning sker fra kopien, og skrivning går direkte til opskriftsbogen og opdaterer kopien. Desuden inspirationen fra Mambeno, som kun læses: en valgt ret gemmes med retten på madplanen (`DinnerDto.MambenoRecipe`) og kopieres aldrig ind i opskriftsbogen.
**Brug det når:** en side skal vise, søge i, oprette, rette eller slette opskrifter, fotos eller kategorier, eller vise inspiration fra Mambeno.
**Brug det ikke til:** madplanen og indkøbslisten (`managers/MealPlans/` og `managers/ShoppingLists/`) eller print (`managers/PrintJobs/`). De bruger opskrifterne herfra.
**Bruger:** `IRecipeBookService` (`services/RecipeBook/`), den genererede klient `IMambeno` (`services/Mambeno/`, en ny klient pr. kald via `Func<IMambeno>`, kun `GetAllCategoriesAsync` og `SearchRecipesAsync`), `IConfiguration` (sektionen `Mambeno`, læst ved hvert kald i `MambenoSetup`) og `IRecipeBookSnapshotRepository`. Desuden `IHubClock` til at vise `LastSuccess` i husstandens tid.

Manageren er singleton og logger alle fejl fra de to services (aldrig nøgler). `RecipeSyncWorker` henter bogen ved start, hvert `RecipeBook:WorkerIntervalSeconds` (standard 900) og 2 minutter efter en fejl.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `Changed` | Sendes efter hver ændring (opskrifter, kategorier, status). Kan komme fra en anden tråd. |
| `IsConfigured`, `HasInspiration` | Om opskriftsbogen og Mambeno er sat op. Tjekkes ved `LoadAsync` og ved hver `RefreshAsync`, så en ny nøgle virker uden genstart. |
| `Status`, `HasData` | Kopiens friskhed (`RecipeSyncStatus` med `RecipeBookProblem`) og om bogen er hentet mindst én gang. |
| `Recipes`, `Categories`, `Lookups` | Alle opskrifter og kategorier A–Å og opslagene til vælgere og forslag. Fra kopien. |
| `Find(id)`, `FindCategory(id)`, `Search(query)` | Opslag og søgning i kopien (`Rules/RecipeSearch`). Virker uden internet. |
| `LoadAsync()` | Læser kopien fra `app.db` og tjekker konfigurationen. Kaldes én gang i `Program.cs` efter importen af de gamle data. En kopi, der ikke kan læses, logges og hentes igen. |
| `RefreshAsync()` | Henter hele bogen og opslagene. `false` ved fejl, og den gamle kopi bliver. Uden nøgle laves der intet kald. |
| `ReloadRecipeAsync(id)` | Henter én opskrift igen. `null`, hvis den er slettet, og så forsvinder den også fra kopien. |
| `CreateRecipeAsync(draft)`, `UpdateRecipeAsync(id, draft)` | Validerer (`Rules/RecipeValidation`), skriver i opskriftsbogen og opdaterer kopien og opslagene. |
| `DeleteRecipeAsync(id)`, `RestoreRecipeAsync(deleted)` | Sletter med det samme og returnerer det slettede til "Fortryd". Fortryd opretter opskriften igen med et nyt id og uden foto. En opskrift, der allerede er væk, tæller som slettet. |
| `SetRecipeImageAsync(id, image, fileName)`, `RemoveRecipeImageAsync(id)` | Fotoet (jpg, png, webp eller gif, højst 10 MB). |
| `CreateCategoryAsync(draft)`, `UpdateCategoryAsync(id, draft)`, `DeleteCategoryAsync(id)` | Kategorier. Opskrifterne følger med ved omdøbning og beholdes uden kategori ved sletning. |
| `GetInspirationCategoriesAsync()`, `SearchInspirationAsync(query)` | Mambenos kategorier og én side opskrifter med deres eget antal personer og mængder. Appen beder aldrig Mambeno om at regne om (API'ets `servings`), for så sender Mambeno sit standardbillede i stedet for rettens billede. Skærmene, printet og indkøbslisten regner selv om med `RecipeMath`, som for opskriftsbogens retter. Kaster `MambenoException` (`Dtos/MambenoException.cs`, `Problem` er `NotConfigured`, `Offline`, `Unauthorized`, `Invalid` eller `Failed`), som logges her. Hvert kald må tage `Mambeno:RequestTimeoutSeconds` (standard 20). |
| `FindInBook(recipe)` | Opskriftsbogens opskrift med samme titel som en Mambeno-opskrift (familiens egen eller en kopi fra før step 40), eller `null`. Har bogen den, planlægger madplanen bogens udgave, så familiens egne rettelser kommer med. |

## Regler (`Rules/`)
- `RecipeRules`: extension-egenskaber på opskrifterne (fx `HasImage`, `IsHeading`, `IsFromMambeno` og sværhedsgradens tekst), `RecipeDraft.From(recipe)` og `ParseDifficulty`.
- `RecipeBookMapping`: opskriftsbogens Dtos til appens opskrifter og tilbage. Tider fra API'et læses som UTC.
- `MambenoSetup`: sektionen `Mambeno` (sat op og timeout) og tjekket af adressen, som `Program.cs` også bruger ved start.
- `MambenoErrors`: klientens fejl som `MambenoException` med en kort dansk besked (401 bliver 502, fordi det er appens egen nøgle).
- `MambenoMapping`: Mambenos Dtos til inspirationens modeller (`MambenoRecipe`, `MambenoCategory`, `MambenoRecipePage`) og forespørgslen til API'et inden for klientens grænser (side 1 og frem, højst 200 pr. side). `MambenoRecipe.ImageUrl` er Mambenos billede af retten eller `null` (se `MambenoImages`). Kategoriernes `imageUrl` bruges ikke, fordi kategorierne er knapper uden billeder.
- `MambenoImages`: om en adresse er et rigtigt billede (en fuld http(s)-adresse, og ikke Mambenos standardbillede "Billede ikke fundet" på `/api/Images/GetDefault`). Skærmene viser billedet direkte fra Mambeno, og printet henter det med `DownloadImageAsync`.
- `Inspiration`: find bogens opskrift med samme titel (`FindInBook`, titler sammenlignes med `TitleKey`, som madplanens »fået før« også bruger), vælg Mambenos kategori ud fra retten (forret, hovedret, dessert) og gør en Mambeno-opskrift til appens opskrift (`ToRecipe`: `Id` og `MambenoId` er Mambenos id, forfatteren er »Mambeno«, grupper bliver underoverskrifter som i bogen), som madplanen gemmer med retten.
- `RecipeSearch`: søgning, filtre og sortering på dansk i kopien. `Matches(recipe, search)` (titel, kategori, noter eller en ingrediens) og `Matches(text, search)` bruges også af madplanens »fået før« (`DinnerHistory`), så den søger som bogen.
- `RecipeMath`: skalering til antal personer (`Factor`, `Scale` og `ForServings`, en kopi af opskriften med mængder og intervaller regnet om, som rettens dialog viser og printeren får), mængder som tekst og sammenlægning til indkøbslisten.
- `RecipeValidation`: feltfejl på en opskrift eller kategori, før den sendes.

## Fejl
| Udfald | Hvad sker der |
|---|---|
| Opskriftsbogen kan ikke nås ved hentning | `Status.Problem = Offline`, kopien vises, og workeren prøver igen efter 2 minutter. |
| Nøglen mangler eller afvises | `Status.Problem = NotConfigured`/`Unauthorized`. Madplanen viser en infoboks. |
| Fejl ved skrivning | `RecipeBookException` kastes videre, så dialogen kan vise beskeden og feltfejlene. |
| Kopien kan ikke gemmes i `app.db` | Logges. Bogen i hukommelsen er stadig opdateret. |
| Mambeno regner en opskrift om (`servings`) | Mambeno sender standardbilledet i stedet for rettens billede (afprøvet 2026-12-17: 29 af 30 retter med 6 personer). Derfor sendes `servings` aldrig, og `MambenoQuery` har ikke feltet. |
| En skrivning før første fulde hentning | Ændringen vises, men kopien gemmes først, når hele bogen er hentet, så en halv kopi aldrig gemmes. |
