# GlucoseClaims (repository)

**Formål:** Familiens reklamationer over sensorer, der ikke holdt deres dage: en kopi af sensoren (REF, LOT, fremstillet, holdbarhed og isætningsdatoen), hvornår og hvor den fejlede, fejlen og svarene på blankettens spørgsmål, og hvor reklamationen er (i kø, udfyldes, udfyldt, kunne ikke udfyldes, på vej, sendt eller måske sendt) med det, blanketten ville sende, og svaret, når den er sendt. Familiens egne data og persondata, delt af alle skærme.
**Brug det når:** blodsukker-menuen skal læse eller gemme en reklamation eller dens tilstand.
**Brug det ikke til:** medlemmets oplysninger til blanketten (det er repositoriet `GlucoseClaimProfiles`) eller sensorens skift (`GlucoseDevices`).
**Tabeller/filer:** `GlucoseClaims` (én række pr. reklamation, index på `MemberId` og `CreatedAt`)

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync()` | Alle reklamationer, ældste først. |
| `CreateAsync(Guid memberId, Guid? changeId, GlucoseClaimDetailsDto details, bool sendWhenFilled = false)` | Gemmer en ny reklamation i køen (`Queued`) og returnerer den med id og tidspunkt. `sendWhenFilled` er familiens ja til, at den sendes af sig selv, når den er udfyldt (kolonnen `SendWhenFilled`, step 93, falsk for ældre rækker). `changeId` er skiftet i `GlucoseDeviceChanges`, sensoren blev sat i med, eller `null`. |
| `UpdateAsync(Guid id, GlucoseClaimDetailsDto details, GlucoseClaimStateDto state)` | Erstatter svarene og tilstanden. `null`, hvis reklamationen ikke findes. |
| `SetStateAsync(Guid id, GlucoseClaimStateDto state)` | Erstatter kun tilstanden (status, `SendWhenFilled`, problem, forsøg, næste forsøg, hvornår den blev udfyldt, felterne, blanketten ville sende, og svaret: `SentAt`, `ReceiptReference`, `ReceiptRequestId`, `ReceiptText` og `ReceiptResponse`). `null`, hvis den ikke findes. |
| `DeleteAsync(Guid id)` | Sletter reklamationen. `false`, hvis der ikke var nogen række. |
| `RestoreAsync(GlucoseClaimDto claim)` | Sætter en slettet reklamation tilbage med samme id og tidspunkt (**Fortryd**). Gør intet, hvis den findes. |
| `DeleteForMemberAsync(Guid memberId)` | Sletter alle medlemmets reklamationer (medlemmet er fjernet) og returnerer antallet. |

## Faldgruber
- `CreateAsync`, `UpdateAsync` og `RestoreAsync` kaster `ArgumentException`, når LOT, holdbarhed, isætningsdato, datoen for fejlen, placeringen eller fejlen mangler. Resten er valgfrit. Repositoriet renser og tjekker ellers intet: `GlucoseClaimManager` renser og tjekker svarene (`Rules/SensorClaimRules`) og fjerner svar, fejlen ikke spørger om, før det gemmes.
- LOT er tekst (7-10 cifre på blanketten), ikke et tal som i `GlucoseDeviceChanges`, så et nul foran bliver stående.
- Fejlen, øjeblikket for sensorfejl 11, status og problemet gemmes som tekst (`AdhesiveLoosened`, `WarmUp`, `Filled`, `Unreachable`). Omdøb aldrig værdierne i `SensorClaimIssue`, `SensorClaimMoment`, `GlucoseClaimStatus` og `GlucoseClaimProblem`, ellers kan de gemte rækker ikke læses.
- Felterne, blanketten ville sende, er én JSON-kolonne (`FilledFieldsJson`, label og værdi). Ulæselig JSON giver ingen felter.
- Tidspunkterne (`CreatedAt`, `NextAttemptAt`, `FilledAt`, `SentAt`) er UTC og som `DateTimeOffset` med offset 0 i Dto'en. Datoerne er `DateOnly` uden tid.
- Id'erne fra svaret er højst 100 tegn og teksterne højst 4.000 (`GlucoseClaim.MaxReceiptReferenceLength` og `MaxReceiptTextLength`). Manageren forkorter dem.
- `MemberId` og `ChangeId` har ingen fremmednøgle. Et skift, der rettes, beholder sit id.
- Persondata: logges aldrig og slettes, når medlemmet fjernes.
