# RecipeBook (service)

**Formål:** Alle kald til familiens opskriftsbog ("Mors Opskrifter", `/api/v1`): opskrifter, fotos, kategorier og opslag (sværhedsgrader, kategorier, enheder og ingrediensnavne).
**Brug det når:** opgaven skal hente fra eller skrive til opskriftsbogen.
**Brug det ikke til:** den lokale kopi af bogen i `app.db` (repositoriet `RecipeBookSnapshots`) eller inspirationen fra Mambeno (servicen `Mambeno`). `RecipeManager` binder det hele sammen, og skærmene bruger kun manageren.
**Eksternt system og konfiguration:** familiens eget REST-API med JSON i camelCase og nøglen i headeren `X-Api-Key`. Spec: `swagger.json`. Sektion `RecipeBook`: `BaseUrl` (http(s)-adressen med `/api/v1`, påkrævet, appen starter ikke med en ugyldig adresse), `ApiKey` (secret, tom = ikke sat op), `RequestTimeoutSeconds` (standard 20) og `WorkerIntervalSeconds` (bruges af `RecipeSyncWorker`, standard 900). Mønster: full.

Servicen er tilstandsløs og logger ikke. `RecipeBookConfigurationProvider` læser sektionen ved hvert kald, så en ny nøgle virker uden genstart. `RecipeBookHttpClientFactory` sætter adresse, timeout og nøgle på HTTP-klienten `RecipeBook`.

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `IsConfiguredAsync()` | – | Om `ApiKey` er sat, og `BaseUrl` er en http(s)-adresse. |
| `SearchRecipesAsync(SearchRecipesRequestDto request)` | `GET recipes` | Én side opskrifter med filtre (søgning, kategori, sværhedsgrad, sortering, side). |
| `GetAllRecipesAsync(SearchRecipesRequestDto? request)` | `GET recipes` | Alle opskrifter, der passer, 200 ad gangen side for side. Uden filtre: hele bogen. |
| `GetRecipeAsync(int id)` | `GET recipes/{id}` | Én opskrift, eller `null`, hvis den ikke findes. |
| `CreateRecipeAsync(RecipeRequestDto request)` | `POST recipes` | Opretter en opskrift. En kategori givet ved navn oprettes, hvis den mangler. Forfatteren er "Mor", når ingen er givet. |
| `UpdateRecipeAsync(int id, RecipeRequestDto request)` | `PUT recipes/{id}` | Erstatter alle felter, ingredienser og trin. Fotoet beholdes. Svarer API'et uden indhold (204), hentes opskriften igen. |
| `DeleteRecipeAsync(int id)` | `DELETE recipes/{id}` | Sletter opskriften med ingredienser, trin og foto. |
| `SetRecipeImageAsync(int id, Stream image, string fileName)` | `PUT recipes/{id}/image` | Uploader eller erstatter fotoet (multipart). Kun jpg, png, webp og gif og højst 10 MB (`RecipeImages`). |
| `RemoveRecipeImageAsync(int id)` | `DELETE recipes/{id}/image` | Fjerner fotoet. |
| `DownloadImageAsync(string imageUrl)` | `GET <imageUrl>` | Henter et billede: opskriftens foto til et printet opskriftsark (adressen er opskriftens `imageUrl`) og Mambenos billede af en ret, som `RecipeManager` lægger op på kopien i opskriftsbogen. Adressen skal være en fuld http(s)-adresse. Kaldet sendes uden nøgle på HTTP-klienten `RecipeBook.Images` med 10 sekunders timeout og højst 10 MB (`RecipeImages.MaxBytes`). |
| `GetCategoriesAsync()` | `GET categories` | Alle kategorier med antal opskrifter. |
| `GetCategoryAsync(int id)` | `GET categories/{id}` | Én kategori, eller `null`. |
| `CreateCategoryAsync(CategoryRequestDto request)` | `POST categories` | Opretter en kategori. Et navn, der er i brug, giver 409. |
| `UpdateCategoryAsync(int id, CategoryRequestDto request)` | `PUT categories/{id}` | Omdøber og/eller skifter ikon (`null` = behold). Opskrifterne i kategorien følger med. |
| `DeleteCategoryAsync(int id)` | `DELETE categories/{id}` | Sletter kategorien. Opskrifterne beholdes uden kategori. |
| `GetLookupsAsync()` | `GET lookups` | Sværhedsgrader, kategorier, enheder og ingrediensnavne i ét kald. |

