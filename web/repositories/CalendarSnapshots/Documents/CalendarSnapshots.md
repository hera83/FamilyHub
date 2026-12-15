# CalendarSnapshots (repository)

**Formål:** Den lokale kopi af kalenderne og aftalerne fra to måneder før til tretten måneder efter den aktuelle måned, så skærmen viser kalenderen med det samme, også efter en genstart uden internet.
**Brug det når:** kalenderen skal læse eller gemme sin kopi.
**Brug det ikke til:** at hente fra Google (det er servicen `Google`) eller familiens valg pr. kalender (det er `CalendarPreferences`).
**Tabeller/filer:** `CalendarSnapshots` (én række)

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAsync()` | Kopien, eller `null`, hvis der ikke er gemt nogen. Kaster `JsonException`, hvis indholdet ikke kan læses. |
| `SaveAsync(CalendarSnapshotDto snapshot)` | Erstatter kopien. |
| `AnyAsync()` | Findes der en kopi? Bruges af importen af `kalender/cache.json`. |

## Faldgruber
- Kopien gemmes som én JSON-værdi i kolonnen `Content`, fordi den altid læses og erstattes samlet. Formatet er det samme som i den gamle `kalender/cache.json`.
- Tiderne er i husstandens tidszone med offset, som Google sender dem (projektets afvigelse 8). `CalendarManager` gemmer kun, når indholdet har ændret sig.
- Kalender-id'er og titler kan være persondata. Log dem aldrig.
