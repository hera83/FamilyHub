# Family Hub

Familiens køkkenskærm – kalender, madplan og mere. Serveren kører i **Docker** i homelab'en, og en
**Raspberry Pi** med 19" touchskærm viser den i Chromium i kiosktilstand.
Bygget i C# med .NET 10 (Blazor Server).

**Status:** Fundamentet er på plads: app-skal med navigation, designsystem, dansk skærmtastatur med
touch-detektion, toasts og informationsbokse, indstillinger pr. skærm og for familien, nattilstand og
opsætning til Docker og Raspberry Pi. *Kalender* viser familiens Google-kalendere (dag, uge, måned) og kan tilføje aftaler.
*Madplan* er et skelet, klar til at blive bygget.

```
Homelab-server (Docker)                          Raspberry Pi 5 + touchskærm
┌──────────────────────────────┐                 ┌──────────────────────────────┐
│ service "web"                │  http :8080     │ Chromium i kiosktilstand     │
│  Blazor Server (.NET 10)     │ ◄────────────── │  (kun visning og touch)      │
│  volumes: app_dbs, app_files │   hjemmenettet  │                              │
└──────────────────────────────┘                 └──────────────────────────────┘
        ▲ .env: nøgler (fx Google__ClientId, Dexcom__ApiKey)
```

## Installation

Det skal du bruge:

- **En server** med Docker og compose-plugin (`docker compose version`) og SSH-adgang. x64 eller arm64.
- **En Raspberry Pi** med Raspberry Pi OS (64-bit, med skrivebord), touchskærm og SSH slået til.
- **Din bærbare** med .NET 10 SDK og OpenSSH (følger med Windows). Herfra sendes og opdateres alt.

Eksemplerne bruger `homelab.local` som serveren og `familyhub.local` som Pi'en. Ret dem til dine egne navne.

### 1. Start serveren

Fra projektmappen på den bærbare:

```powershell
.\deploy\publish-server.ps1 -Server homelab.local -User <bruger>
```

Scriptet kører alle tests, sender kildekoden til `~/familyhub` på serveren (aldrig `.env`, nøgler eller bin/obj),
bygger imaget dér og starter containeren. Første gang opretter det `~/familyhub/.env` ud fra
[.env.example](.env.example).

Tjek, at den kører: åbn <http://homelab.local:8080> i browseren.

<details>
<summary>Uden scriptet (fx med git på serveren)</summary>

```bash
git clone <repo> ~/familyhub && cd ~/familyhub
cp .env.example .env && nano .env
docker compose up -d --build        # eller: bash deploy/server/update.sh
```

</details>

### 2. Udfyld `.env`

Alle indstillinger og hemmeligheder står i `.env` på serveren, ved siden af `docker-compose.yml`:

```bash
ssh <bruger>@homelab.local
nano ~/familyhub/.env
```

Navnene er appens indstillinger med to understregninger (`Dexcom__ApiKey` er `Dexcom:ApiKey` i `web/appsettings.json`).
Indstillinger med en standardværdi står som kommentarer i `.env.example`. Fjern `#` for at ændre dem.

| Variabel | Standard | Betydning |
|---|---|---|
| `Google__ClientId`, `Google__ClientSecret` | – | `client_id` og `client_secret` fra Googles nøglefil. |
| `RecipeBook__ApiKey` | – | Nøglen til familiens opskriftsbog (madplanen). |
| `RecipeBook__BaseUrl` | `https://opskriftsbog.ramskov.pro/api/v1` | Opskriftsbogens adresse. Skal kun sættes, hvis den flytter. |
| `Print__BaseUrl`, `Print__ApiKey`, `Print__PrinterId` | – | Familiens printserver. Tom = ingen printknapper. |
| `Dexcom__ApiKey`, `Mambeno__ApiKey` | – | Nøglerne til blodsukker og Mambeno. Tom = ikke sat op. |
| `FamilyHub__TimeZone` | `Europe/Copenhagen` | Tidszone for ur, hilsner og nattilstand. |

Har serveren en `.env` fra en ældre version (fx `DEXCOM_API_KEY`), tilføjer `deploy/server/update.sh` selv de nye navne
ud fra de gamle og laver en kopi af filen først. De gamle linjer bliver stående.

Porten kan ikke ændres: Family Hub svarer altid på **port 8080** på alle serverens netkort.

Google-værdierne kommer fra en OAuth-klient af typen *Webapplikation* i et Google Cloud-projekt med
Google Calendar API slået til. Kalenderen virker ikke uden dem, men resten af Family Hub gør.

Genstart containeren med de nye værdier:

```bash
cd ~/familyhub && docker compose up -d
```

`.env` er i `.gitignore` og `.dockerignore`. Den kommer hverken i git eller i imaget.

### 3. Forbind Google-kontoen

Google sender kun login-svaret tilbage til en https-adresse eller `localhost`. Har Family Hub sit eget domæne med
https (reverse proxy), så åbn `https://<domæne>/kalender/indstillinger` og tryk **Forbind Google-konto**.
Ellers logger du ind fra den bærbare gennem en SSH-tunnel:

```powershell
.\deploy\forbind-google.ps1 -Server homelab.local -User <bruger>
```

Browseren åbner Kalenderindstillinger. Tryk **Forbind Google-konto**, log ind, og tryk Enter i terminalen.

