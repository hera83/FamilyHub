# SchoolCalendars (manager)

**Formål:** Timerne fra gymnasie- og universitetsskemaernes kalender-links: hent i baggrunden og med **Opdater nu**, gem dem, så skemaet vises uden forbindelse, og find ændringer i ugen på skærmen, til nogen trykker **Markér som set**.
**Brug det når:** en side skal vise timerne fra et link, hente et nyt link, vise status eller ændringer, eller når baggrundsjobbet skal hente.
**Brug det ikke til:** skemaerne selv (det er `managers/SchoolSchedules/`) eller familiens kalender (det er `managers/Calendars/`).
**Bruger:** `ISchoolCalendarService` (`services/SchoolCalendar/`), `ISchoolScheduleRepository` (kun læsning af skemaerne og deres links), `ISchoolCalendarCacheRepository` og `IHubClock`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `Changed` | Sendes efter hver hentning, fejl og **Markér som set**. Kan komme fra en anden tråd. |
| `LoadAsync()` | Læser de gemte timer fra `app.db` for skemaer, der bruger et link. Kaldes én gang i `Program.cs` efter skemaerne. |
| `EventsFor(scheduleId)`, `StatusOf(scheduleId)` | Timerne og status (`FeedStatus`: sidste hentning, sidste forsøg og `SchoolCalendarProblem`) fra hukommelsen. |
| `ChangesFor(scheduleId)` | Ændringer, ingen har markeret som set, fra i dag og frem. |
| `AcknowledgeAsync(scheduleId)` | **Markér som set**: fjerner ændringerne og gemmer det. |
| `FetchAsync(url)` | Henter et nyt link uden at gemme (dialogen **Hent skema**). `SchoolCalendarException` med en dansk besked, når det ikke virker. |
| `SaveAsync(scheduleId, events)` | Gemmer timerne fra `FetchAsync` som udgangspunkt. Intet er en ændring. |
| `RefreshAsync(scheduleId)` | **Opdater nu**. En fejl gemmes i status, og de gamle timer bliver vist. |
| `RefreshDueAsync()` | Bruges af `SchoolCalendarSyncWorker`: henter de links, der er forfaldne (hvert 30. minut, 10 minutter efter en fejl). |

## Låsen
Alt, der ændrer ét skemas timer (`SaveAsync`, `RefreshAsync`, `AcknowledgeAsync` og baggrundsjobbets hentning), kører under skemaets egen lås. **Markér som set** under en hentning venter, til hentningen er færdig, så den ikke bliver fortrudt. Baggrundsjobbet springer et skema over, som **Opdater nu** er ved at hente, så det bliver hentet én gang.

## Regler (`Rules/`)
- `FeedChanges`: finder flyttede, aflyste, nye og ændrede timer i ugen på skærmen fra i dag, lægger dem sammen med de ventende og skriver dem på dansk.
- `LessonDetails`: læser en times beskrivelse fra Moodle (hold, kursus, underviser) uden links og e-mailadresser.
- `SchoolCalendarLinks`: `webcal://` til `https://`, Moodles links for én uge eller måned til de næste 60 dage, værten til visning og et fingeraftryk af linket (`SourceOf`).

## Faldgruber
- Linket indeholder en privat nøgle. Loggen skriver kun værten.
- Timerne gemmes i husstandens lokale tid (projektets afvigelse 8), og `FetchedAt` i UTC. Manageren omregner til husstandens tid ved indlæsning.
- Kommer timerne fra en anden adresse end sidst (fingeraftrykket er ændret), er hentningen et nyt udgangspunkt uden ændringer.
- Manageren kalder ikke `SchoolScheduleManager`. Skemaerne læses direkte fra repositoriet.
