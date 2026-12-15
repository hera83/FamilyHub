# LegacyImports (repository)

**Formål:** Kvitteringer for importen af de gamle data fra før `app.db` (`infrastructure/LegacyData/`). Én række pr. gammel fil eller mappe, som importen har taget sig af.
**Brug det når:** importen skal se, hvad der allerede er flyttet, eller skrive en kvittering.
**Brug det ikke til:** selve dataene. De skrives gennem områdets eget repository (eller, for nøglerne, gennem DataProtections eget `IXmlRepository`).
**Tabeller/filer:** `LegacyImports` i `app.db`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync()` | Alle kvitteringer, ældste først. |
| `CreateAsync(CreateLegacyImportDto dto)` | Skriver kvitteringen for én kilde og returnerer den. |

## Faldgruber
- `Source` er unik. En kilde med en kvittering bliver aldrig importeret igen, så skriv først kvitteringen, når dataene er gemt.
- `Summary` indeholder kun antal (fx "3 nøgler flyttet"), aldrig persondata eller secrets.
- `Outcome` er `Imported` (flyttet) eller `Skipped` (området havde allerede data, så intet blev overskrevet). Gemmes som tekst.
- Registreret som singleton (projektets afvigelse 4) og opretter en kortlivet `WebDbContext` pr. metode via `IDbContextFactory<WebDbContext>`.
