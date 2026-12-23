# GlucoseDevices (repository)

**Formål:** Hvilket udstyr hvert familiemedlem i blodsukker-API'et bruger (sensor og/eller indstik), hvor mange dage det holder, hvornår det sidst blev skiftet, og hvert skift med sensorens oplysninger fra æsken (REF, LOT, fremstillet og holdbarhed). Familiens egne data, delt af alle skærme.
**Brug det når:** blodsukker-menuen skal læse eller gemme sensor og indstik eller de sidst kendte oplysninger fra æsken.
**Brug det ikke til:** medlemmerne selv eller målingerne. De kommer fra servicen `Dexcom`.
**Tabeller/filer:** `GlucoseDevices` (unik på `MemberId` og `Kind`) og `GlucoseDeviceChanges` (én række pr. skift, index på `MemberId`, `Kind` og `ChangedAt`)

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync()` | Alle medlemmers udstyr, sorteret efter medlem og type. |
| `SaveAsync(GlucoseDeviceDto device)` | Gemmer udstyret med upsert på medlem og type (interval og skiftetidspunkt). Skriver ingen række i `GlucoseDeviceChanges`. |
| `RegisterChangeAsync(GlucoseDeviceDto device, DeviceProductDto? product, bool correctsLatest)` | Et skift: gemmer udstyret med upsert og en række i `GlucoseDeviceChanges` med tidspunktet og oplysningerne fra æsken i én gemning. `correctsLatest` retter medlemmets seneste skift af typen i stedet for at tilføje et (findes der intet, tilføjes et). `product` null eller tom gemmer et skift uden oplysninger. Kaster `ArgumentException`, når `device.ChangedAt` er null. |
| `GetLastProductAsync(Guid memberId, GlucoseDeviceKind kind)` | Oplysningerne fra det seneste skift af typen, der har mindst ét felt udfyldt, eller `null`. Skift uden oplysninger springes over. |
| `GetLatestChangeAsync(Guid memberId, GlucoseDeviceKind kind)` | Medlemmets seneste skift af typen (senest `ChangedAt`) med id, tidspunkt og oplysningerne fra æsken (tomme, når der ikke er nogen), eller `null`. Bruges af `GlucoseClaimManager` til en ny reklamation over sensoren i brug. |
| `DeleteAsync(Guid memberId, GlucoseDeviceKind kind)` | Medlemmet bruger ikke længere udstyret. Skiftene bliver liggende. `false`, hvis der ikke var nogen række. |
| `DeleteForMemberAsync(Guid memberId)` | Sletter alt medlemmets udstyr og alle dets skift (medlemmet er fjernet) og returnerer antallet af udstyr. |

## Faldgruber
- En række i `GlucoseDevices` betyder, at medlemmet bruger udstyret. Der er ingen kolonne for "bruges ikke".
- `MemberId` er medlemmets id i blodsukker-API'et og har ingen fremmednøgle. Et medlem, der fjernes og tilføjes igen, får et nyt id og starter forfra.
- Repositoriet tjekker ikke intervallet, skiftetidspunktet eller oplysningerne fra æsken. `GlucoseDeviceManager` holder intervallet inden for 1-30 dage, afviser et tidspunkt i fremtiden og renser og tjekker oplysningerne (`Rules/GlucoseDeviceProducts`), før det gemmes.
- `Kind` gemmes som tekst (`Sensor`, `InfusionSet`) i begge tabeller. Omdøb aldrig værdierne i `GlucoseDeviceKind`, ellers kan de gemte rækker ikke læses.
- `ChangedAt` er UTC. Dto'en har den som `DateTimeOffset` med offset 0.
- `GlucoseDeviceChanges` er historikken til reklamationerne (`GlucoseClaims.ChangeId` er skiftets id). Kun skift registreret fra step 71 har en række: et ældre `ChangedAt` i `GlucoseDevices` har ingen.
- `Lot` er et tal (`long`), så et nul foran forsvinder.