### 4. Gør Pi'en til køkkenskærm

```powershell
.\deploy\opsaet-kiosk.ps1 -ServerUrl http://homelab.local:8080 -PiHost familyhub.local -PiUser pi
ssh pi@familyhub.local sudo reboot
```

Pi'en installerer Chromium og starter Family Hub i fuld skærm, når den logger ind. Er serveren nede, venter den,
til serveren svarer igen. Har Pi'en tidligere kørt Family Hub selv, stoppes den gamle service (data bliver liggende).

Indstil så skærmen på selve skærmen under **Indstillinger → Denne skærm** (tastatur, tema, visningsstørrelse).

### 5. Begræns adgangen

Family Hub har endnu ingen login. Alle, der kan nå porten, kan se og ændre. Sørg for, at kun Pi'en
(og evt. familiens telefoner) kan nå den:

- Hold gæste-wifi adskilt fra hjemmenettet i routeren, eller læg serveren og Pi'en i eget VLAN.
- Bloker port 8080 udefra i routeren – den skal aldrig videresendes til internettet.

Bemærk: Docker åbner porte uden om `ufw` – en `ufw`-regel alene beskytter ikke porten.
Bruger du en reverse proxy foran, skal WebSockets være slået til.

## Opdatering

```powershell
.\deploy\publish-server.ps1 -Server homelab.local -User <bruger>
```

Køkkenskærmen viser kort "Et øjeblik …" og genindlæser af sig selv, når den nye version kører.
`.env` og data røres ikke.

## Data og backup

Family Hub gemmer sine data i to Docker-volumes:

- **`familyhub_web_app_dbs`** (`/app/app_dbs`): databasen `app.db` med alle familiens data og nøglerne, der krypterer
  den gemte Google-adgang, og loggen `log.db`. Mistes nøglerne, skal Google-kontiene forbindes igen.
- **`familyhub_web_app_files`** (`/app/app_files`): filer, appen gemmer (endnu ingen).

Backup (stop først, så databasen er i ro):

```bash
cd ~/familyhub && docker compose stop
docker run --rm -v familyhub_web_app_dbs:/data -v "$PWD":/backup alpine tar -czf /backup/familyhub-app_dbs.tar.gz -C /data .
docker compose start
```

**Gamle data:** versioner fra før `app.db` gemte data i volumen `familyhub_familyhub-data` (eller mappen i `FAMILYHUB_DATA`).
Den monteres skrivebeskyttet på `/legacy`, og første start flytter dataene ind i `app.db` af sig selv. Hvert område flyttes
kun én gang (tabellen `LegacyImports` i `app.db`), og den gamle volumen ændres aldrig og bliver liggende som backup.

## Nyttige kommandoer på serveren

```bash
cd ~/familyhub
docker compose ps                   # kører den? (healthy)
docker compose logs -f              # følg loggen (den gemmes også i /app/app_dbs/log.db)
docker compose restart              # genstart (skærmen genindlæser selv)
docker compose down                 # stop (data bliver)
```

## Udvikling

Kræver .NET 10 SDK.

```powershell
dotnet run --project web                   # åbn http://localhost:5080
```

Google-nøgler under udvikling: læg nøglefilen som `.secrets\google-client.json` (mappen er i `.gitignore`), og sæt
`Google:KeyFile` til `../.secrets/google-client.json` i `web\appsettings.Development.json`. Øvrige nøgler: `dotnet user-secrets`
(fx `dotnet user-secrets set Dexcom:ApiKey <nøgle> --project web`). Alle indstillinger står i `web\appsettings.json`.
Gå til **Indstillinger → Komponentoversigt** for at se og afprøve alle byggeklodserne –
også skærmtastaturet, hvis din skærm har touch.

## Struktur

```
web/                     Appen (ét projekt, Blazor Server)
  components/            Skærmene: layout, forside, indstillinger, designsystemet (Ui)
                         og menuerne Calendar, School, MealPlan og Dexcom
  controllers/           Adresser, der ikke er skærme: /health og /privacypolicy
  managers/              Logikken bag menuerne
  repositories/          Adgang til egne databaser: loggen og kvitteringerne for importen af gamle data
  services/              De eksterne systemer: Google, printeren, opskriftsbogen, Mambeno, Dexcom
  bgworkers/             Baggrundsjob: synkronisering, print og oprydning i loggen
  data/                  Databasen app.db (EF Core: WebDbContext, tabeller, migrations, seeds) og indtil videre madplanen
  infrastructure/        Opsætning: fejlhåndtering, logning, konfiguration, lagring, tid, import af gamle data
  app_dbs/               Databaserne (app.db og log.db). Kommer ikke i git
  app_files/             Filer, appen gemmer (endnu ingen). Kommer ikke i git
  extensions/            Små hjælpefunktioner
  wwwroot/               Css, skrifttype, scripts
web/Dockerfile           Imaget (byg + kør)
docker-compose.yml       Serveren; indstillinger fra .env (skabelon: .env.example)
deploy/
  publish-server.ps1     Test, send og start på serveren
  forbind-google.ps1     Google-login gennem SSH-tunnel
  opsaet-kiosk.ps1       Gør en Raspberry Pi til køkkenskærm
  server/  kiosk/        Scripts, der køres på serveren og på Pi'en
```
