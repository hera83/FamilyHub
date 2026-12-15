# Calendars (manager)

**Formål:** Familiens kalender, som alle skærme deler: de forbundne Google-konti, familiens valg pr. kalender og en lokal kopi af aftalerne omkring i dag. Skærmen viser kalenderen med det samme, også efter en genstart uden internet.
**Brug det når:** en side skal vise aftaler eller kalendere, oprette, rette eller slette en aftale, forbinde eller fjerne en Google-konto eller ændre en kalenders valg.
**Brug det ikke til:** husstanden (det er `managers/Households/`) eller skolens kalendere (det er `managers/SchoolCalendars/`).
**Bruger:** `IGoogleService` (`services/Google/`), `IGoogleAccountRepository`, `ICalendarPreferenceRepository`, `ICalendarSnapshotRepository` og `IHouseholdRepository` (kun til at gætte en ny kalenders medlem). Desuden `IHubClock`, `TimeProvider` og `IDataProtectionProvider`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `Changed` | Sendes efter hver ændring (aftaler, kalendere, konti, status). Kan komme fra en anden tråd. |
| `SyncInterval` | Hvor tit `CalendarSyncWorker` synkroniserer (`Calendar:WorkerIntervalSeconds`, standard 300). |
| `IsConfigured` | Om Google-klienten er sat op (`Google:ClientId` og `Google:ClientSecret`, eller `Google:KeyFile`). Tjekkes ved start, ved hver synkronisering og af `CheckConfigurationAsync`. |
| `Accounts`, `Status`, `HasData` | De forbundne konti, synkroniseringens status (`CalendarSyncStatus` med `SyncProblem`) og om der er hentet aftaler mindst én gang. |
| `Calendars` | Alle kalendere fra de forbundne konti med familiens valg (`CalendarDto`). Skærmene kobler dem med husstanden via `Rules/CalendarOwners.Resolve`. |
| `LoadAsync()` | Læser konti, valg og den lokale kopi fra `app.db`. Kaldes én gang i `Program.cs` efter importen af de gamle data. En kopi, der ikke kan læses, logges og hentes igen. |
| `CheckConfigurationAsync()` | Tjekker Google-konfigurationen igen, så en ny nøglefil virker uden genstart. |
| `GetEvents(from, toExclusive)` | Aftaler fra synlige kalendere i perioden, sorteret efter start. Fra hukommelsen, uden kald til Google. |
| `EnsureLoadedAsync(from, toExclusive)` | Henter måneder uden for det lokale vindue (2 måneder tilbage og 13 frem), når en side viser dem. `false`, hvis Google ikke kunne nås. |
| `BeginSignInAsync(redirectUri)` | Starter et login hos Google med PKCE og returnerer Googles side. Login gemmes i 15 minutter (`Rules/GoogleSignIn.Lifetime`). |
| `CompleteSignInAsync(state, code)` | Afslutter login, gemmer kontoen med krypteret refresh token og starter en synkronisering. `null`, hvis login er ukendt, brugt eller udløbet. |
| `RemoveAccountAsync(account)`, `RestoreAccountAsync(account)` | Fjerner kontoen og dens kalendere med det samme. Fortryd lægger den tilbage med samme id. |
| `UpdatePreferenceAsync(calendarId, update)` | Ændrer en kalenders valg (synlig, medlem, farve). En kalender, der bliver synlig, giver en ny synkronisering. |
| `AddEventAsync(draft)`, `UpdateEventAsync(original, draft)`, `DeleteEventAsync(event)`, `RestoreEventAsync(event)` | Skriver i Google og viser ændringen med det samme. Ændringer og sletninger giver aldrig gæster besked (`sendUpdates=none`). En rettelse uden ændringer sendes ikke. |
| `CanChange(event)` | Om aftalen må ændres herfra: ikke invitationer, låste aftaler eller kalendere uden skriveadgang. |
| `RequestSync()`, `WaitForNextSyncAsync()`, `SyncAsync()` | Bruges af `CalendarSyncWorker`. `SyncAsync` henter kalendere og aftaler fra alle konti og kan kaldes når som helst. |

## Regler (`Rules/`)
- `GoogleEventMapping`: Googles kalendere og aftaler til appens Dtos og tilbage (ny aftale, ændring, fortryd). Tider gemmes, som Google giver dem (projektets afvigelse 8).
- `CalendarMatching`: gætter en ny kalenders familiemedlem ud fra navnet og vælger en fælles farve, der ikke er brugt.
- `CalendarSources.Merge`: samme kalender fra to konti vises én gang, helst fra en konto, der må skrive.
- `CalendarOwners.Resolve`: kobler kalendere og husstand. Medlemmernes kalendere først i husstandens rækkefølge, derefter fælles kalendere efter navn.
- `GoogleSignIn`: login-tidens længde, tilfældige tokens og om login må startes fra adressen (Google tillader kun `localhost` eller https).

## Fejl
| Udfald | `SyncProblem` | Hvad sker der |
|---|---|---|
| Google svarer ikke, eller der er timeout | `Offline` | Den lokale kopi vises, og næste runde prøver igen. |
| Googles adgang er trukket tilbage (`invalid_grant`), eller nøglerne kan ikke dekryptere tokenet | `NeedsReconnect` | Kontoen markeres og springes over, til den forbindes igen. Aftalerne vises stadig. |
| Appens egen nøgle afvises (`invalid_client`) eller andre fejl fra Google | `Failed` | Kontoen markeres ikke. Det er nok at rette `Google:ClientId`/`Google:ClientSecret`. |
| Adgangsnøglen afvises før tid (401) | – | En ny adgangsnøgle hentes, og kaldet prøves én gang til. |

## Faldgruber
- Singleton med delt tilstand (projektets afvigelse 4). Komponenter abonnerer på `Changed` og afmelder sig i `Dispose`.
- Refresh tokens krypteres med formålet `RefreshTokenPurpose` (uændret fra den gamle `kalender/google-konti.json`). Ændres formålet, kan de gemte tokens ikke læses, og alle konti skal forbindes igen.
- Loggen indeholder aldrig e-mails, kalender-id'er eller kalendernavne, kun kontoens id (Guid).
- Den lokale kopi gemmes kun, når kalendere eller aftaler har ændret sig.
- Manageren læser husstanden via `IHouseholdRepository`, ikke via husstandens manager (managers kalder ikke hinanden).
