# Glucose (manager)

**Formål:** Blodsukker til alle skærme: familiens medlemmer i familiens API foran Dexcom (Dexcom v2), målingerne for hvert medlem, der vises (seneste måling, historik i op til 90 dage og tid i målområdet), hvem der følger hvert vist medlem på Dexcom, og familiens indstillinger (målområde, grafens periode og hvilke medlemmer der vises). Delt mellem alle skærme (singleton) med `event Action? Changed`, så ti åbne skærme stadig kun giver én runde i minuttet.
**Brug det når:** opgaven skal vise eller bruge blodsukkermålinger, ændre målområdet, vælge, hvem der vises, eller tilføje eller fjerne et familiemedlem i API'et.
**Brug det ikke til:** at gemme målinger eller følgere. Målingerne er helbredsdata og følgernes navne personoplysninger: de findes kun i hukommelsen, gemmes og logges aldrig og hentes igen efter en genstart. Invitér og fjern følgere er ikke med (servicen kan, men appen viser kun følgerne).
**Bruger:** `services/Dexcom/` og `repositories/GlucosePreferences/`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `LoadAsync()` | Læser indstillingerne fra `app.db` (eller standarden 3,9-10,0 mmol/L, 24 timer og alle medlemmer) og tjekker, om `Dexcom` er sat op. Kaldes én gang ved opstart. |
| `SaveSettingsAsync(GlucoseSettings settings)` | Holder indstillingerne inden for grænserne (`Normalized()`), viser dem straks på alle skærme og gemmer dem. Ændres de viste medlemmer, beder den om en runde med det samme. En fejl ved gemningen når kalderen (en toast). |
| `SetShownAsync(Guid memberId, bool shown)` | Slår ét medlem til eller fra og gemmer som `SaveSettingsAsync`. Det første valg gør "alle" til en liste, og medlemmer, som ikke længere findes i API'et, glemmes. |
| `AddMemberAsync(GlucoseMemberDraft draft)` | Opretter et familiemedlem i API'et med navn, Dexcom-brugernavn og adgangskode (`CreateFamilyAsync`). Navn og brugernavn trimmes, adgangskoden sendes, som den er skrevet. Returnerer `AddedGlucoseMember` med udfaldet (`AddGlucoseMemberResult`): `Added` (med medlemmet og antallet af målinger, API'et hentede for det seneste døgn), `Invalid` (et tomt eller for langt felt, intet kald), `NameTaken` (navnet findes allerede her eller i API'et, 409) eller `LoginRejected` (Dexcom afviste login, 400). Det nye medlem vises med det samme, også når familien har valgt, hvem der vises, og der bedes om en runde, så målingerne hentes. `Offline`, `Unauthorized` og andre fejl kastes (en `DexcomException`), så knappen kan sige det. |
| `RemoveMemberAsync(Guid memberId)` | Sletter medlemmet og alle dets gemte målinger i API'et (`DeleteFamilyAsync`). Kan ikke fortrydes: tilføjes det igen, kan API'et kun hente det seneste døgn. Medlemmet forsvinder fra `Members`, dets målinger fra hukommelsen og dets id fra de viste medlemmer i `app.db`. Et medlem, API'et ikke kender (404), regnes som fjernet. Andre fejl kastes, og medlemmet bliver stående. |
| `RefreshAsync()` | Én runde (`GlucoseSyncWorker`). Først slås medlemmerne op, hvis det er tid (se Medlemmerne nedenfor). Derefter hentes hvert vist medlem: første gang det seneste døgn og så historikken 30 dage ad gangen tilbage til 90 dage, bagefter de sidste 3 timer og hver halve time hele det seneste døgn, fordi Dexcom kan fylde huller på flere timer. Lykkes historikken ikke helt, prøves den igen ved næste runde. |
| `GetFollowers(Guid memberId)` | Følgere og invitationer på medlemmets Dexcom-konto, sorteret efter navn (`GlucoseFollower`: navn og `GlucoseFollowerState`), eller `null`, før de er hentet, og for et medlem, der ikke vises. Se Følgerne nedenfor. |
| `RequestFollowers()` | Dexcom-siden kalder den, når den åbnes: er et vist medlems liste mindst 5 minutter gammel, vækkes `GlucoseSyncWorker`, og runden henter følgerne igen. Ellers sker der intet, så siden kan åbnes igen og igen uden nye kald til Dexcom. |
| `RequestRefresh(bool lookUpMembers = false)` | Vækker `GlucoseSyncWorker`, så runden kommer nu og ikke først efter intervallet. Med `lookUpMembers` slås medlemmerne også op. **Dexcom-indstillinger** beder om det, når siden åbnes. |
| `WaitForRefreshRequestAsync()` | Bruges af `GlucoseSyncWorker` mellem runderne, sammen med intervallet. |
| `GetStatus(Guid memberId)`, `GetLatest(Guid memberId)`, `GetReadings(Guid memberId, DateTimeOffset from, DateTimeOffset to)` | Ét medlems status (seneste forsøg, seneste succes, problem og om historikken er hentet), seneste måling og målinger i perioden, ældste først. Tomt for et medlem, der ikke vises. |

`IsConfigured`, `Settings`, `Status` (forbindelsen som helhed), `Members` og `ShownMembers` viser tilstanden lige nu.

## Medlemmerne
API'et har en familie med et eller flere medlemmer, hvert med sit eget Dexcom-login. `Members` er dem alle, sorteret efter navn. `ShownMembers` er dem, familien har slået til under **Dexcom-indstillinger** (`Settings.ShownMemberIds`, blodsukker-API'ets id'er i `app.db`). Har familien ikke valgt endnu (`null`), vises alle. Når der er valgt, vises et nyt medlem først, når det slås til. Et medlem, der oprettes igen i API'et, får et nyt id og er derfor et nyt medlem.

Medlemmerne slås op (`GetAllFamilyAsync`) ved første runde, hver halve time (sammen med det seneste døgn), når nøglen har været væk, når nogen beder om det (`RequestRefresh(lookUpMembers: true)`), og i samme runde, når `GetValues` svarer 404 for et medlem. Kun viste medlemmer hentes. Slås et medlem fra, eller forsvinder det fra API'et, smides dets målinger fra hukommelsen ved næste runde.

| Situation | Hvor | Målinger |
|---|---|---|
| Familien har ingen medlemmer | `Status.Problem` = `NoMembers` | Ingen |
| Familien har slået alle fra | `ShownMembers` er tom | Ingen |
| Et medlem er passivt (Dexcom afviser login) | `GlucoseMember.LoginRejected`, og medlemmets status har `LoginRejected` | De gemte målinger vises, men der kommer ingen nye |

`NoMembers` logges som advarsel én gang, når det opstår. Nye passive medlemmer logges én gang med antallet. Et tilføjet medlem logges med antallet af hentede målinger, et fjernet uden andet, og et afvist login med API'ets statuskode og tekst. Navne, brugernavne og adgangskoder logges aldrig.

## Følgerne
Sidst i hver runde hentes følgerne (`GetFollowersFollowAsync`) for de viste medlemmer, hvis målinger blev hentet i runden, når det er tid: første gang, hver halve time (`FollowersInterval`), når Dexcom-siden beder om det (`RequestFollowers`, højst hvert 5. minut) og 5 minutter efter en fejl (`FollowersRetryInterval`). Et passivt medlem (Dexcom afviser login) og et medlem, hvis målinger fejlede i runden, spørges ikke. Listen ligger sammen med medlemmets målinger, så den forsvinder med medlemmet, når det slås fra eller fjernes. `Changed` kommer kun, når listen ændrer sig.

| `GlucoseFollowerState` | Fra API'et | Tælles |
|---|---|---|
| `Following` | `IsEnabled` (Dexcom sender data til følgeren) | Ja |
| `Invited` | Ikke `IsEnabled`, `State` 2 (invitationen er ikke accepteret) | Nej |
| `InviteExpired` | Som `Invited`, men `InviteExpiresAtUtc` er passeret, da listen blev hentet | Nej |
| `Off` | Alt andet, fx `State` 7 (slået fra i Dexcom-appen) | Nej |

Navnet er det, følgeren hedder i medlemmets Dexcom-app (`ContactName`), ellers følgerens eget (`DisplayName`) og ellers "Uden navn". E-mailadresser hentes ikke. En fejl stopper aldrig målingerne: den seneste liste bliver stående, og runden logger højst én linje med antallet af medlemmer, problemet og API'ets statuskode og tekst (Information ved `Offline`, ellers advarsel), aldrig et navn.

## Fejl
`RefreshAsync` kaster ikke. En `DexcomException` (se servicens `Documents/Dexcom.md`) bliver til et problem, og målingerne, der allerede er hentet, bliver stående:

| `DexcomProblem` | `GlucoseProblem` | Rammer | Log |
|---|---|---|---|
| `NotConfigured` (også når nøglen forsvinder undervejs) | `NotConfigured` | Alle (`Status` og hvert medlem) | Ingen, og intet kald |
| `Offline` | `Offline` | Alle | Information |
| `Unauthorized` | `Unauthorized` | Alle | Advarsel |
| `NotFound`, `Invalid`, `Conflict`, `Failed` ved et medlems målinger | `Failed` | Kun det medlem. De andre hentes. Svigter alle, får `Status` også `Failed` | Advarsel |
| `NotFound`, `Invalid`, `Conflict`, `Failed` ved opslaget af medlemmerne | `Failed` | Alle | Advarsel |

Hver runde logger højst én linje: problemet, antallet af medlemmer, det ramte, API'ets statuskode og API'ets egen (engelske) tekst. Loggen indeholder aldrig en måling, et navn eller nøglen.

## Regler (`Rules/`)
- `GlucoseMemberRules`: felterne, når et medlem tilføjes (`CleanName`, `CleanAccountName`, `IsValidPassword`, `Cleaned`, højst 200 tegn som i API'et), og om et navn er i brug (`IsNameTaken`, uden forskel på store og små bogstaver).
- `DexcomMapping`: oversættelsen fra servicens Dtos til appens medlemmer (`ToMembers`, `ToMember`, `WithMember`, `IsPassive`), målinger (`ToReadings`, `ToReading`, `ToTrend`) og følgere (`ToFollowers`, `ToFollower`). En måling uden tid eller værdi springes over.
- `GlucoseFollowerRules`: hvem der tælles (`FollowingCount`), de danske tekster ("Følges af Mor, Far og Mormor", "Ingen følger Emma på Dexcom", invitationer og følgere, der er slået fra) og det, en skærmlæser hører ved antallet (`CountLabel`).
- `GlucoseHistory`: sammenlægning af de hentede målinger med dem i hukommelsen og udsnit pr. periode.
- `GlucoseRules`: lav, i målområdet og høj, hvornår en måling er for gammel (8 minutter), danske tekster og indstillingernes grænser og medlemmer (`settings.Normalized()`, `settings.ShownOf(members)`, `settings.ToPreferenceDto()`, `preference.ToSettings()`, `level.Label()`).
- `GlucoseTrendRules`: retningens ord og pil (`trend.Label()`, `trend.Arrow()`).
- `TimeInRange`: tid under, i og over målområdet for en periode.

## Faldgruber
- `Changed` kan komme fra enhver tråd. Skærmene bruger `InvokeAsync(StateHasChanged)`.
- En ny nøgle i `Dexcom:ApiKey` virker uden genstart. `IsConfigured` og medlemmerne opdateres ved næste runde.
- Målområde og graf er fælles for alle medlemmer.
- API'ets periode er fra og med `FromUtc` til, men ikke med, `ToUtc`. `GlucoseHistory.Merge` beholder målingerne på kanterne.
- Intervallet styres af `Dexcom:WorkerIntervalSeconds` (standard 60) og regnes fra slutningen af en runde. Dexcom måler hvert 5. minut. Første runde for et nyt medlem henter 90 dage og tager lidt længere.
- Testene bruger en falsk API på `https://dexcom.test` og må aldrig kalde det rigtige.
- `GlucoseMemberDraft` er en klasse, ikke en record, så adgangskoden aldrig skrives ud. Den gemmes ikke og logges ikke.
- Oprettelsen tjekker login hos Dexcom og henter det seneste døgn, så den må tage tre gange `Dexcom:RequestTimeoutSeconds` (se servicen).
