# Family Hub

Family Hub er en køkkenskærm til familien. Den samler dagens aftaler, børnenes skoleskemaer, ugens aftensmad med
indkøbsliste og blodsukkeret på én touchskærm, og alle skærme i huset ser de samme data med det samme.

Appen er skrevet i C# med .NET 10 og Blazor Server. Den kører i Docker på en server i hjemmet, og en Raspberry Pi
med touchskærm viser den i Chromium i fuld skærm. Brugerfladen er på dansk.

## Det kan den

- **Forside:** ur, dato med ugenummer, en hilsen og kort med det vigtigste lige nu (dagens aftaler, skole i dag eller
  i morgen, aftenens ret og blodsukkeret).
- **Kalender:** familiens Google-kalendere som dag, uge og måned i hvert familiemedlems farve. Aftaler kan
  tilføjes, rettes og slettes fra skærmen.
- **Skole:** skoleskemaer for folkeskole, gymnasium og universitet. Et skema kan følge skolens kalender-link (iCal,
  fx Moodle) og viser så ugens ændringer. Timer kan skjules eller få en note for en bestemt dag.
- **Madplan:** aftensmad pr. dag (forret, hovedret og dessert) fra familiens opskriftsbog, egne retter,
  inspiration fra Mambeno, træk og slip mellem dagene og en indkøbsliste, der regner mængder og pakker ud.
  Opskrifter og indkøbslisten kan printes.
- **Dexcom:** blodsukkeret lige nu, en graf for op til 24 timer og tid i målområdet. Ingen alarmer.
- **Indstillinger:** hver skærm har sit eget skærmtastatur (dansk, kun på touch), tema med automatisk nattilstand,
  visningsstørrelse og pauseskærm. Familiens navn og medlemmer deles af alle skærme.

## Sådan hænger det sammen

```
Server i hjemmet (Docker)                         Raspberry Pi 5 + touchskærm
┌──────────────────────────────┐                  ┌──────────────────────────────┐
│ service "web"                │   http :8080     │ Chromium i kiosktilstand     │
│  Blazor Server (.NET 10)     │ ◄─────────────── │  (kun visning og touch)      │
│  volumes: app_dbs, app_files │   hjemmenettet   │                              │
└──────────────┬───────────────┘                  └──────────────────────────────┘
               │ .env: nøgler (fx Google__ClientId, Dexcom__ApiKey)
               ▼
  Google Calendar · skolernes kalender-links · opskriftsbog · printserver · Dexcom-API · Mambeno-API
```

Al data ligger i en SQLite-database (`app.db`) i en Docker-volume. Kalenderen og opskriftsbogen gemmes som en lokal
kopi, så skærmen også virker, når internettet er nede.

**Eksterne systemer.** Kalenderen bruger Googles Calendar API med din egen OAuth-klient. Opskriftsbogen,
printserveren, blodsukkeret og Mambeno er familiens egne små API'er med en nøgle i headeren. De er ikke en del af
dette repository, og adresserne i `web/appsettings.json` peger på familiens egne. Vil du bruge funktionerne, skal du
have et API, der svarer på samme måde. Hvert system er valgfrit: mangler dets nøgle, viser menuen en boks om det, og
resten af Family Hub virker.

## Kør den lokalt

