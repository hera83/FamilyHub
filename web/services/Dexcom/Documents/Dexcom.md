# Dexcom (service)

**Formål:** Familiens eget API foran Dexcom (Dexcom v2): familiens medlemmer og deres blodsukkermålinger, følgere på et medlems Dexcom-konto, API'ets status og administrationen af API'ets nøgler og log. Én metode pr. endpoint, alle 19.
**Brug det når:** opgaven skal hente blodsukkermålinger eller arbejde med medlemmer, følgere, nøgler eller loggen i blodsukker-API'et.
**Brug det ikke til:** familiens indstillinger for blodsukker (målområde og graf). De ligger i `app.db` (repositoriet `GlucosePreferences`), og `GlucoseManager` ejer dem.
**Eksternt system og konfiguration:** REST-API med JSON i camelCase, routes under `/api` og nøglen i headeren `x-api-key`. Spec: `swagger.json`. Sektion `Dexcom`:

| Nøgle | Betydning | Secret |
|---|---|---|
| `BaseUrl` | API'ets rod, fx `https://dexcom-v2.appcore.cc`. Må være tom, men appen starter ikke med en ugyldig adresse. | Nej |
| `ApiKey` | Familiens nøgle (en udstedt nøgle `ak_…`). Bruges til `Family` og `Follow`. Tom = blodsukker er ikke sat op. API'et afviser master-nøglen her. | Ja |
| `MasterKey` | API'ets master-nøgle. Bruges kun til `Keys` og `Logs`, som appen ikke bruger i dag. Tom = administrationen er slået fra. Sæt den kun, hvis den skal bruges. | Ja |
| `MemberName` | Det medlem, appen viser. Tom = familiens eneste medlem. Skal sættes, når familien har flere medlemmer. Store og små bogstaver er ligegyldige. | Nej |
| `RequestTimeoutSeconds` | Hvor længe et kald må tage (standard 15). | Nej |
| `WorkerIntervalSeconds` | Hvor tit `GlucoseSyncWorker` henter (standard 60). Læses af workeren, ikke af servicen. | Nej |

Mønster: full, med én partial-fil pr. gruppe (`DexcomService.Family.cs`, `.Follow.cs`, `.Health.cs`, `.Keys.cs`, `.Logs.cs`) og Dtos i `Dtos/<Gruppe>/`.

Servicen er tilstandsløs og logger ikke. `DexcomConfigurationProvider` læser sektionen ved hvert kald, så en ny nøgle virker uden genstart. `DexcomHttpClientFactory` sætter adresse, timeout og den nøgle, kaldet skal bruge (`DexcomKey`: `Family`, `Master` eller `None`), på HTTP-klienten `Dexcom`. Klienten følger aldrig en omdirigering, så en nøgle aldrig sendes videre til en anden adresse.

Målingerne er helbredsdata, og medlemmernes Dexcom-login er personoplysninger. Servicen gemmer dem ikke, og en exception indeholder aldrig en måling, en adgangskode eller en nøgle. Request-Dtos med en adgangskode og svar med en rå nøgle er klasser og ikke records, så `ToString()` aldrig skriver dem.

## Metoder

| Metode | Endpoint | Nøgle | Beskrivelse |
|---|---|---|---|
| `IsConfiguredAsync()` | – | – | Om `ApiKey` er sat, og `BaseUrl` er en http(s)-adresse. |
| `GetConfiguredMemberNameAsync()` | – | – | `MemberName`, eller `null`, når den er tom. |
| `GetAllFamilyAsync()` | `GET api/Family/GetAll` | Familiens | Alle medlemmer med status (`Active`/`Passive`) og tidspunkt for seneste måling. |
| `GetByIdFamilyAsync(Guid id)` | `GET api/Family/GetById/{id}` | Familiens | Ét medlem. |
| `CreateFamilyAsync(CreateFamilyRequestDto request)` | `POST api/Family/Create` | Familiens | Nyt medlem med Dexcom-login, som API'et tjekker hos Dexcom og henter de seneste døgns målinger for. 409, hvis navnet findes. |
| `UpdateFamilyAsync(Guid id, UpdateFamilyRequestDto request)` | `PUT api/Family/Update/{id}` | Familiens | Nyt navn. |
| `UpdateLoginFamilyAsync(Guid id, UpdateLoginFamilyRequestDto request)` | `PUT api/Family/UpdateLogin/{id}` | Familiens | Nyt Dexcom-login. Et passivt medlem bliver aktivt igen. `AccountName = null` beholder brugernavnet. |
| `DeleteFamilyAsync(Guid id)` | `DELETE api/Family/Delete/{id}` | Familiens | Sletter medlemmet og dets gemte målinger. Kan ikke fortrydes. |
| `GetValuesFamilyAsync(Guid id, GetValuesFamilyRequestDto request)` | `GET api/Family/GetValues/{id}?FromUtc=…&ToUtc=…` | Familiens | Målingerne i perioden, ældste først. `FromUtc` er med, `ToUtc` er ikke. Uden periode: det seneste døgn. Tiderne sendes i UTC med `Z`. |
| `GetStatisticsFamilyAsync(Guid id, GetStatisticsFamilyRequestDto request)` | `GET api/Family/GetStatistics/{id}?…` | Familiens | Tid i målområdet, gennemsnit, GMI m.m. for perioden. Appen regner selv tid i målområdet ud fra målingerne i hukommelsen. |
| `GetFollowersFollowAsync(Guid familyMemberId)` | `GET api/Follow/GetFollowers/{familyMemberId}` | Familiens | Følgere og invitationer på medlemmets Dexcom-konto. |
| `InviteFollowAsync(Guid familyMemberId, InviteFollowRequestDto request)` | `POST api/Follow/Invite/{familyMemberId}` | Familiens | Dexcom sender straks en invitation på mail. Gentages aldrig automatisk. |
| `DeleteFollowAsync(Guid familyMemberId, Guid contactId)` | `DELETE api/Follow/Delete/{familyMemberId}/{contactId}` | Familiens | Fjerner en følger eller en invitation. |
| `GetHealthAsync()` | `GET api/Health/Get` | Ingen | Om API'et kører. Kræver kun `BaseUrl`. |
| `GetAllKeysAsync()` | `GET api/Keys/GetAll` | Master | Alle nøgler. |
| `GetByIdKeysAsync(Guid id)` | `GET api/Keys/GetById/{id}` | Master | Én nøgle. |
| `CreateKeysAsync(CreateKeysRequestDto request)` | `POST api/Keys/Create` | Master | Ny udstedt nøgle (en ny familie). Den rå nøgle står kun i dette svar. |
| `UpdateKeysAsync(Guid id, UpdateKeysRequestDto request)` | `PUT api/Keys/Update/{id}` | Master | Overskriver alle felter. `IsActive = false` slår nøglen fra med det samme. |
| `DeleteKeysAsync(Guid id)` | `DELETE api/Keys/Delete/{id}` | Master | Nøglen holder op med at virke med det samme. |
| `RolloverKeysAsync(Guid id)` | `POST api/Keys/Rollover/{id}` | Master | Ny rå værdi, kun i dette svar. Den gamle holder op med at virke med det samme. |
| `SearchLogsAsync(SearchLogsRequestDto request)` | `GET api/Logs/Search?…` | Master | Én side af API'ets log, nyeste først. |

