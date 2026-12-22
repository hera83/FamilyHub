# SchoolSchedules (repository)

**Formål:** Børnenes skoleskemaer: klasse eller semester, fag, rækker (timer og pauser), skemaets celler, skjulte timer og noter pr. dato, barnets ferier og linket til skolens kalender.
**Brug det når:** skemaerne skal læses eller gemmes.
**Brug det ikke til:** de hentede timer fra skolens kalender (det er `SchoolCalendarCaches`) eller at hente fra skolen (det er servicen `SchoolCalendar`).
**Tabeller/filer:** `SchoolSchedules` (én række pr. skema)

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync()` | Alle skemaer i fanernes rækkefølge (`Position`, derefter `CreatedAt`). |
| `GetByIdAsync(Guid id)` | Ét skema, eller `null`. |
| `SaveAllAsync(IReadOnlyList<SchoolScheduleDto> schedules)` | Gemmer listen i én gemning: nye skemaer tilføjes, eksisterende erstattes, og skemaer, der ikke er i listen, slettes. `Position` bliver pladsen i listen. |
| `AnyAsync()` | Findes der skemaer? Bruges af importen af `skole/skemaer.json`. |

## Faldgruber
- Fag, rækker, celler, justeringer (skjulte timer og noter) og ferier gemmes som JSON i kolonnerne `Subjects`, `Periods`, `Cells`, `Adjustments` og `Holidays`, fordi de altid læses og gemmes sammen med skemaet. Formatet er det samme som i den gamle `skole/skemaer.json` (camelCase, enums som tekst). Id'erne på fag og rækker og nøglerne på justeringerne bevares, så skjulte timer og noter rammer de samme timer.
- `Holidays` er en liste af `SchoolHolidayDto` (id, første og sidste feriedag som `DateOnly`). Kolonnen har standardværdien `[]`, så skemaer fra før step 65 har ingen ferier. Den gamle `skemaer.json` havde ingen ferier.
- `Level` gemmes som tekst (`PrimarySchool`, `Gymnasium`, `University`).
- `SchoolScheduleManager` rydder op i skemaerne (`Rules/ScheduleEdits.Normalized`), før de gemmes. Repositoriet gemmer det, det får.
- `FeedUrl` indeholder en privat nøgle til skolens kalender. Log den aldrig.
- Medlemmet gemmes kun som id uden fremmednøgle (projektets afvigelse 22).
