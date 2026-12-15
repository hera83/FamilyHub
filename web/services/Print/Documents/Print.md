# Print (service)

**Formål:** Alle kald til familiens printserver (Print API): printernes status og printjob (send, hent status, søg og annullér).
**Brug det når:** opgaven skal sende et dokument til printeren eller spørge printserveren om printere og job.
**Brug det ikke til:** at lave PDF'en eller følge et job, til det er færdigt. Det gør manageren `PrintJobs` (`managers/PrintJobs/`), som skærmene bruger.
**Eksternt system og konfiguration:** REST-API med JSON i camelCase og nøglen i headeren `x-api-key`. Spec: `swagger.json`. Sektion `Print`: `BaseUrl` (http(s)-adressen på printserveren, må være tom, men appen starter ikke med en ugyldig adresse), `ApiKey` (secret, tom = ingen print-knapper), `PrinterId` (printerens id på printserveren, tom = den eneste printer, appen starter ikke med andet end et positivt heltal) og `RequestTimeoutSeconds` (standard 20, tre gange så længe, når et dokument sendes). Mønster: full.

Servicen er tilstandsløs og logger ikke (manageren gør). `PrintConfigurationProvider` læser sektionen ved hvert kald, så en ny nøgle eller printer virker uden genstart. `PrintHttpClientFactory` sætter adresse, timeout og nøgle på HTTP-klienten `Print`.

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `IsConfiguredAsync()` | – | Om `ApiKey` er sat, og `BaseUrl` er en http(s)-adresse. |
| `GetConfiguredPrinterIdAsync()` | – | `Print:PrinterId`, eller `null`, når den er tom. |
| `GetHealthAsync()` | `GET Health` | Printserverens og printernes status. 503 (ingen printer online) er et normalt svar her. |
| `SubmitAsync(SubmitPrintJobRequestDto request)` | `POST Print/Submit` | Sender en PDF (base64) til én printer med kopier, farve, dobbeltsidet og sider. Svarer med jobbet, normalt `Queued`. |
| `GetJobAsync(Guid id)` | `GET Print/GetStatus/{id}` | Ét job, eller `null`, hvis printserveren ikke har det længere. |
| `SearchJobsAsync(SearchPrintJobsRequestDto request)` | `GET Print/GetAll` | Job sendt med appens nøgle, nyeste først, filtreret på printer og status. Højst 500 pr. side. |
| `CancelAsync(Guid id)` | `POST Print/Cancel/{id}` | Annullerer et job i køen eller på printeren. |

Printserverens øvrige endpoints (`Hp/*`, `Keys/*` og `Log`) bruges ikke af appen.

## Fejl
Alle fejl kastes som `PrintException` med `StatusCode` (det, appen ville svare med), `Problem` (`PrintProblem`), `UpstreamStatusCode` og `UpstreamDetail` (printserverens egen engelske tekst, kun til loggen). Beskeden er en kort dansk tekst, som familien kan se. Den nævner ikke konfigurationsnøglerne. De står her (projektets afvigelse 6). Beskeder indeholder aldrig nøglen.

| Situation | `Problem` | `StatusCode` | Besked |
|---|---|---|---|
| `ApiKey` er tom, eller `BaseUrl` er ikke en http(s)-adresse | `NotConfigured` | 500 | "Printeren er ikke sat op endnu." |
| Printserveren kan ikke nås | `Offline` | 502 | "Printserveren kan ikke nås lige nu." |
| Intet svar inden `RequestTimeoutSeconds` | `Offline` | 504 | "Printserveren kan ikke nås lige nu." |
| 401: `ApiKey` er forkert | `Unauthorized` | 502 | "Printserveren afviste nøglen." |
| 403: `ApiKey` har ikke adgang | `Unauthorized` | 403 | "Printserveren afviste nøglen." |
| 404 ved `SubmitAsync`: `PrinterId` findes ikke | `NotFound` | 404 | "Printeren findes ikke på printserveren." |
| 404 ved et job (`GetJobAsync` giver `null`) | `NotFound` | 404 | "Udskriften findes ikke længere." |
| 409 ved `SubmitAsync`: printeren er slået fra | `Conflict` | 409 | "Printeren er slået fra på printserveren." |
| 409 ved `CancelAsync`, mens jobbet sendes | `Conflict` | 409 | "Udskriften sendes til printeren lige nu. Prøv igen om lidt." |
| 409 ved `CancelAsync` på et færdigt job | `Conflict` | 409 | "Udskriften er allerede færdig." |
| 422: printeren kan ikke dobbeltsidet | `Invalid` | 422 | "Printeren kan ikke udskrive på begge sider." |
| 400: siderne findes ikke | `Invalid` | 400 | "Siderne findes ikke i dokumentet." |
| Andre 400, 413 og 422 | `Invalid` | samme | "Printeren kan ikke udskrive dokumentet." |
| 502, 503 og 504 fra printserveren: printeren svarer ikke | `PrinterUnavailable` | samme | "Printeren svarer ikke." |
| Andre fejlsvar | `Failed` | printserverens statuskode | "Printserveren svarede med en fejl." |
| Svaret kan ikke læses | `Failed` | 502 | "Printserveren svarede med noget uventet." Endpoint og type står i den indre exception. |

`NoPrinter` bruges ikke af servicen, men af manageren, når den selv skal finde printeren.

## Faldgruber
- `BaseUrl` er printserverens rod. Stierne (`Health`, `Print/...`) er relative til den.
- `Health` svarer 503 med samme indhold, når ingen printer er online. Det er en status og ikke en fejl.
- Et job er kun på printserveren. Genstartes printserveren, kan `GetJobAsync` give `null` for et job, der lige er sendt.
- Testene må aldrig printe for alvor. De bruger en falsk printserver (`.tests/web.tests/Support/FakePrintServer`).