Appen bruger i dag kun `IsConfiguredAsync`, `GetConfiguredMemberNameAsync`, `GetAllFamilyAsync` og `GetValuesFamilyAsync` (fra `GlucoseManager`). De andre er klar til brug.

## Fejl

Alle fejl kastes som `DexcomException` med `StatusCode`, `Problem` (`DexcomProblem`), `UpstreamStatusCode` og `UpstreamDetail` (API'ets egen tekst fra ProblemDetails, kun til loggen). Beskeden er en kort dansk tekst. Konfigurationsnøglerne står her og ikke i beskeden (projektets afvigelse 6). Beskeder indeholder aldrig en nøgle, en adgangskode eller en måling.

| Situation | `Problem` | `StatusCode` | Besked |
|---|---|---|---|
| `ApiKey` er tom, eller `BaseUrl` er ikke en http(s)-adresse (intet kald) | `NotConfigured` | 500 | "Blodsukker er ikke sat op endnu." |
| `MasterKey` er tom ved et kald til `Keys` eller `Logs` (intet kald) | `NotConfigured` | 500 | "Administrationen af blodsukker-API'et er ikke sat op." |
| Perioden slutter, før den begynder (intet kald) | `Invalid` | 400 | "Perioden slutter, før den begynder." |
| API'et kan ikke nås | `Offline` | 502 | "Blodsukkermåleren kan ikke nås lige nu." |
| Intet svar inden `RequestTimeoutSeconds` | `Offline` | 504 | "Blodsukkermåleren kan ikke nås lige nu." |
| 401: nøglen er forkert, mangler eller er slået fra | `Unauthorized` | 502 | "Blodsukkermåleren afviste nøglen." |
| 403: nøglen har ikke adgang (fx master-nøglen på `Family`) | `Unauthorized` | 403 | "Blodsukkermåleren afviste nøglen." |
| 404: medlemmet, følgeren eller nøglen findes ikke | `NotFound` | 404 | "Blodsukkermåleren kender ikke det, der blev spurgt efter." |
| 400: ugyldigt input (fx et Dexcom-login, Dexcom afviser) | `Invalid` | 400 | "Blodsukkermåleren kunne ikke bruge oplysningerne." |
| 409: navnet er i brug | `Conflict` | 409 | "Navnet er allerede i brug hos blodsukkermåleren." |
| Andre fejlsvar (også 5xx og en omdirigering) | `Failed` | API'ets statuskode | "Blodsukkermåleren svarede med en fejl." |
| Svaret er tomt eller kan ikke læses | `Failed` | 502 | "Blodsukkermåleren svarede med noget uventet." Endpoint og type står i den indre exception. |

## Faldgruber
- `BaseUrl` er API'ets rod, fx `https://dexcom-v2.appcore.cc`. Stierne er relative (`api/Family/GetAll`), så en adresse med en sti (`https://…/glucose`) bevarer stien.
- `ApiKey` skal være familiens udstedte nøgle. Master-nøglen afvises på `Family` og `Follow` (403), og en udstedt nøgle afvises på `Keys` og `Logs`.
- Et medlem med status `Passive` får ingen nye målinger, fordi Dexcom afviser dets login (`StatusReason`: `InvalidCredentials`, `AccountLocked` eller `CredentialsUnreadable`). De gemte målinger kan stadig hentes. Det rettes med `UpdateLoginFamilyAsync`.
- Tal kan komme som tekst i JSON. `JsonSerializerDefaults.Web` læser begge dele.
- Den gamle API (`https://dexcom.appcore.cc`, `Dexcom/Readings`) bruges ikke mere, og dens nøgler virker ikke i v2.
