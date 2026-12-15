# Mambeno (service)

**Formål:** Opskrifter til inspiration fra familiens eget API foran Mambeno: kategorier, søgning og enkelte opskrifter. Kun læsning.
**Brug det når:** opgaven skal hente inspiration fra Mambeno.
**Brug det ikke til:** familiens egen opskriftsbog (servicen `RecipeBook`). En valgt Mambeno-opskrift kopieres ind i opskriftsbogen af `RecipeManager.CopyInspirationAsync`.
**Eksternt system og konfiguration:** REST-API med JSON i camelCase og nøglen i headeren `x-api-key`. Spec: `swagger.json`. Sektion `Mambeno`: `BaseUrl` (http(s)-adressen uden `/api/v1`, må være tom, men appen starter ikke med en ugyldig adresse), `ApiKey` (secret, tom = inspirationen vises ikke) og `RequestTimeoutSeconds` (standard 20). Mønster: full.

Servicen er tilstandsløs og logger ikke. `MambenoConfigurationProvider` læser sektionen ved hvert kald, så en ny nøgle virker uden genstart. `MambenoHttpClientFactory` sætter adresse, timeout og nøgle på HTTP-klienten `Mambeno`.

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `IsConfiguredAsync()` | – | Om `ApiKey` er sat, og `BaseUrl` er en http(s)-adresse. |
| `GetCategoriesAsync()` | `GET api/v1/categories` | Alle kategorier med antal opskrifter i API'ets rækkefølge (A–Å). |
| `GetCategoryAsync(int id)` | `GET api/v1/categories/{id}` | Én kategori, eller `null`. |
| `SearchRecipesAsync(SearchRecipesRequestDto request)` | `GET api/v1/recipes` | Én side opskrifter, der passer til alle filtre (søgning, kategori, tid, sortering, side). |
| `GetRecipeAsync(int id)` | `GET api/v1/recipes/{id}` | Én opskrift, eller `null`. |
| `GetStatusAsync()` | `GET Health` | Om API'et kører, og om dets data er friske. 503 er et normalt svar her. Bruges kun til fejlfinding. |

## Fejl
Alle fejl kastes som `MambenoException` med `StatusCode`, `Problem` (`MambenoProblem`) og `UpstreamStatusCode`. Beskeden er en kort dansk tekst. API'ets egen tekst er engelsk og kommer ikke med. Konfigurationsnøglerne står her og ikke i beskeden (projektets afvigelse 6). Beskeder indeholder aldrig nøglen.

| Situation | `Problem` | `StatusCode` | Besked |
|---|---|---|---|
| `ApiKey` er tom, eller `BaseUrl` er ikke en http(s)-adresse | `NotConfigured` | 500 | "Mambeno er ikke sat op endnu." |
| API'et kan ikke nås | `Offline` | 502 | "Mambeno kan ikke nås lige nu." |
| Intet svar inden `RequestTimeoutSeconds` | `Offline` | 504 | "Mambeno kan ikke nås lige nu." |
| 401: `ApiKey` er forkert | `Unauthorized` | 502 | "Mambeno afviste nøglen." |
| 403: `ApiKey` har ikke adgang | `Unauthorized` | 403 | "Mambeno afviste nøglen." |
| 400: et filter, API'et ikke accepterer | `Invalid` | 400 | "Mambeno kunne ikke bruge søgningen." |
| 404 ved enkeltopslag | – | – | Metoden returnerer `null`. |
| Andre fejlsvar (også 404 på en liste eller søgning) | `Failed` | API'ets statuskode | "Mambeno svarede med en fejl." |
| Svaret kan ikke læses | `Failed` | 502 | "Mambeno svarede med noget uventet." Endpoint og type står i den indre exception. |

## Faldgruber
- `BaseUrl` er API'ets rod. Stierne har selv `api/v1/` med, fordi `Health` ligger uden for versionen.
- Inspirationen er valgfri. Uden `ApiKey` skjuler madplanen den, og der laves ingen kald.
