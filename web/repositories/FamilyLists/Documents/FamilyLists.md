# FamilyLists (repository)

**Formål:** Familiens lister (menuen **Lister**): en liste med afsnit og punkter, læst og gemt som én helhed, og listens pinkode som hash.
**Brug det når:** manageren `FamilyLists` skal læse eller gemme en liste.
**Brug det ikke til:** adgang og pinkode-tjek (det gør manageren) eller indkøbslisten (repositorierne `FixedItems`, `ShoppingMarks`).
**Tabeller/filer:** `FamilyLists` (navn, dato, `PinHash`, `ArchivedAt`), `ListSections` (`ListId`, navn, `Kind`, `Position`) og `ListItems` (`SectionId`, tekst, note, person, `MemberId`, `Amount`, `Count`, `Status`, `Position`). Fremmednøgler med kaskadesletning: slettes en liste, forsvinder dens afsnit og punkter.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync()` | Alle lister (også arkiverede) med afsnit og punkter i rækkefølge, ældste først. |
| `GetAsync(Guid id)` | Én liste med afsnit og punkter i rækkefølge, eller `null`. |
| `GetLockAsync(Guid id)` | Listens pinkode-hash (`null` i `PinHash` = ingen kode), eller `null`, hvis listen ikke findes. Kun manageren bruger den. |
| `CreateAsync(FamilyListDto list, string? pinHash)` | Opretter listen med afsnit, punkter og pinkode i én gemning. Id'erne bevares, så **Fortryd** kan lægge en slettet liste tilbage, som den var. |
| `SaveAsync(FamilyListDto list)` | Gemmer hele listen i én gemning: navn, dato, arkiv og afsnit og punkter i den givne rækkefølge. Eksisterende afsnit og punkter beholder deres id (et punkt må flytte til et andet afsnit), nye tilføjes, og dem, der ikke er med, slettes. Rører ikke pinkoden. `null`, hvis listen ikke findes. |
| `SetPinHashAsync(Guid id, string? pinHash)` | Sætter eller fjerner (`null`) pinkoden. `false`, hvis listen ikke findes. |
| `DeleteAsync(Guid id)` | Sletter listen med afsnit og punkter. `false`, hvis den ikke fandtes. |

## Faldgruber
- `FamilyListDto` har aldrig pinkodens hash, kun `IsLocked`. Hashet læses kun med `GetLockAsync`, så det ikke kan ende på en skærm.
- `Kind` og `Status` gemmes som tekst (`Checklist`, `Gifts`, `Wrapped` …). `Position` er rækkefølgen og sættes af `SaveAsync` ud fra listens rækkefølge.
- `SaveAsync` lader EF se et flyttet punkts nye afsnit, før afsnit slettes, så kaskaden aldrig tager et punkt med, der lige er flyttet ud af et slettet afsnit.
- Samme id to gange i en liste giver `ArgumentException`.
- `MemberId` er et familiemedlems id uden fremmednøgle (som i resten af appen). Slettes medlemmet, står punktet uden person.
