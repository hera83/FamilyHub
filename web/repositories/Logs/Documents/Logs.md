# Logs (repository)

**Formål:** Søgning i appens log (`log.db`), som Serilog skriver.
**Brug det når:** opgaven skal læse eller søge i loggen, fx til fejlfinding.
**Brug det ikke til:** at skrive i loggen. Brug `ILogger<T>`. Kun Serilog og `LogCleanupWorker` skriver i `log.db`.
**Tabeller/filer:** tabellen `Logs` i `log.db` (stien fra `ConnectionStrings:Logs`, standard `app_dbs/log.db`). Ingen EF Core: ADO.NET, read-only.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `SearchAsync(SearchLogsDto search)` | Filter på level, delstreng i den renderede besked og UTC-tidsinterval (`FromUtc` inklusiv, `ToUtc` eksklusiv). Paging med `Page` (mindst 1) og `PageSize` (1-500). Nyeste først. Tomt resultat, hvis `log.db` ikke findes endnu. |

## Faldgruber
- Registreret som singleton (projektets afvigelse 4). Den holder ingen forbindelse åben, så det er sikkert.
- `Timestamp` er tekst i UTC, som sinken formaterer med den aktuelle kultur. Appen kører på dansk, så der står `2026-12-15T12.46.46.325` (punktum som tidsskilletegn). `LogMapper.NormalizedTimestampSql` og `NormalizeTimestamp` laver det om til `yyyy-MM-ddTHH:mm:ss.fff`, før der filtreres og parses. Brug altid dem, aldrig `Timestamp` direkte.
- Appen har ingen side til log-søgning. Repositoriet bruges af tests og kan bruges af en senere side.
