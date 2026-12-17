# Recipes (manager)

**Formål:** Familiens opskriftsbog, som alle skærme deler: en lokal kopi af alle opskrifter og opslag i `app.db`, så madplanen viser opskrifterne med det samme, også efter en genstart uden internet. Læsning sker fra kopien, og skrivning går direkte til opskriftsbogen og opdaterer kopien. Desuden inspirationen fra Mambeno, som kopieres ind i opskriftsbogen, når en ret vælges.
**Brug det når:** en side skal vise, søge i, oprette, rette eller slette opskrifter, fotos eller kategorier, eller vise og kopiere inspiration fra Mambeno.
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
| `GetInspirationCategoriesAsync()`, `SearchInspirationAsync(query)` | Mambenos kategorier og én side opskrifter. `query.Servings` (1-100) får Mambeno til at regne mængderne om til så mange personer (hele æg, fed og skiver), og opskrifterne kommer tilbage med det antal. Madplanen sender familiens antal. Kaster `MambenoException` (`Dtos/MambenoException.cs`, `Problem` er `NotConfigured`, `Offline`, `Unauthorized`, `Invalid` eller `Failed`), som logges her. Hvert kald må tage `Mambeno:RequestTimeoutSeconds` (standard 20). |
| `FindInBook(recipe)` | Opskriftsbogens kopi af en Mambeno-opskrift (samme titel), eller `null`. |
| `CopyInspirationAsync(recipe, course)` | Kopierer en Mambeno-opskrift ind i opskriftsbogen i en kategori, bogen har, eller returnerer kopien, der allerede er der. Har kopien intet foto, og har Mambeno et billede af retten, så kopieres billedet bagefter i baggrunden (hentes med `DownloadImageAsync` uden nøgle og lægges op med `SetRecipeImageAsync` som `mambeno-<id>.<endelse>`). Kaldet venter ikke på billedet, og der kopieres højst ét billede ad gangen pr. opskrift. |

## Regler (`Rules/`)
- `RecipeRules`: extension-egenskaber på opskrifterne (fx `HasImage`, `IsHeading` og sværhedsgradens tekst), `RecipeDraft.From(recipe)` og `ParseDifficulty`.
- `RecipeBookMapping`: opskriftsbogens Dtos til appens opskrifter og tilbage. Tider fra API'et læses som UTC.
- `MambenoSetup`: sektionen `Mambeno` (sat op og timeout) og tjekket af adressen, som `Program.cs` også bruger ved start.
- `MambenoErrors`: klientens fejl som `MambenoException` med en kort dansk besked (401 bliver 502, fordi det er appens egen nøgle).
- `MambenoMapping`: Mambenos Dtos til inspirationens modeller (`MambenoRecipe`, `MambenoCategory`, `MambenoRecipePage`) og forespørgslen til API'et inden for klientens grænser (side 1 og frem, højst 200 pr. side). `MambenoRecipe.ImageUrl` er Mambenos billede af retten eller `null` (se `MambenoImages`). Kategoriernes `imageUrl` bruges ikke, fordi kategorierne er knapper uden billeder.
- `MambenoImages`: om en adresse er et rigtigt billede (en fuld http(s)-adresse, og ikke Mambenos standardbillede "Billede ikke fundet" på `/api/Images/GetDefault`), og billedets format ud fra de første bytes (jpg, png, webp eller gif, som opskriftsbogen tager imod) med filnavnet `mambeno-<id>.<endelse>`.
- `Inspiration`: find en kopieret opskrift, vælg kategori ud fra retten (forret, hovedret, dessert) og byg kladden til kopien.
- `RecipeSearch`: søgning, filtre og sortering på dansk i kopien.
- `RecipeMath`: skalering til antal personer (`Factor`, `Scale` og `ForServings`, en kopi af opskriften med mængder og intervaller regnet om, som rettens dialog viser og printeren får), mængder som tekst og sammenlægning til indkøbslisten.
- `RecipeValidation`: feltfejl på en opskrift eller kategori, før den sendes.

## Fejl
| Udfald | Hvad sker der |
|---|---|
| Opskriftsbogen kan ikke nås ved hentning | `Status.Problem = Offline`, kopien vises, og workeren prøver igen efter 2 minutter. |
| Nøglen mangler eller afvises | `Status.Problem = NotConfigured`/`Unauthorized`. Madplanen viser en infoboks. |
| Fejl ved skrivning | `RecipeBookException` kastes videre, så dialogen kan vise beskeden og feltfejlene. |
| Kopien kan ikke gemmes i `app.db` | Logges. Bogen i hukommelsen er stadig opdateret. |
| En skrivning før første fulde hentning | Ændringen vises, men kopien gemmes først, når hele bogen er hentet, så en halv kopi aldrig gemmes. |
| Mambenos billede kan ikke hentes eller lægges op | Logges som advarsel med opskriftens id og problemet (aldrig adressen): `Could not copy Mambeno's picture to recipe <id> (<problem>)`. Retten er valgt og kopieret, bare uden billede, og skærmen siger intet. Næste gang retten vælges, prøves igen. |
| Billedet er ikke jpg, png, webp eller gif | Logges som advarsel og lægges ikke op. |
| Familien har selv lagt et foto på kopien | Mambenos billede bruges aldrig: familiens foto vinder, også hvis det kommer, mens billedet hentes. |