Kræver [.NET 10 SDK](https://dotnet.microsoft.com/download).

```powershell
git clone <repo> familyhub
cd familyhub
dotnet run --project web          # åbn http://localhost:5080
```

Første start opretter `web/app_dbs/app.db`. Gå til **Indstillinger → Familien**, skriv husstandens navn, og tilføj
familiemedlemmerne. **Indstillinger → Komponentoversigt** viser alle byggeklodserne i brugerfladen og kan bruges til
at afprøve skærmtastaturet.

Nøglerne sættes med `dotnet user-secrets` under udvikling, så de aldrig kommer i git:

```powershell
dotnet user-secrets set Google:ClientId <client-id> --project web
dotnet user-secrets set Google:ClientSecret <client-secret> --project web
dotnet user-secrets set RecipeBook:ApiKey <nøgle> --project web
```

Alle indstillinger og deres standardværdier står med forklaring i [web/appsettings.json](web/appsettings.json).

## Installation på en server

Det skal du bruge:

- **En server** med Docker og compose-plugin (`docker compose version`) og SSH-adgang. x64 eller arm64.
- **En Raspberry Pi** med Raspberry Pi OS (64-bit, med skrivebord), touchskærm og SSH slået til. Valgfri: Family Hub
  kan også bruges fra en almindelig browser.
- **Din computer** med .NET 10 SDK, PowerShell og OpenSSH (følger med Windows). Herfra sendes og opdateres alt.

Eksemplerne bruger `homelab.local` som serveren og `familyhub.local` som Pi'en. Ret dem til dine egne navne.

### 1. Start serveren

Fra projektmappen:

```powershell
.\deploy\publish-server.ps1 -Server homelab.local -User <bruger>
```

Scriptet bygger løsningen, pakker kildekoden (aldrig `.env`, nøgler, data eller `bin/obj`), sender den til
`~/familyhub` på serveren og kører [deploy/server/update.sh](deploy/server/update.sh). Det bygger imaget på serveren,
starter Family Hub og venter, til `/health` svarer. Første gang opretter det `~/familyhub/.env` ud fra
[.env.example](.env.example).

Tjek, at den kører: åbn <http://homelab.local:8080> i browseren.

<details>
<summary>Uden scriptet (fx med git på serveren)</summary>

```bash
git clone <repo> ~/familyhub && cd ~/familyhub
cp .env.example .env && nano .env
bash deploy/server/update.sh        # eller: docker compose up -d --build
```

</details>

### 2. Udfyld `.env`

Alle nøgler står i `.env` på serveren ved siden af `docker-compose.yml`. Navnene er appens indstillinger med to
understregninger: `Dexcom__ApiKey` er indstillingen `Dexcom:ApiKey`.

| Variabel | Betydning |
|---|---|
| `Google__ClientId`, `Google__ClientSecret` | OAuth-klient af typen *Webapplikation* fra et Google Cloud-projekt med Google Calendar API slået til. Uden dem virker kalenderen ikke, men resten gør. |
| `RecipeBook__ApiKey` (og evt. `RecipeBook__BaseUrl`) | Opskriftsbogen til madplanen. Adressen skal slutte med `/api/v1`. |
| `Print__BaseUrl`, `Print__ApiKey`, `Print__PrinterId` | Printserveren. Tom adresse eller nøgle = ingen printknapper. `Print__PrinterId` må være tom, når printserveren kun har én printer. |
| `Dexcom__ApiKey` (og evt. `Dexcom__BaseUrl`) | API'et med blodsukkermålinger. Tom nøgle = Dexcom-menuen viser, at det ikke er sat op. |
| `Mambeno__ApiKey` (og evt. `Mambeno__BaseUrl`) | Inspiration til madplanen. |
| `FamilyHub__TimeZone` | Tidszone for ur, hilsner og nattilstand (standard `Europe/Copenhagen`). |

Indstillinger med en standardværdi står som kommentarer i `.env.example`. Fjern `#` for at ændre dem: en linje som
`Dexcom__BaseUrl=` overskriver standardværdien med ingenting. Alle indstillinger i `web/appsettings.json` kan sættes
på samme måde, fx `Dexcom__WorkerIntervalSeconds=120`.

Start Family Hub med de nye værdier:

```bash
cd ~/familyhub && docker compose up -d
```

`.env` er i `.gitignore` og `.dockerignore`, så den kommer hverken i git eller i imaget. Brug almindelige nøgler til
de eksterne systemer og aldrig deres master-nøgler.

### 3. Forbind Google-kontoen

Google sender kun login-svaret til en https-adresse eller `localhost`. Har Family Hub sit eget domæne med https
(reverse proxy), så åbn `https://<domæne>/kalender/indstillinger` og tryk **Forbind Google-konto**. Ellers logger du
ind fra din computer gennem en SSH-tunnel:

```powershell
.\deploy\forbind-google.ps1 -Server homelab.local -User <bruger>
```

Browseren åbner **Kalenderindstillinger**. Tryk **Forbind Google-konto**, log ind, og tryk Enter i terminalen. Vælg
derefter, hvilke kalendere der vises, og hvem de hører til.

### 4. Gør Pi'en til køkkenskærm

```powershell
.\deploy\opsaet-kiosk.ps1 -ServerUrl http://homelab.local:8080 -PiHost familyhub.local -PiUser pi
ssh pi@familyhub.local sudo reboot
```

Pi'en installerer Chromium og starter Family Hub i fuld skærm, når den logger ind. Er serveren nede, venter den, til
serveren svarer igen. Indstil derefter skærmen på selve skærmen under **Indstillinger → Denne skærm**.

### 5. Begræns adgangen

Family Hub har intet login, for en køkkenskærm må aldrig stå på en login-side. Alle, der kan nå porten, kan se og
ændre alt. Sørg derfor for, at kun skærmene i huset kan nå den:

- Videresend aldrig port 8080 til internettet.
- Hold gæste-wifi adskilt fra hjemmenettet, eller læg serveren og Pi'en i eget VLAN.
- Docker åbner porte uden om `ufw`, så en `ufw`-regel alene beskytter ikke porten.
- Bruger du en reverse proxy med eget domæne, skal WebSockets være slået til, og adgangen skal begrænses dér.

## Opdatering

```powershell
.\deploy\publish-server.ps1 -Server homelab.local -User <bruger>
```

Køkkenskærmen viser kort »Et øjeblik …« og genindlæser af sig selv, når den nye version kører. `.env` og data røres
ikke. Har serveren en `.env` fra en ældre version med de gamle navne (fx `DEXCOM_API_KEY`), tilføjer `update.sh` selv
de nye navne og laver en kopi af filen først.

## Data og backup

Family Hub gemmer sine data i to Docker-volumes:

- **`familyhub_web_app_dbs`** (`/app/app_dbs` i containeren): databasen `app.db` med familiens data og nøglerne, der
  krypterer den gemte Google-adgang, og loggen `log.db`. Mistes nøglerne, skal Google-kontiene forbindes igen.
  Blodsukkermålingerne gemmes aldrig.
- **`familyhub_web_app_files`** (`/app/app_files`): filer, appen gemmer (endnu ingen).

Volumes overlever, når containeren bygges om eller fjernes med `docker compose down`. Kun `docker compose down -v`
sletter dem. Backup, mens Family Hub er stoppet, så databasen er i ro:

```bash
cd ~/familyhub && docker compose stop
docker run --rm -v familyhub_web_app_dbs:/data -v familyhub_web_app_files:/files -v "$PWD":/backup alpine \
  tar -czf /backup/familyhub-backup.tar.gz -C / data files
docker compose start
```

**Data fra en ældre version:** versioner fra før `app.db` gemte data i volumen `familyhub_familyhub-data` (eller i
mappen i `FAMILYHUB_DATA`). `docker-compose.yml` monterer den skrivebeskyttet på `/legacy`, og første start flytter
dataene ind i `app.db` af sig selv. Hvert område flyttes kun én gang, og den gamle volumen ændres aldrig.

## Nyttige kommandoer på serveren

```bash
cd ~/familyhub
docker compose ps                   # kører den? (healthy)
docker compose logs -f              # følg loggen (den gemmes også i /app/app_dbs/log.db)
docker compose restart              # genstart (skærmen genindlæser selv)
docker compose down                 # stop (data bliver)
```

`GET /health` svarer `Healthy`, når appen kører. Docker bruger den som healthcheck.

## Struktur

```
web/                       Appen (ét projekt, Blazor Server)
  components/              Skærmene: layout, forside, indstillinger, designsystemet (Ui)
                           og menuerne Calendar, School, MealPlan og Dexcom
  controllers/             Adresser, der ikke er skærme: /health og /privacypolicy
  managers/                Logikken bag hver menu og dens regler (Rules/)
  repositories/            Adgang til databaserne app.db og log.db
  services/                De eksterne systemer: Google, skolekalendere, opskriftsbog, Mambeno, printer, Dexcom
  bgworkers/               Baggrundsjob: hentning fra de eksterne systemer, print og oprydning i loggen
  data/                    EF Core: WebDbContext, tabeller, migrations og seeds
  infrastructure/          Opsætning: fejlhåndtering, logning, konfiguration, tid og import af data fra ældre versioner
  extensions/              Små hjælpefunktioner
  wwwroot/                 Css, skrifttype og scripts
  app_dbs/, app_files/     Databaserne og appens filer. Kun mapperne er i git
web/Dockerfile             Imaget (byg og kør)
docker-compose.yml         Serveren. Indstillinger fra .env (skabelon: .env.example)
deploy/
  publish-server.ps1       Byg, send og start på serveren
  forbind-google.ps1       Google-login gennem en SSH-tunnel
  opsaet-kiosk.ps1         Gør en Raspberry Pi til køkkenskærm
  server/, kiosk/          Scripts, der køres på serveren og på Pi'en
```

## Licens

Family Hub er udgivet under [Creative Commons Attribution-NonCommercial 4.0 International](LICENSE.txt)
(CC BY-NC 4.0). Du må bruge, ændre og dele koden, når du nævner ophavet og ikke bruger den kommercielt.

Skrifttypen, ikonerne og NuGet-pakkerne har deres egne licenser. De står i
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
