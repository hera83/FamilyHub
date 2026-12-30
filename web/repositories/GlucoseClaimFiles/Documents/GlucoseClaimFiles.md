# GlucoseClaimFiles (repository)

**Formål:** Filerne, der hører til familiens reklamationer over sensorer: den udfyldte reklamationsblanket som PDF (`FilledForm`, step 82) og efter en afsendelse de bekræftede oplysninger (`ConfirmedForm`, siden efter **Næste**) og kvitteringen (`Receipt`, siden efter **Send**, step 86). Højst én af hver pr. reklamation. Repositoriet ejer både rækken i `app.db` og filen i `app_files/` (files.md). Persondata (pumpebrugerens oplysninger).
**Brug det når:** en reklamations fil skal gemmes, vises eller slettes.
**Brug det ikke til:** selve reklamationen og dens tilstand (det er repositoriet `GlucoseClaims`).
**Tabeller/filer:** `GlucoseClaimFiles` (index på `ClaimId`, unik på `RelativePath`) + filerne i `app_files/GlucoseClaimFiles/<guid>.pdf`. `app_files/` er `AppFiles:Path` (standard `app_files` i appens mappe).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync()` | Alle reklamationers filer, ældste først. |
| `GetByIdAsync(Guid id)` | Én fil (uden sti), eller `null`. |
| `GetContentAsync(Guid id)` | Filen og den fulde sti på disken, eller `null`, når rækken eller filen mangler. Stien kommer altid fra rækken og tjekkes, så den ligger under `app_files/`. |
| `SaveAsync(CreateGlucoseClaimFileDto dto, Stream content)` | Skriver filen først (streamet, højst 20 MB, ikke tom) og rækken bagefter og erstatter reklamationens tidligere fil af samme type i samme gemning. Kan rækken ikke gemmes, slettes filen igen. Kun typerne i `Extensions` (`application/pdf`). Kaster `ArgumentException` ved en anden type, et filnavn uden tegn eller over 200 tegn og en tom eller for stor fil. |
| `DeleteForClaimsAsync(IReadOnlyCollection<Guid> claimIds, GlucoseClaimFileKind? kind)` | Sletter reklamationernes rækker og filer (kun én type, når `kind` er sat) og returnerer antallet af rækker. |
| `RemoveStrayAsync(IReadOnlyCollection<Guid> claimIds)` | Oprydning ved opstart: rækker for reklamationer, der ikke er i listen (med deres filer), rækker, hvis fil mangler, og filer i mappen med repositoriets egne navne (32 hex-tegn og en endelse), som ingen række kender. Andre filer røres aldrig. |

## Faldgruber
- Filen gemmes som `<guid>.<endelse>` med en ny GUID, aldrig med det givne filnavn, som kun bruges, når filen vises.
- Rækkefølgen sikrer, at der aldrig ligger en række uden fil: ved gemning filen før rækken, ved sletning rækken før filen. En fil, der ikke kan slettes, bliver liggende uden række, og den næste opstart sletter den (`RemoveStrayAsync`, kaldt af `GlucoseClaimManager.LoadAsync`).
- `ClaimId` har ingen fremmednøgle (som husstanden, afvigelse 22): `GlucoseClaimManager` sletter filerne med reklamationen.
- `Kind` gemmes som tekst (`FilledForm`, `ConfirmedForm` og `Receipt`). Omdøb aldrig værdierne i `GlucoseClaimFileKind`.
- Tidspunktet (`CreatedAt`) er UTC og som `DateTimeOffset` med offset 0 i Dto'en.
