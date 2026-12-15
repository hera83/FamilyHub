# SchoolCalendar (service)

**Formål:** Henter og læser en skoles kalender i iCalendar-format (fx Moodles eksport eller et gymnasiums iCal-link) og returnerer timerne i perioden.
**Brug det når:** timerne skal hentes fra et skemas kalender-link.
**Brug det ikke til:** de gemte timer (det er repositoriet `SchoolCalendarCaches`) eller at afgøre, hvornår der skal hentes, og hvad der er ændret (det er `managers/SchoolCalendars/`).
**Eksternt system og konfiguration:** skolens kalender-server. Adressen er skemaets eget link og kommer med hvert kald. Sektion `SchoolCalendar` (`RequestTimeoutSeconds`, standard 30). Mønster: light med HTTP, tilpasset: ingen base-adresse, en navngiven `HttpClient` (`SchoolCalendar`), der ikke logger, og timeout læst ved hvert kald.

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `GetEventsAsync(Uri address, DateTimeOffset from, DateTimeOffset to, TimeZoneInfo fallbackZone)` | `GET <skemaets link>` | Timerne i perioden (`IcsEventDto`) med gentagelser udfoldet. Aflyste timer, afleveringer uden længde og heldagsbegivenheder er udeladt. Tider uden tidszone læses i `fallbackZone`. |

`IcsParser` er den rene parser bag metoden (folding, escapes, `TZID`, `RRULE` med `UNTIL`/`COUNT`/`INTERVAL`/`BYDAY`, `EXDATE`, `RECURRENCE-ID`). Hver time får en nøgle (`UID` og seriens starttidspunkt), som skjulte timer og ændringer bruger.

## Fejl (`SchoolCalendarException`)
| Udfald | Statuskode | `Problem` |
|---|---|---|
| Linket starter ikke med http(s) | 400 | `InvalidLink` |
| Skolen svarer 401 eller 403 | 403 | `Rejected` |
| Skolen svarer 404 eller 410 | 404 | `Rejected` |
| Andre fejlsvar fra skolen | 502 | `Offline` |
| Skolen kan ikke nås | 502 | `Offline` |
| Timeout (`SchoolCalendar:RequestTimeoutSeconds`) | 504 | `Offline` |
| Svaret er ikke en kalender, eller det er over 10 MB | 502 | `NotCalendar` |

Beskederne er danske, fordi familien ser dem i dialogen og på skolesiden.

## Faldgruber
- Linket indeholder en privat nøgle. Det må aldrig logges eller stå i en exception. Kun værten må vises (`Rules/SchoolCalendarLinks.HostOf`). Derfor logger den navngivne `HttpClient` intet (`RemoveAllLoggers()` i `Program.cs`).
- `webcal://` laves om til `https://`, og Moodle-links for én uge eller måned hentes som de næste 60 dage. Det sker i manageren (`Rules/SchoolCalendarLinks.TryNormalize`), før servicen kaldes.
