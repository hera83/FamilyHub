# GoogleAccounts (repository)

**Formål:** De Google-konti, kalenderen læser fra, med deres krypterede refresh token.
**Brug det når:** opgaven handler om, hvilke Google-konti der er forbundet.
**Brug det ikke til:** kalendere, aftaler eller kald til Google (det er `CalendarPreferences`, `CalendarSnapshots` og servicen `Google`).
**Tabeller/filer:** `GoogleAccounts`

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync()` | Alle konti, den først forbundne først. |
| `SaveAsync(GoogleAccountDto account)` | Tilføjer kontoen, eller opdaterer den med samme `GoogleUserId` (forbundet igen). En ny række beholder `Id`, når det er sat, så "Fortryd" efter en fjernelse giver samme konto tilbage. Returnerer det gemte. |
| `SaveAllAsync(IEnumerable<GoogleAccountDto> accounts)` | Som `SaveAsync` for flere konti i én gemning, så enten alle eller ingen gemmes. Bruges af importen. |
| `DeleteAsync(Guid id)` | Sletter kontoen. `true`, hvis den fandtes. |
| `AnyAsync()` | Findes der forbundne konti? Bruges af importen af `kalender/google-konti.json`. |

## Faldgruber
- `ProtectedRefreshToken` er krypteret med ASP.NET Data Protection (formål `FamilyHub.Calendar.GoogleRefreshToken.v1`) og kan kun læses med nøglerne i tabellen `DataProtectionKeys`. Tag altid backup af hele `app.db`.
- E-mailadressen er persondata. Log `Id` i stedet.
- `ConnectedAt` er UTC.