## Fejl
Alle fejl kastes som `RecipeBookException` med `StatusCode` (det, appen ville svare med), `Problem` (`RecipeBookProblem`, som madplanen vælger sin besked ud fra), `UpstreamStatusCode` og `FieldErrors` (feltfejl fra API'et ved 400/422). Beskeden er en kort dansk tekst, som familien kan se. Den nævner ikke konfigurationsnøglerne. De står her (projektets afvigelse 6). Beskeder indeholder aldrig nøglen.

| Situation | `Problem` | `StatusCode` | Besked |
|---|---|---|---|
| `ApiKey` er tom, eller `BaseUrl` er ikke en http(s)-adresse | `NotConfigured` | 500 | "Opskriftsbogen er ikke sat op endnu." |
| Opskriftsbogen kan ikke nås | `Offline` | 502 | "Opskriftsbogen kan ikke nås lige nu." |
| Intet svar inden `RequestTimeoutSeconds` | `Offline` | 504 | "Opskriftsbogen kan ikke nås lige nu." |
| 401: `ApiKey` er forkert | `Unauthorized` | 502 | "Opskriftsbogen afviste nøglen." |
| 403: `ApiKey` har ikke adgang | `Unauthorized` | 403 | "Opskriftsbogen afviste nøglen." |
| 404 (kun ved skrivning, enkeltopslag giver `null`) | `NotFound` | 404 | "Findes ikke længere i opskriftsbogen." |
| 409 | `Conflict` | 409 | API'ets egen tekst, ellers "Findes allerede i opskriftsbogen." |
| 413 | `Invalid` | 413 | "Billedet må højst fylde 10 MB." |
| 400 og 422 | `Invalid` | 400/422 | API'ets egen tekst, ellers "Opskriftsbogen afviste oplysningerne." |
| Andre fejlsvar (fx 5xx) | `Failed` | API'ets statuskode | "Opskriftsbogen svarede med en fejl." |
| Svaret kan ikke læses | `Failed` | 502 | "Opskriftsbogen svarede med noget uventet." Endpoint og type står i den indre exception. |
| `DownloadImageAsync`: adressen er ikke en http(s)-adresse | `Invalid` | 400 | "Billedet har ikke en gyldig adresse." |
| `DownloadImageAsync`: 404 | `NotFound` | 404 | "Billedet findes ikke længere." |
| `DownloadImageAsync`: andre fejlsvar | `Failed` | API'ets statuskode | "Billedet kunne ikke hentes." |
| `DownloadImageAsync`: billedet er over 10 MB | `Offline` | 502 | "Opskriftsbogen kan ikke nås lige nu." HTTP-klienten afviser svaret, mens det hentes, og grænsen står i den indre exception. |

## Faldgruber
- Sværhedsgraderne hedder "Let", "Middel" og "Svær" i API'et. `RecipeRules.ParseDifficulty` skelner mellem store og små bogstaver.
- Et foto vises på skærmen fra API'ets egen adresse (`imageUrl`). Servicen henter kun billeder til print (`DownloadImageAsync`), også Mambenos billede af en ret fra Mambeno på madplanen, og altid uden nøgle, fordi adressen kan pege på en anden host end API'et (fx mambeno.dk).
- API'et tager ikke imod en billedadresse i opskriften (`RecipeRequestDto` har ingen `imageUrl`). Et billede kan kun komme ind som en fil med `SetRecipeImageAsync`.
- `BaseUrl` skal pege på API-versionen (`/api/v1`). Uden den rammer alle kald forkert og giver 404.
