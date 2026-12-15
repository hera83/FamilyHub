# GlucosePreferences (repository)

**Formål:** Familiens indstillinger for blodsukker: målområdet (nedre og øvre grænse), hvor mange timer grafen viser, når siden åbnes, og hvilke af blodsukker-API'ets familiemedlemmer der vises. Delt af alle skærme.
**Brug det når:** blodsukker-menuen skal læse eller gemme sine indstillinger.
**Brug det ikke til:** målingerne. De hentes fra servicen `Dexcom` og gemmes aldrig (helbredsdata).
**Tabeller/filer:** `GlucosePreferences` (én række)

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAsync()` | Indstillingerne, eller `null`, hvis der ikke er gemt nogen (så bruger `GlucoseManager` standarden 3,9–10,0 mmol/L og 24 timer). |
| `SaveAsync(GlucosePreferenceDto preference)` | Erstatter indstillingerne. Rækken oprettes første gang. |
| `AnyAsync()` | Findes der indstillinger? Bruges af importen af `dexcom/indstillinger.json`. |

## Faldgruber
- Repositoriet tjekker ikke grænserne. `GlucoseManager` (og importen) holder dem inden for `GlucoseSettings.MinLow`–`MaxHigh` og en kendt graf-periode, før de gemmes, og retter dem igen, når de læses.
- Grænserne er `decimal` med én decimal. SQLite gemmer dem som tekst, så 3,9 forbliver præcis 3,9.
- De viste medlemmer er blodsukker-API'ets id'er i én tekstkolonne (`id;id`), så rækken mappes i hukommelsen og ikke i SQL. `null` betyder, at familien ikke har valgt endnu (alle vises), og en tom liste, at ingen vises. Kun id'er, aldrig navne eller målinger.
