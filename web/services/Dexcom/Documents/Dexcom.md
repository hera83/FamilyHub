# Dexcom (service)

**Formål:** Blodsukkermålinger fra familiens eget API foran Dexcom: seneste måling, målinger i et tidsrum og API'ets status. Kun læsning.
**Brug det når:** opgaven skal hente blodsukkermålinger.
**Brug det ikke til:** familiens indstillinger for blodsukker (målområde og graf). De ligger i `app.db` (repositoriet `GlucosePreferences`), og `GlucoseManager` ejer dem.
**Eksternt system og konfiguration:** REST-API med JSON i camelCase og nøglen i headeren `x-api-key`. Spec: `swagger.json` (API'et har også `Keys` og `Log` til administration, som appen ikke bruger). Sektion `Dexcom`: `BaseUrl` (API'ets rod, må være tom, men appen starter ikke med en ugyldig adresse), `ApiKey` (secret, en standard-nøgle `ak_…` og aldrig API'ets master-nøgle, tom = blodsukker er ikke sat op), `RequestTimeoutSeconds` (standard 15) og `WorkerIntervalSeconds` (standard 60, læses af `GlucoseSyncWorker`). Mønster: full.

Servicen er tilstandsløs og logger ikke. `DexcomConfigurationProvider` læser sektionen ved hvert kald, så en ny nøgle virker uden genstart. `DexcomHttpClientFactory` sætter adresse, timeout og nøgle på HTTP-klienten `Dexcom`.

Målingerne er helbredsdata. Servicen gemmer dem ikke, og en exception indeholder aldrig en måling.

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `IsConfiguredAsync()` | – | Om `ApiKey` er sat, og `BaseUrl` er en http(s)-adresse. |
| `GetLatestAsync()` | `GET Dexcom/Latest` | Den nyeste måling, altid med tid og værdi. Den kan være gammel, hvis sensoren er uden for rækkevidde. |
| `GetReadingsAsync(DateTimeOffset from, DateTimeOffset to)` | `GET Dexcom/Readings?From=…&To=…` | Alle målinger i perioden. Tidspunkterne sendes i UTC med `Z`. En måling uden tid eller værdi kommer med, så kalderen kan springe den over. |
| `GetHealthAsync()` | `GET Health` | Om API'et kører og stadig får målinger fra Dexcom. 503 er et normalt svar her. Bruges kun til fejlfinding. |

## Fejl
Alle fejl kastes som `DexcomException` med `StatusCode`, `Problem` (`DexcomProblem`), `UpstreamStatusCode` og `UpstreamDetail` (API'ets egen engelske tekst fra ProblemDetails, kun til loggen). Beskeden er en kort dansk tekst. Konfigurationsnøglerne står her og ikke i beskeden (projektets afvigelse 6). Beskeder indeholder aldrig nøglen eller en måling.

| Situation | `Problem` | `StatusCode` | Besked |
|---|---|---|---|
| `ApiKey` er tom, eller `BaseUrl` er ikke en http(s)-adresse | `NotConfigured` | 500 | "Blodsukker er ikke sat op endnu." |
| Perioden slutter, før den begynder (intet kald) | `Invalid` | 400 | "Perioden slutter, før den begynder." |
| API'et kan ikke nås | `Offline` | 502 | "Blodsukkermåleren kan ikke nås lige nu." |
| Intet svar inden `RequestTimeoutSeconds` | `Offline` | 504 | "Blodsukkermåleren kan ikke nås lige nu." |
| 401: `ApiKey` er forkert | `Unauthorized` | 502 | "Blodsukkermåleren afviste nøglen." |
| 403: `ApiKey` har ikke adgang | `Unauthorized` | 403 | "Blodsukkermåleren afviste nøglen." |
| 404, eller et tomt svar (fx 204) | `NoData` | 404 | "Der er ingen målinger endnu." |
| 400: en periode, API'et ikke accepterer | `Invalid` | 400 | "Blodsukkermåleren kunne ikke bruge perioden." |
| Andre fejlsvar (også 503 uden for `Health`) | `Failed` | API'ets statuskode | "Blodsukkermåleren svarede med en fejl." |
| Svaret kan ikke læses, eller den seneste måling mangler tid eller værdi | `Failed` | 502 | "Blodsukkermåleren svarede med noget uventet." Endpoint og type står i den indre exception. |

## Faldgruber
- `BaseUrl` er API'ets rod, fx `https://dexcom.appcore.cc`. En adresse med en sti (`https://…/glucose`) bevarer stien.
- Brug en standard-nøgle. API'ets master-nøgle giver også adgang til nøgler og log, som appen aldrig skal have.
- `Health` svarer 503 med samme indhold, når der ikke er kommet målinger i et stykke tid. Det er et svar og ikke en fejl.
