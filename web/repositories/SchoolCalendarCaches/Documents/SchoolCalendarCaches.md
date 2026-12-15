# SchoolCalendarCaches (repository)

**Formål:** De sidst hentede timer fra hvert skemas kalender-link, med de ændringer, ingen har markeret som set, så skemaet vises med det samme, også efter en genstart, eller når skolens server er nede.
**Brug det når:** skolekalenderens manager skal læse eller gemme de hentede timer.
**Brug det ikke til:** skemaerne selv (det er `SchoolSchedules`) eller at hente fra skolen (det er servicen `SchoolCalendar`).
**Tabeller/filer:** `SchoolCalendarCaches` (én række pr. skema, unik på `ScheduleId`)

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync()` | Alle skemaers hentede timer. |
| `SaveAsync(SchoolCalendarCacheDto cache)` | Gemmer ét skemas timer og erstatter det, der var gemt for skemaet før. |
| `AnyAsync()` | Findes der gemte timer? Bruges af importen af `skole/kalender/`. |

## Faldgruber
- `Events` og `Changes` er JSON i samme format som de gamle `skole/kalender/<id>.json`.
- Timerne gemmes i husstandens lokale tid, som de blev hentet (projektets afvigelse 8). Ellers ændres nøglerne til skjulte timer og noter. `FetchedAt` er UTC.
- `Source` er et fingeraftryk af linket (`Rules/SchoolCalendarLinks.SourceOf`), aldrig selve linket.
- En række for et skema, der ikke længere har et link, bliver liggende, men vises ikke (`SchoolCalendarManager.LoadAsync`).
- Titler, lokaler og beskrivelser kan være persondata. Log dem aldrig.
