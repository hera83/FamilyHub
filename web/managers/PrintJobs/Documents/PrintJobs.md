# PrintJobs (manager)

**Formål:** Print for alle menuer: laver PDF'en (opskriftsark og indkøbsliste med QuestPDF), sender den til printserveren og følger jobbet, til det er udskrevet. Delt mellem alle skærme (singleton) med `event Action<PrintJob>? JobChanged`, så hver skærm kan fortælle om sine egne udskrifter.
**Brug det når:** opgaven skal printe noget eller vise printerens og udskrifternes status.
**Brug det ikke til:** at hente opskrifter eller indkøbslisten. Skærmen giver dem med (`RecipeDto`, `ShoppingList`), så manageren ikke kalder andre managers.
**Bruger:** `services/Print/` og `services/RecipeBook/` (kun `DownloadImageAsync` til opskriftens foto).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `IsConfiguredAsync()` | Om printeren er sat op. `false` = skærmene viser ingen print-knap. |
| `GetStatusAsync()` | Printserverens printere, og om de svarer lige nu. |
| `PrintRecipeAsync(RecipeDto recipe)` | Printer et opskriftsark. Med foto (i farver), hvis opskriften har et, og det kan hentes. Ellers uden foto (sort-hvid), og fejlen logges som advarsel. |
| `PrintShoppingListAsync(ShoppingList list)` | Printer indkøbslisten i sort-hvid. Overstregede varer kommer ikke med. |
| `PrintPdfAsync(ReadOnlyMemory<byte> pdf, PrintOptions? printOptions)` | Sender en PDF. Dokument og valg tjekkes først (`PrintValidation`). Printeren er `printOptions.PrinterId`, ellers `Print:PrinterId`, ellers den eneste printer på printserveren. |
| `PrintPdfAsync(Stream pdf, PrintOptions? printOptions)` | Det samme fra en stream (højst 75 MB). |
| `GetJobAsync(Guid id)` | Et jobs status nu, eller `null`. |
| `GetJobsAsync(PrintJobQuery? query)` | Job sendt med appens nøgle, nyeste først. |
| `CancelAsync(Guid id)` | Annullerer et job. |
| `RefreshActiveJobsAsync()` | Tjekker hvert fulgt job én gang (`PrintJobWorker`). |
| `WaitForJobsAsync()` | Venter, til et job sendes (`PrintJobWorker`, når intet følges). |

`ActiveJobs` og `HasActiveJobs` viser de job, der følges lige nu.

## Fejl
Fejl kastes som `PrintException` (se servicens `Documents/Print.md`). Manageren kaster selv:

| Situation | `Problem` | `StatusCode` | Besked |
|---|---|---|---|
| Printeren er ikke sat op | `NotConfigured` | 500 | "Printeren er ikke sat op endnu." |
| Dokumentet eller valgene er ugyldige (fx ikke en PDF, over 75 MB, 0 kopier eller forkerte sider) | `Invalid` | 400 | Teksten fra `PrintValidation`, fx "Kun PDF-dokumenter kan udskrives." |
| Printserveren har ingen printer | `NoPrinter` | 502 | "Printserveren har ingen printer." |
| Flere printere, og `Print:PrinterId` er tom | `NoPrinter` | 500 | "Der er flere printere. Vælg, hvilken Family Hub skal bruge." |

Manageren logger hver fejl fra printserveren én gang med printserverens egen tekst: `Offline`, `Unauthorized` og `Failed` som advarsel, resten som debug. Fejl, mens et job følges, logges som debug og prøves igen ved næste runde.

## Regler (`Rules/` og `Pdf/`)
- `PrintMapping`: oversættelsen mellem servicens Dtos og manageren (`ToJob`, `ToStatus`, `ToPage`, `ToRequest`).
- `PrintValidation`: tjek af dokument (PDF, højst 75 MB) og valg (kopier 1-99, sider som "2-5", "1,3" eller "3-").
- `PrintTexts`: de danske tekster til et jobs eller en printers problem ("Printeren mangler papir.").
- `PrintJobRules`: `status.Label()`, `status.IsFinished()`, `job.StatusText`, `job.Problem` og `printer.Problem`, så Dto'erne forbliver rene data.
- `Pdf/RecipePdf` og `Pdf/ShoppingListPdf`: de to dokumenter (A4, QuestPDF Community-licens).

## Faldgruber
- Job følges kun i hukommelsen og højst en time (`FollowFor`). De ligger på printserveren, så en genstart af appen mister kun beskederne om dem.
- `PrintJobWorker` tjekker hvert 3. sekund (`PollInterval`) og kun, mens noget printes.
- `JobChanged` kan komme fra enhver tråd og kun, når noget, en skærm viser, har ændret sig (status, problem, sider eller forsøg).
- Testene må aldrig printe for alvor. De bruger en falsk printserver.
