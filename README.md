# Family Hub

Family Hub er en køkkenskærm til familien. Den samler dagens aftaler, børnenes skoleskemaer, ugens aftensmad med indkøbsliste, familiens lister og blodsukkeret på én touchskærm, og alle skærme i huset ser de samme data med det samme. Appen er skrevet i C# med .NET 10 og Blazor Server, kører i Docker på en server i hjemmet og vises i en browser i fuld skærm, fx på en Raspberry Pi med touchskærm. Brugerfladen er på dansk.

- **Kalender:** aftaler fra Google Kalender for hele familien med farve pr. person. Aftaler kan oprettes, rettes og slettes fra skærmen.
- **Skole:** skoleskemaer, som kan følge skolens kalender-link (iCal, fx Moodle) og vise ugens ændringer.
- **Madplan:** aftensmad pr. dag fra familiens opskriftsbog, inspiration fra Mambeno og en indkøbsliste. Opskrifter og indkøbslisten kan printes.
- **Lister:** fælles lister, som kan have flere afsnit, fx en fest med gæster, menu og indkøb. Punkter med flueben, person, note og beløb, arkiv og kopi.
- **Dexcom:** blodsukkeret lige nu, en graf for op til 24 timer og tid i målområdet.
- **Indstillinger:** hver skærm har sit eget skærmtastatur, tema med nattilstand, visningsstørrelse og pauseskærm.

De eksterne systemer er valgfri. Mangler en nøgle, viser den menu, hvad der mangler, og resten virker.

## Installation med Docker

Det skal du bruge: en server med Docker, compose-plugin (`docker compose version`) og git. x64 eller arm64.

```bash
git clone https://github.com/hera83/FamilyHub.git familyhub
cd familyhub
cp .env.example .env && chmod 600 .env
nano .env                        # udfyld nøglerne, se næste afsnit
docker compose up -d --build
```

Imaget bygges på serveren ud fra kildekoden. Åbn derefter `http://<server>:8080` i skærmens browser, og indstil skærmen under **Indstillinger → Denne skærm**.

- **Opdatering:** `git pull && docker compose up -d --build` i mappen `familyhub`.
- **Status og log:** `docker compose ps` og `docker compose logs -f web`.
- **Data:** databasen ligger i Docker-volumen `familyhub_web_app_dbs` og appens filer i `familyhub_web_app_files`. De bliver liggende, når containeren bygges om eller fjernes med `docker compose down`. Tag backup af begge.
- **Adgang:** Family Hub har intet login, så alle, der kan nå port 8080, kan se og ændre alt. Videresend aldrig porten til internettet, og hold gæste-wifi adskilt fra hjemmenettet. Docker åbner porte uden om `ufw`. Bruger du en reverse proxy med eget domæne, skal WebSockets være slået til, og adgangen skal begrænses dér.

## `.env`-filen

`.env` ligger ved siden af `docker-compose.yml` og indeholder nøglerne til de eksterne systemer. Skabelonen er `.env.example`. Navnene er appens indstillinger med to understregninger: `Dexcom__ApiKey` er indstillingen `Dexcom:ApiKey` i `web/appsettings.json`. Kør `docker compose up -d` efter en ændring.

| Variabel | Betydning |
|---|---|
| `Google__ClientId`, `Google__ClientSecret` | OAuth-klient af typen *Webapplikation* fra et Google Cloud-projekt med Google Calendar API slået til. Uden dem virker kalenderen ikke. |
| `RecipeBook__ApiKey` (og evt. `RecipeBook__BaseUrl`) | Opskriftsbogen til madplanen. Adressen skal slutte med `/api/v1`. |
| `Print__ApiKey`, `Print__PrinterId` (og evt. `Print__BaseUrl`) | Printserveren. Tom nøgle = ingen printknapper. `Print__PrinterId` er printerens id (et GUID) på printserveren og må være tom, når printserveren kun har én printer. |
| `Dexcom__ApiKey` (og evt. `Dexcom__BaseUrl`) | API'et med blodsukkermålinger (Dexcom v2). Hvilke familiemedlemmer der vises, vælges på skærmen under **Dexcom → Indstillinger**. |
| `Mambeno__ApiKey` (og evt. `Mambeno__BaseUrl`) | Inspiration til madplanen. |
| `Lists__MasterPin` | Masterkoden (4-8 cifre) til **Glemt koden?** på en liste med pinkode. Tom = en glemt kode kan ikke nulstilles. |
| `FamilyHub__TimeZone` | Tidszone for ur, hilsner og nattilstand (standard `Europe/Copenhagen`). |
| `FAMILYHUB_DATA` | Kun ved opdatering fra en version før `app.db`: den gamle data-volume eller mappe (standard volumen `familyhub-data`). |

- Indstillinger med en standardværdi står som kommentarer i `.env.example`. Fjern `#` for at ændre dem. En linje som `Dexcom__BaseUrl=` overskriver standardværdien med ingenting.
- Alle indstillinger i `web/appsettings.json` kan sættes på samme måde, fx `Dexcom__WorkerIntervalSeconds=120`.
- Brug almindelige nøgler til de eksterne systemer og aldrig deres master-nøgler. `.env` er i `.gitignore` og `.dockerignore`, så den kommer hverken i git eller i imaget.
- **Google-login** virker kun, når Family Hub er åbnet via https eller `localhost`. Tilføj omdirigerings-URI'en `https://<domæne>/kalender/google/callback` i OAuth-klienten, hvis Family Hub har eget domæne med https. Ellers tilføj `http://localhost:5099/kalender/google/callback`, åbn en SSH-tunnel fra en computer med `ssh -N -L 5099:localhost:8080 <bruger>@<server>`, og åbn `http://localhost:5099/kalender/indstillinger` dér.
