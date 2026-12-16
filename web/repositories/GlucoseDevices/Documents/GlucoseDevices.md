# GlucoseDevices (repository)

**Formål:** Hvilket udstyr hvert familiemedlem i blodsukker-API'et bruger (sensor og/eller indstik), hvor mange dage det holder, og hvornår det sidst blev skiftet. Familiens egne data, delt af alle skærme.
**Brug det når:** blodsukker-menuen skal læse eller gemme sensor og indstik.
**Brug det ikke til:** medlemmerne selv eller målingerne. De kommer fra servicen `Dexcom`.
**Tabeller/filer:** `GlucoseDevices` (unik på `MemberId` og `Kind`)

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync()` | Alle medlemmers udstyr, sorteret efter medlem og type. |
| `SaveAsync(GlucoseDeviceDto device)` | Gemmer udstyret med upsert på medlem og type (interval og skiftetidspunkt). |
| `DeleteAsync(Guid memberId, GlucoseDeviceKind kind)` | Medlemmet bruger ikke længere udstyret. `false`, hvis der ikke var nogen række. |
| `DeleteForMemberAsync(Guid memberId)` | Sletter alt medlemmets udstyr (medlemmet er fjernet) og returnerer antallet. |

## Faldgruber
- En række betyder, at medlemmet bruger udstyret. Der er ingen kolonne for "bruges ikke".
- `MemberId` er medlemmets id i blodsukker-API'et og har ingen fremmednøgle. Et medlem, der fjernes og tilføjes igen, får et nyt id og starter forfra.
- Repositoriet tjekker ikke intervallet eller skiftetidspunktet. `GlucoseDeviceManager` holder intervallet inden for 1-30 dage og afviser et tidspunkt i fremtiden, før det gemmes.
- `Kind` gemmes som tekst (`Sensor`, `InfusionSet`). Omdøb aldrig værdierne i `GlucoseDeviceKind`, ellers kan de gemte rækker ikke læses.
- `ChangedAt` er UTC. Dto'en har den som `DateTimeOffset` med offset 0.
