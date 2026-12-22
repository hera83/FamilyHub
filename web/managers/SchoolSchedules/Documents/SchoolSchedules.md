# SchoolSchedules (manager)

**Formål:** Børnenes skoleskemaer, som alle skærme deler: tilføj, ret, fjern og fortryd, og reglerne for uger, timer, perioder, skjulte timer og noter pr. dato og ferier.
**Brug det når:** en side skal vise eller ændre et skema, eller forsidens kort skal vise, hvornår børnene har fri.
**Brug det ikke til:** timerne fra skolens kalender-link (det er `managers/SchoolCalendars/`) eller husstanden (det er `managers/Households/`).
**Bruger:** `ISchoolScheduleRepository` (`repositories/SchoolSchedules/`).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `Changed` | Sendes efter hver gemning. Kan komme fra en anden tråd. En abonnent, der fejler, logges og stopper ikke de andre. |
| `Schedules`, `Find(id)` | Skemaerne i fanernes rækkefølge, fra hukommelsen. |
| `LoadAsync()` | Læser skemaerne fra `app.db`. Kaldes én gang i `Program.cs` efter importen af de gamle data. |
| `AddAsync(schedule)` | Tilføjer et skema sidst. `InvalidOperationException`, når der er 12 (`Rules/ScheduleEdits.MaxSchedules`). |
| `UpdateAsync(id, update)` | Ændrer ét skema ud fra den nyeste version. Returnerer det gemte skema, eller `null`, hvis det er fjernet på en anden skærm. |
| `UpdateManyAsync(ids, update)` | Ændrer flere skemaer i én gemning (fx samme ferie for flere børn med **Også for …**). Returnerer de gemte skemaer i fanernes rækkefølge uden dem, der er fjernet imens, og sender `Changed` én gang. Fejler gemningen, ændres ingen af dem. |
| `RemoveAsync(id)`, `RestoreAsync(schedule, index)` | Fjerner et skema og lægger det tilbage på sin plads ved **Fortryd**. |

Alle ændringer gemmes under én lås og bygger på den nyeste version, så to skærme, der retter i hver sin time, ikke overskriver hinanden. En gemning, der fejler, ændrer intet på skærmene.

## Regler (`Rules/`)
- `ScheduleEdits`: oprydningen før hver gemning og ved importen (`Normalized`: gyldigt trin og klassebogstav, trimmede navne, rækker i tidsorden uden tomme rækker, ingen celler eller justeringer for rækker eller fag, der er væk, og grænserne for antal og længder) og ændringer af én celle eller én justering (`WithCell`, `WithAdjustment`, som også fjerner justeringer før den viste uge, og `WithoutAdjustments`, som også fjerner ferierne, så indstillingerne viser det faste skema).
- `ScheduleRules`: ugen, siden viser (næste uge i weekenden), ugenumre og lige/ulige uge, dagens tider, hvilken time der er nu, og forsidens kort.
- `SchoolWeek`: én uges skema med skjulte timer, noter og timerne fra kalender-linket lagt ind. En feriedag har ingen timer, heller ikke fra kalender-linket, og dagens tekst er »Ferie« (`EndText`, `IsHoliday`, `HolidayOn`).
- `SchoolHolidays`: barnets ferier (fra og til, begge dage med). `WithHoliday` lægger en ferie til og slår den sammen med en, den overlapper eller rører (kun en weekend imellem), så længe den samlede ferie højst er 180 dage, og fjerner ferier, der sluttede før `keepFrom` (skærmen giver denne uges mandag). `WithoutHoliday`, `WithoutHolidays`, `HolidayOn`/`IsOnHoliday` og `HolidaysFrom` (de ferier, der ikke er slut). `Normalized` (kaldt fra `ScheduleEdits.Normalized`): fra og til i rækkefølge, højst 180 dage, ingen dubletter og højst 50 ferier. De danske tekster: `RangeText` (»15.–19. februar«), `SummaryText` (»5 skoledage · om 3 uger«) og `PeriodText`.
- `PeriodPlanner`: standarddagen for hver skoleform og rækker beregnet ud fra en kalenders timer.
- `SubjectCatalog`: fag og farver, der foreslås til et klassetrin.
- `SchoolLevels`: skoleformens trin og navne (`6.a`, `2.g`, `3. semester`) og om skemaet bruger et kalender-link (`UsesFeed`).

## Faldgruber
- Uge 53 findes (fx 28. december 2026 til 3. januar 2027). Den er ulige, ligesom uge 1 bagefter, så skemaer med lige/ulige uger har den ulige uges fag to uger i træk.
- Skjulte timer og noter gælder én dato. Nøglen er dato + række for faste skemaer og timens nøgle fra kalenderen for skemaer med link.
- En ferie gælder alle dage fra og til, også weekenden. Den skjuler timer, ændringer og skjulte timer på dagene, men sletter dem ikke, så de kommer igen, hvis ferien fjernes. Forsidens kort (`ScheduleRules.WidgetDay`) springer et barn med ferie over.
