# RecipeBookSnapshots (repository)

**Formål:** Den lokale kopi af familiens opskriftsbog: alle opskrifter med ingredienser og fremgangsmåde og opslagene (sværhedsgrader, kategorier, enheder og ingredienser), så madplanen viser opskrifterne med det samme, også efter en genstart uden internet.
**Brug det når:** opskrifterne skal læse eller gemme deres kopi.
**Brug det ikke til:** at hente fra eller skrive til opskriftsbogen (det er servicen `RecipeBook`) eller Mambeno (servicen `Mambeno`).
**Tabeller/filer:** `RecipeBookSnapshots` (én række)

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAsync()` | Kopien, eller `null`, hvis der ikke er gemt nogen. Kaster `JsonException`, hvis indholdet ikke kan læses. |
| `SaveAsync(RecipeBookSnapshotDto snapshot)` | Erstatter kopien. |
| `AnyAsync()` | Findes der en kopi? Bruges af importen af `madplan/opskrifter.json`. |

## Faldgruber
- Kopien gemmes som én JSON-værdi i kolonnen `Content`, fordi den altid læses og erstattes samlet. Formatet er det samme som i den gamle `madplan/opskrifter.json`, og sværhedsgraderne står som "Let", "Middel" og "Svær".
- `LastSuccess` gemmes i UTC. `RecipeManager` omregner den til husstandens tid, når kopien læses, og gemmer kun kopien, når hele bogen er hentet mindst én gang.
- Dto'erne er appens opskrifter, og skærmene bruger dem direkte. Reglerne for dem (fx `HasImage`, `IsHeading` og sværhedsgradens tekst) står i `managers/Recipes/Rules/RecipeRules`.
