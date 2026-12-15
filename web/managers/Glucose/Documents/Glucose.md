# Glucose (manager)

**Formål:** Blodsukker til alle skærme: målingerne fra familiens API foran Dexcom (seneste måling, historik i op til 90 dage og tid i målområdet) og familiens indstillinger (målområde og grafens periode). Delt mellem alle skærme (singleton) med `event Action? Changed`, så ti åbne skærme stadig kun giver ét kald i minuttet.
**Brug det når:** opgaven skal vise eller bruge blodsukkermålinger eller ændre målområdet.
**Brug det ikke til:** at gemme målinger. Målingerne er helbredsdata og findes kun i hukommelsen. De gemmes og logges aldrig og hentes igen efter en genstart.
**Bruger:** `services/Dexcom/` og `repositories/GlucosePreferences/`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `LoadAsync()` | Læser indstillingerne fra `app.db` (eller standarden 3,9-10,0 mmol/L og 24 timer) og tjekker, om `Dexcom` er sat op. Kaldes én gang ved opstart. |
| `SaveSettingsAsync(GlucoseSettings settings)` | Holder indstillingerne inden for grænserne (`Normalized()`), viser dem straks på alle skærme og gemmer dem. En fejl ved gemningen når kalderen (en toast). |
| `RefreshAsync()` | Én runde (`GlucoseSyncWorker` hvert minut). Første gang hentes det seneste døgn og derefter historikken 30 dage ad gangen tilbage til 90 dage. Bagefter de sidste 3 timer og hver halve time hele det seneste døgn, fordi Dexcom kan fylde huller på flere timer. Lykkes historikken ikke helt, prøves den igen ved næste runde. |
| `GetReadings(DateTimeOffset from, DateTimeOffset to)` | Målingerne i perioden, ældste først. |

`IsConfigured`, `Settings`, `Status` (seneste forsøg, seneste succes, problem og om historikken er hentet), `Latest` og `HasData` viser tilstanden lige nu.

## Fejl
`RefreshAsync` kaster ikke. En `DexcomException` (se servicens `Documents/Dexcom.md`) bliver til `Status.Problem`, og målingerne, der allerede er hentet, bliver stående:

| `DexcomProblem` | `GlucoseProblem` | Log |
|---|---|---|
| `NotConfigured` (også når nøglen forsvinder undervejs) | `NotConfigured` | Ingen, og intet kald |
| `Offline` | `Offline` | Information |
| `Unauthorized` | `Unauthorized` | Advarsel |
| `NoData`, `Invalid`, `Failed` | `Failed` | Advarsel |

Hver mislykket runde logges én gang med problemet, API'ets statuskode og API'ets egen (engelske) tekst. Loggen indeholder aldrig en måling eller nøglen.

## Regler (`Rules/`)
- `DexcomMapping`: oversættelsen fra servicens Dtos til appens målinger (`ToReadings`, `ToReading`, `ToTrend`). En måling uden tid eller værdi springes over.
- `GlucoseHistory`: sammenlægning af de hentede målinger med dem i hukommelsen og udsnit pr. periode.
- `GlucoseRules`: lav, i målområdet og høj, hvornår en måling er for gammel (8 minutter), danske tekster og indstillingernes grænser (`settings.Normalized()`, `settings.ToPreferenceDto()`, `preference.ToSettings()`, `level.Label()`).
- `GlucoseTrendRules`: retningens ord og pil (`trend.Label()`, `trend.Arrow()`).
- `TimeInRange`: tid under, i og over målområdet for en periode.

## Faldgruber
- `Changed` kan komme fra enhver tråd. Skærmene bruger `InvokeAsync(StateHasChanged)`.
- En ny nøgle i `Dexcom:ApiKey` virker uden genstart. `IsConfigured` opdateres ved næste runde.
- Intervallet styres af `Dexcom:WorkerIntervalSeconds` (standard 60). Dexcom måler hvert 5. minut.
- Testene bruger en falsk API på `https://dexcom.test` og må aldrig kalde det rigtige.
