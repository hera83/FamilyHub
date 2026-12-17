# PrintJobs (manager)

**Formål:** Print for alle menuer: laver PDF'en (opskriftsark og indkøbsliste med QuestPDF), sender den til printserveren og følger jobbet, til det er udskrevet. Delt mellem alle skærme (singleton) med `event Action<PrintJob>? JobChanged`, så hver skærm kan fortælle om sine egne udskrifter.
**Brug det når:** opgaven skal printe noget eller vise printerens og udskrifternes status.
**Brug det ikke til:** at hente opskrifter eller indkøbslisten. Skærmen giver dem med (`RecipeDto`, `ShoppingList`), så manageren ikke kalder andre managers.
**Bruger:** den genererede klient `IPrint` (`services/Print/`, en ny klient pr. kald via `Func<IPrint>`, så en ny nøgle virker uden genstart), `IConfiguration` (sektionen `Print`, læst ved hvert kald i `PrintSetup`) og `services/RecipeBook/` (kun `DownloadImageAsync` til opskriftens foto, også Mambenos billede af en ret fra Mambeno). Appen bruger kun `GetHealthAsync`, `SubmitPrintJobsAsync`, `GetByIdPrintJobsAsync`, `GetAllPrintJobsAsync` og `CancelPrintJobsAsync`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `IsConfiguredAsync()` | Om printeren er sat op. `false` = skærmene viser ingen print-knap. |
| `GetStatusAsync()` | Printserverens printere, og om de svarer lige nu. |
| `PrintRecipeAsync(RecipeDto recipe)` | Printer et opskriftsark. Med foto (i farver), hvis opskriften har et, og det kan hentes. Ellers uden foto (sort-hvid), og fejlen logges som advarsel. |
| `PrintShoppingListAsync(ShoppingList list)` | Printer indkøbslisten i sort-hvid. Overstregede varer kommer ikke med. |
| `PrintPdfAsync(ReadOnlyMemory<byte> pdf, PrintOptions? printOptions)` | Sender en PDF. Dokument og valg tjekkes først (`PrintValidation`). Printeren (et GUID) er `printOptions.PrinterId`, ellers `Print:PrinterId`, ellers den eneste printer på printserveren. |
| `PrintPdfAsync(Stream pdf, PrintOptions? printOptions)` | Det samme fra en stream (højst 75 MB). |
| `GetJobAsync(Guid id)` | Et jobs status nu, eller `null`, når printserveren ikke kender det (404). |
| `GetJobsAsync(PrintJobQuery? query)` | Job sendt med appens nøgle, nyeste først (højst 500 pr. side). |
| `CancelAsync(Guid id)` | Annullerer et job. |
| `RefreshActiveJobsAsync()` | Tjekker hvert fulgt job én gang (`PrintJobWorker`). |
| `WaitForJobsAsync()` | Venter, til et job sendes (`PrintJobWorker`, når intet følges). |

`ActiveJobs` og `HasActiveJobs` viser de job, der følges lige nu.

## Fejl
Fejl kastes som `PrintException` (`Dtos/PrintException.cs`) med `Problem` (`PrintProblem`), statuskoden, appen svarer med, og printserverens statuskode (`UpstreamStatusCode`). Klienten kaster sine egne fejl (`HttpRequestException` med eller uden statuskode, `JsonException`, `InvalidOperationException`), og `PrintErrors` oversætter dem med en kort dansk besked. Klientens fejl er den indre exception (til loggen). Hvert kald har sin egen timeout (`Print:RequestTimeoutSeconds`, tre gange så lang, når et dokument sendes), og en timeout er `Offline` (504).

