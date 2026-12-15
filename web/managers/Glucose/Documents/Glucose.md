# Glucose (manager)

**Formål:** Blodsukker til alle skærme: ét familiemedlems målinger fra familiens API foran Dexcom (Dexcom v2: seneste måling, historik i op til 90 dage og tid i målområdet) og familiens indstillinger (målområde og grafens periode). Delt mellem alle skærme (singleton) med `event Action? Changed`, så ti åbne skærme stadig kun giver ét kald i minuttet.
**Brug det når:** opgaven skal vise eller bruge blodsukkermålinger eller ændre målområdet.
**Brug det ikke til:** at gemme målinger. Målingerne er helbredsdata og findes kun i hukommelsen. De gemmes og logges aldrig og hentes igen efter en genstart.
**Bruger:** `services/Dexcom/` og `repositories/GlucosePreferences/`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `LoadAsync()` | Læser indstillingerne fra `app.db` (eller standarden 3,9-10,0 mmol/L og 24 timer) og tjekker, om `Dexcom` er sat op. Kaldes én gang ved opstart. |
| `SaveSettingsAsync(GlucoseSettings settings)` | Holder indstillingerne inden for grænserne (`Normalized()`), viser dem straks på alle skærme og gemmer dem. En fejl ved gemningen når kalderen (en toast). |
| `RefreshAsync()` | Én runde (`GlucoseSyncWorker` hvert minut). Først vælges familiemedlemmet (se Medlemmet nedenfor). Første gang hentes det seneste døgn og derefter historikken 30 dage ad gangen tilbage til 90 dage. Bagefter de sidste 3 timer og hver halve time hele det seneste døgn, fordi Dexcom kan fylde huller på flere timer. Lykkes historikken ikke helt, prøves den igen ved næste runde. |
| `GetReadings(DateTimeOffset from, DateTimeOffset to)` | Målingerne i perioden, ældste først. |

`IsConfigured`, `MemberName` (medlemmet, hvis målinger vises), `Settings`, `Status` (seneste forsøg, seneste succes, problem og om historikken er hentet), `Latest` og `HasData` viser tilstanden lige nu.

## Medlemmet
API'et har en familie med et eller flere medlemmer, hvert med sit eget Dexcom-login. Manageren viser ét af dem:

- `Dexcom:MemberName` er sat: medlemmet med det navn (store og små bogstaver og mellemrum i enderne er ligegyldige).
- `Dexcom:MemberName` er tom: familiens eneste medlem.

Medlemmerne slås op (`GetAllFamilyAsync`) ved første runde, hver halve time (sammen med det seneste døgn), når `Dexcom:MemberName` ændres, når nøglen har været væk, og i hver runde, så længe intet medlem kan vælges. Svarer `GetValues` 404, fordi medlemmet er slettet eller oprettet igen med et nyt id, slås medlemmerne op igen i samme runde. Skifter medlemmet, smides de målinger, der er i hukommelsen, og historikken hentes forfra for det nye medlem. Reglen står i `Rules/DexcomMapping.ChooseMember`.

| Situation | `GlucoseProblem` | Målinger |
|---|---|---|
| Familien har ingen medlemmer | `NoMembers` | Ingen |
| Flere medlemmer og intet navn | `MemberNotChosen` | Ingen |
| Intet medlem har navnet | `MemberNotFound` | Ingen |
| Medlemmet er passivt (Dexcom afviser login) | `LoginRejected` | De gemte målinger vises, men der kommer ingen nye |

De tre første logges som advarsel én gang, når problemet opstår, med antallet af medlemmer og aldrig navne. Et passivt medlem logges én gang med API'ets `StatusReason`.

## Fejl
`RefreshAsync` kaster ikke. En `DexcomException` (se servicens `Documents/Dexcom.md`) bliver til `Status.Problem`, og målingerne, der allerede er hentet, bliver stående:

| `DexcomProblem` | `GlucoseProblem` | Log |
|---|---|---|
| `NotConfigured` (også når nøglen forsvinder undervejs) | `NotConfigured` | Ingen, og intet kald |
| `Offline` | `Offline` | Information |
| `Unauthorized` | `Unauthorized` | Advarsel |
| `NotFound` (efter et nyt opslag), `Invalid`, `Conflict`, `Failed` | `Failed` | Advarsel |

Hver mislykket runde logges én gang med problemet, API'ets statuskode og API'ets egen (engelske) tekst. Loggen indeholder aldrig en måling eller nøglen.

## Regler (`Rules/`)
- `DexcomMapping`: valget af medlem (`ChooseMember`, `IsPassive`) og oversættelsen fra servicens Dtos til appens målinger (`ToReadings`, `ToReading`, `ToTrend`). En måling uden tid eller værdi springes over.
- `GlucoseHistory`: sammenlægning af de hentede målinger med dem i hukommelsen og udsnit pr. periode.
- `GlucoseRules`: lav, i målområdet og høj, hvornår en måling er for gammel (8 minutter), danske tekster og indstillingernes grænser (`settings.Normalized()`, `settings.ToPreferenceDto()`, `preference.ToSettings()`, `level.Label()`).
- `GlucoseTrendRules`: retningens ord og pil (`trend.Label()`, `trend.Arrow()`).
- `TimeInRange`: tid under, i og over målområdet for en periode.

## Faldgruber
- `Changed` kan komme fra enhver tråd. Skærmene bruger `InvokeAsync(StateHasChanged)`.
- En ny nøgle i `Dexcom:ApiKey` og et nyt navn i `Dexcom:MemberName` virker uden genstart. `IsConfigured` og medlemmet opdateres ved næste runde.
- API'ets periode er fra og med `FromUtc` til, men ikke med, `ToUtc`. `GlucoseHistory.Merge` beholder målingerne på kanterne.
- Intervallet styres af `Dexcom:WorkerIntervalSeconds` (standard 60). Dexcom måler hvert 5. minut.
- Testene bruger en falsk API på `https://dexcom.test` og må aldrig kalde det rigtige.
