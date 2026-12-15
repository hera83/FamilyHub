# CalendarPreferences (repository)

**Formål:** Familiens valg for hver Google-kalender: vises den, hvilket familiemedlem den tilhører, og hvilken farve en fælles kalender har.
**Brug det når:** opgaven handler om, hvordan en kalender vises.
**Brug det ikke til:** selve kalenderne og aftalerne (de kommer fra Google og ligger i `CalendarSnapshots`).
**Tabeller/filer:** `CalendarPreferences`

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync()` | Valgene for alle kalendere, der er set indtil nu, i den rækkefølge de blev fundet. |
| `SaveAsync(IEnumerable<CalendarPreferenceDto> preferences)` | Tilføjer eller opdaterer valgene pr. `CalendarId` i én gemning. Andre kalendere bliver, som de er. |
| `AnyAsync()` | Findes der valg? Bruges af importen af `kalender/kalendere.json`. |

## Faldgruber
- `MemberId` er familiemedlemmets id uden fremmednøgle (projektets afvigelse 22). Slettes medlemmet, vises kalenderen som "Fælles".
- Valgene slettes ikke, når en konto fjernes. Forbindes kontoen igen, er valgene der stadig.