| Printserveren svarer | `Problem` | `StatusCode` | Besked |
|---|---|---|---|
| Kan ikke nås, eller svarer ikke i tide | `Offline` | 502/504 | "Printserveren kan ikke nås lige nu." |
| 401 eller 403 | `Unauthorized` | 502/403 | "Printserveren afviste nøglen." |
| 404 ved afsendelse | `NotFound` | 404 | "Printeren findes ikke på printserveren." |
| 404 ved et job | `NotFound` | 404 | "Udskriften findes ikke længere." (`GetJobAsync` giver `null`) |
| 409 ved afsendelse | `Conflict` | 409 | "Printeren er slået fra på printserveren." |
| 409 ved annullering af et job, appen stadig følger | `Conflict` | 409 | "Udskriften sendes til printeren lige nu. Prøv igen om lidt." |
| 409 ved annullering ellers | `Conflict` | 409 | "Udskriften er allerede færdig." |
| 400, 413 eller 422 | `Invalid` | samme | "Printeren kan ikke udskrive dokumentet." |
| 502, 503 eller 504 | `PrinterUnavailable` | samme | "Printeren svarer ikke." |
| Et svar, der ikke kan læses | `Failed` | 502 | "Printserveren svarede med noget uventet." |
| Alt andet | `Failed` | samme | "Printserveren svarede med en fejl." |

Klienten giver ikke printserverens egen forklaring videre, så statuskoden og kaldet afgør beskeden. Et vellykket svar er altid 200 for klienten: printserveren tager imod et job med 202 Accepted (dens OpenAPI siger 200), og `AcceptedAsOkHandler` (`infrastructure/Http/`, sat på print-klienten i `Program.cs`) gør 201 og 202 til 200, før klienten læser svaret. Uden den blev et modtaget job til `Failed` ("Printserveren svarede med en fejl."), selv om det blev udskrevet. Manageren kaster selv:

| Situation | `Problem` | `StatusCode` | Besked |
|---|---|---|---|
| Printeren er ikke sat op | `NotConfigured` | 500 | "Printeren er ikke sat op endnu." |
| Dokumentet eller valgene er ugyldige (fx ikke en PDF, over 75 MB, 0 kopier eller forkerte sider) | `Invalid` | 400 | Teksten fra `PrintValidation`, fx "Kun PDF-dokumenter kan udskrives." |
| Printserveren har ingen printer | `NoPrinter` | 502 | "Printserveren har ingen printer." |
| Flere printere, og `Print:PrinterId` er tom | `NoPrinter` | 500 | "Der er flere printere. Vælg, hvilken Family Hub skal bruge." |

Manageren logger hver fejl fra printserveren én gang med kaldet, `Problem` og printserverens statuskode, aldrig nøglen: `Offline`, `Unauthorized` og `Failed` som advarsel, resten som debug. Klientens egen log står på `Error` i `Program.cs`, så fejlene ikke logges to gange. Fejl, mens et job følges, logges som debug og prøves igen ved næste runde.

## Regler (`Rules/` og `Pdf/`)
- `PrintSetup`: sektionen `Print` (sat op, printerens GUID, timeouts) og tjekkene af adresse og printer, som `Program.cs` også bruger ved start.
- `PrintErrors`: oversættelsen af klientens fejl til `PrintException`.
- `PrintMapping`: oversættelsen mellem klientens Dtos og manageren (`ToJob`, `ToStatus`, `ToPage`, `ToRequest`). Tider uden tidszone læses som UTC (`Utc`), fordi printserveren gemmer UTC og sender nogle tider uden "Z".
- `PrintValidation`: tjek af dokument (PDF, højst 75 MB) og valg (kopier 1-99, sider som "2-5", "1,3" eller "3-").
- `PrintTexts`: de danske tekster til et jobs eller en printers problem ("Printeren mangler papir.").
- `PrintJobRules`: `status.Label()`, `status.IsFinished()`, `job.StatusText`, `job.Problem` og `printer.Problem`, så Dto'erne forbliver rene data.
- `Pdf/RecipePdf` og `Pdf/ShoppingListPdf`: de to dokumenter (A4, QuestPDF Community-licens).

## Faldgruber
- Job følges kun i hukommelsen og højst en time (`FollowFor`). De ligger på printserveren, så en genstart af appen mister kun beskederne om dem.
- `PrintJobWorker` tjekker hvert 3. sekund (`PollInterval`) og kun, mens noget printes.
- `JobChanged` kan komme fra enhver tråd og kun, når noget, en skærm viser, har ændret sig (status, problem, sider eller forsøg).
- Testene må aldrig printe for alvor. De bruger en falsk printserver, der svarer 202 på `Submit` som den rigtige.
- Kommer der igen en fejl med en statuskode, appen ikke kender ("Printserveren svarede med en fejl."), så står koden i loggen: `Print server call <kald> failed (Failed, <kode>)`.
