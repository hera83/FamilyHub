# GlucoseClaimProfiles (repository)

**Formål:** Oplysningerne til reklamation for hvert familiemedlem i blodsukker-API'et, som reklamationsblanketten spørger om: pumpebrugerens navn, eventuelt værge, e-mail, telefon, adresse, postnummer, by, serienummeret på Tandem-insulinpumpen og klinikken. Familiens egne data og persondata, delt af alle skærme.
**Brug det når:** blodsukker-menuen skal læse eller gemme et medlems oplysninger til reklamation.
**Brug det ikke til:** sensorens oplysninger fra æsken (det er repositoriet `GlucoseDevices`) eller medlemmerne selv (servicen `Dexcom`).
**Tabeller/filer:** `GlucoseClaimProfiles` (én række pr. medlem, unik på `MemberId`)

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync()` | Alle medlemmers oplysninger, sorteret efter medlem. |
| `SaveAsync(GlucoseClaimProfileDto profile)` | Gemmer medlemmets oplysninger med upsert på medlemmet, præcis som de er givet (også tomme felter). |
| `DeleteAsync(Guid memberId)` | Sletter medlemmets oplysninger. `false`, hvis der ikke var nogen række. |

## Faldgruber
- Alle felter er valgfri (`null` = ikke udfyldt). Hvad en reklamation mangler, er en regel i `GlucoseClaimManager` (`Rules/ClaimProfileRules`), ikke i tabellen.
- Repositoriet renser og tjekker intet. `GlucoseClaimManager` renser telefonnummeret (`0045XXXXXXXX`), postnummeret (4 cifre) og resten og afviser ugyldige oplysninger, før det gemmes, og sletter rækken i stedet for at gemme en tom.
- `MemberId` er medlemmets id i blodsukker-API'et og har ingen fremmednøgle. Et medlem, der fjernes og tilføjes igen, får et nyt id og starter forfra.
- Persondata: logges aldrig og slettes, når medlemmet fjernes.
