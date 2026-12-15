# Households (repository)

**Formål:** Husstanden i appens egen database: navnet og familiemedlemmerne med farve og rækkefølge.
**Brug det når:** husstanden skal læses eller gemmes. Appen går gennem `IHouseholdManager`, som holder den delte tilstand for alle skærme.
**Brug det ikke til:** kalenderens eller skolens data, der peger på et medlem. De gemmer kun medlemmets id.
**Tabeller/filer:** `Households` (én række med navnet) og `FamilyMembers` (`Name`, `Color` som tekst, `Position`).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAsync()` | Husstanden med medlemmerne i rækkefølge (`Position`), eller `null`, hvis intet er gemt endnu. |
| `SaveAsync(HouseholdDto household)` | Gemmer hele husstanden i én `SaveChangesAsync`: navnet og medlemmerne i den givne rækkefølge. Medlemmer beholder deres id, nye tilføjes, og medlemmer, der ikke er med, slettes. Returnerer det gemte. |
| `AnyAsync()` | Er husstanden gemt (en række med navnet eller et medlem)? Bruges af importen af `household.json`. |

## Faldgruber
- `HouseholdDto` bruges både til læsning og til at gemme, fordi husstanden altid gemmes samlet. Rens den med `HouseholdRules.Normalize` (i `managers/Households/Rules/`), før den gemmes. Repositoriet tjekker ikke grænserne selv.
- Medlemmernes id'er bevares (også de gamle fra `household.json`), fordi kalenderen og skolen peger på dem. Der er ingen fremmednøgle: slettes et medlem, står kalendere og skemaer bare uden medlem.
- `Households` har højst én række. Den oprettes, første gang husstanden gemmes. Der er bevidst ingen seed, ellers ville importen tro, at der allerede var data.
- Registreret som singleton (projektets afvigelse 4) og opretter en kortlivet `WebDbContext` pr. metode via `IDbContextFactory<WebDbContext>`.
