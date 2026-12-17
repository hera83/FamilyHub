# Mambeno service — AI-dokumentation

Dette dokument er selvstændig teknisk kontekst til Claude Code, Codex og GitHub Copilot. OpenAPI-filen `Documents/openapi.json` er sandhedskilden for API'et, og den er kopieret direkte ud af den uploadede JSON-kodeblok uden ændringer i JSON-dokumentets indhold.

## Identitet og arkitektur

- **Navn:** Mambeno
- **Namespace:** `web.Services.Mambeno`
- **DTO-namespace:** `web.Services.Mambeno.Dtos`
- **Interface-namespace:** `web.Services.Mambeno.Interface`
- **Target:** .NET 10, kode skrevet med API'er der findes i .NET 8+
- **Omfang:** 16 af 16 dokumenterede operationer
- **Implementering:** `Mambeno/Mambeno.cs` indeholder HTTP-kald samt tre private fælles hjælpefunktioner (`CreateRequest`, `CheckResponseAsync`, `ReadJsonAsync`).
- **Afhængigheder:** `HttpClient`, `IConfiguration`, `ILogger<Mambeno>`, `System.Text.Json`. DI via `AddHttpClient<IMambeno, Mambeno>()`.
- **Ingen ekstra lag** og ingen ekstern kodegenerator i den leverede ZIP.

### Filstruktur

```text
README.md
Mambeno/
  Mambeno.cs
  Interface/IMambeno.cs
  Dtos/*.cs (en public DTO-klasse pr. fil)
  Documents/openapi.json
  Documents/AI.md
```

### Konfiguration og sikkerhed

```json
{
  "Mambeno": {
    "BaseUrl": "https://mambeno-api.example.com/",
    "ApiKey": "",
    "MasterApiKey": "",
    "TimeoutSeconds": 30
  }
}
```

OpenAPI indeholder **ingen** `servers`-blok, så brugeren skal selv angive serveradressen i `BaseUrl`. `ApiKey` foretrækkes på almindelige endpoints og `MasterApiKey` bruges som fallback. Master-only endpoints må kun bruge `MasterApiKey`. Nøglen sendes i `x-api-key` på alle beskyttede endpoints. `Health` og `Images/GetDefault` er dokumenteret som anonyme undtagelser fra den globale security-deklaration.

Placér hemmelige nøgler i environment variables (`Mambeno__ApiKey`, `Mambeno__MasterApiKey`) eller User Secrets. Log ikke nøgler, hele response-DTO'er for CreateKey/RolloverKey eller ufiltrerede request/response bodies. Kald aldrig retry automatisk ved ændringer, da dette kan udføre handlinger dobbelt.

### Fejlhåndtering og specialtilfælde

- HTTP-status godkendes ud fra dokumenterede statusser (ikke blot `IsSuccessStatusCode`).
- Health: **200 og 503 er forventede** og begge deserialiseres som `GetHealthResponseDto`; ved 503 indeholder DTO typisk status `Unhealthy`.
- Billede: `GetDefaultImageAsync` læser `image/png` som bytes, ikke JSON.
- DeleteKey: HTTP 204 indeholder ingen body. `DeleteKeyResponseDto` er tom.
- Uventet HTTP-status: `HttpRequestException` med `StatusCode`, endpoint, expected/actual, Content-Type og mulig RFC7807 titel/detail/valideringsfelter. Body logges ikke.
- Fejl i JSON: `JsonException` med endpoint, HTTP-status og Content-Type.
- `JsonNumberHandling.AllowReadingFromString` understøtter API'ets numeriske JSON-values, der kan være enten tal eller streng.
- DateTime-felter er `DateTimeOffset?`, GUID-felter er `Guid?` i response og `Guid` i krævede path-parametre.
- Strings/enums: `Difficulty` og `RecipeSort` sendes som de dokumenterede strengværdier, valideret for query.
- Optional felter på responses er nullable, fordi de ikke er `required` i OpenAPI, også når serveren typisk udfylder dem.

## Public API — fuldstændig oversigt

Alle metoder har signaturen `Task<XResponseDto> XAsync(XRequestDto request, CancellationToken cancellationToken = default)`. Parameteren `request` indeholder path/query og body-felter, hvor relevant. Ingen operationer er fravalgt.

| Metode | HTTP + path | Adgang | HTTP-svar | Input og output |
|---|---|---|---|---|
| `GetAllCategoriesAsync` | `GET /api/v1/categories` | API key eller master key | 200 | Ingen API-parametre → `GetAllCategoriesResponseDto` |
| `GetCategoryByIdAsync` | `GET /api/v1/categories/{id}` | API key eller master key | 200, 404 | id (path) → `GetCategoryByIdResponseDto` |
| `GetHealthAsync` | `GET /api/Health/Get` | anonym | 200, 503 | Ingen API-parametre → `GetHealthResponseDto` |
| `GetDefaultImageAsync` | `GET /api/Images/GetDefault` | anonym | 200 | Ingen API-parametre → `GetDefaultImageResponseDto` |
| `SearchIngredientsAsync` | `GET /api/Ingredients/Search` | API key eller master key | 200, 400 | search (query), isStaple (query), isManual (query), page (query), pageSize (query) → `SearchIngredientsResponseDto` |
| `GetIngredientByIdAsync` | `GET /api/Ingredients/GetById/{id}` | API key eller master key | 200, 404 | id (path) → `GetIngredientByIdResponseDto` |
| `UpdateIngredientAsync` | `PUT /api/Ingredients/Update/{id}` | master key | 200, 400, 404 | id (path), body: isStaple → `UpdateIngredientResponseDto` |
| `GetAllKeysAsync` | `GET /api/Keys/GetAll` | master key | 200 | Ingen API-parametre → `GetAllKeysResponseDto` |
| `GetKeyByIdAsync` | `GET /api/Keys/GetById/{id}` | master key | 200, 404 | id (path) → `GetKeyByIdResponseDto` |
| `CreateKeyAsync` | `POST /api/Keys/Create` | master key | 201 | body: name, contactName, contactNote, expiresAt → `CreateKeyResponseDto` |
| `UpdateKeyAsync` | `PUT /api/Keys/Update/{id}` | master key | 200, 404 | id (path), body: name, contactName, contactNote, expiresAt, isActive → `UpdateKeyResponseDto` |
| `DeleteKeyAsync` | `DELETE /api/Keys/Delete/{id}` | master key | 204, 404 | id (path) → `DeleteKeyResponseDto` |
| `RolloverKeyAsync` | `POST /api/Keys/Rollover/{id}` | master key | 200, 404 | id (path) → `RolloverKeyResponseDto` |
| `SearchLogsAsync` | `GET /api/Logs/Search` | master key | 200, 400 | level (query), text (query), fromUtc (query), toUtc (query), page (query), pageSize (query) → `SearchLogsResponseDto` |
| `SearchRecipesAsync` | `GET /api/v1/recipes` | API key eller master key | 200, 400 | search (query), category (query), categoryId (query), difficulty (query), maxTotalMinutes (query), ingredient (query), modifiedSince (query), sort (query), page (query), pageSize (query), servings (query) → `SearchRecipesResponseDto` |
| `GetRecipeByIdAsync` | `GET /api/v1/recipes/{id}` | API key eller master key | 200, 400, 404 | id (path), servings (query) → `GetRecipeByIdResponseDto` |

## DTO-modeller og specialiserede forhold

- Hver public API-metode har en konkret request- og response-DTO i `Dtos/`, også når input eller body er tom.
- JSON-arrays på `GetAllCategoriesAsync` og `GetAllKeysAsync` repræsenteres ved response-klasser, der arver fra `List<...>` uden JSON-wrapper. De har ingen ekstra felter.
- Søgning efter opskrifter bruger `RecipeItemDto`, `IngredientDto` og `RecipeCategoryDto` (fælles undermodeller). Søgning efter ingredienser bruger `IngredientItemDto`; logs bruger `LogItemDto`.
- JSON-schemaets `ProblemDetails` og `ValidationProblemDetails` er dokumenteret som DTO'er, mens fejlhåndtering bruger en letvægts-`JsonDocument`-læsning til status/fejlbesked.
- `CreateKeyResponseDto` og `RolloverKeyResponseDto` indeholder den rå `Key`-værdi. Den kan **ikke** hentes igen fra læseendpoints.
- `UpdateKeyRequestDto` udfører en fuld overskrivning på API'et. Klienten bør sende aktuelle værdier for felter, der ikke skal ændres. `IsActive=false` deaktiverer straks nøglen. `IsActive=null` betyder ikke sendt (serverens dokumenterede default er true).
- `UpdateIngredientRequestDto.IsStaple` er en `bool?`. `true`/`false` skifter klassifikation; `null` udelader feltet, hvilket ifølge OpenAPI genskaber regelbaseret klassifikation.
- Opskrifter understøtter `Servings` i intervallet 1–100. Med `Servings` skalerer serveren ingrediensmængder; klienten beregner ikke selv.
- `SearchRecipesRequestDto.Ingredient` er en liste: hvert element sendes som sin egen `ingredient=...` query-parameter (AND-semantik).
- Resultater kan indeholde billeder via URL på mambeno.dk og et default-billede. API'et downloader ikke opskriftsbilleder for klienten.

## Eksempler

Registrering i `Program.cs`:

```csharp
using web.Services.Mambeno;
using web.Services.Mambeno.Interface;

builder.Services.AddHttpClient<IMambeno, Mambeno>();
```

Læs opskrifter og skalér til fem personer:

```csharp
var result = await mambeno.SearchRecipesAsync(new SearchRecipesRequestDto
{
    Search = "pasta",
    Page = 1,
    PageSize = 20,
    Servings = 5,
    Ingredient = new List<string> { "tomat", "ost" }
}, cancellationToken);

foreach (var recipe in result.Items ?? [])
    Console.WriteLine(recipe.Title);
```

Enkelt opskrift:

```csharp
var recipe = await mambeno.GetRecipeByIdAsync(
    new GetRecipeByIdRequestDto { Id = 123, Servings = 5 }, cancellationToken);
```

Health med mulig HTTP 503 som DTO:

```csharp
var health = await mambeno.GetHealthAsync(new GetHealthRequestDto(), cancellationToken);
if (health.Status == "Unhealthy")
    Console.WriteLine(health.Message);
```

Håndtér HTTP-fejl:

```csharp
try
{
    var result = await mambeno.GetIngredientByIdAsync(
        new GetIngredientByIdRequestDto { Id = 123 }, cancellationToken);
}
catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
{
    // Ingrediensen findes ikke i API'et.
}
```

## Vedligeholdelse og udvidelse

1. Læs altid `Documents/openapi.json` først; opfind ikke endpoints, felter eller godkendte statuskoder.
2. Ved nye operationer: tilføj en public `XAsync`, `XRequestDto.cs`, `XResponseDto.cs`, og nøjagtig samme signatur i `IMambeno`.
3. Opdater URL, path/query/body samt autorisationsniveau og forventede HTTP-statusser konsekvent.
4. Benyt `CancellationToken`, bevarelse af RFC7807-fejldetaljer og dansk dokumentation/kommentarer.
5. Hold implementeringen i én servicefil; tilføj ikke abstraktionslag uden et konkret API-behov.
6. Opdatér både README og AI.md, når konfiguration, DTO'er eller endpointfunktionalitet ændres.
7. Lav unit tests med en mock `HttpMessageHandler`, bl.a. for repeated query, korrekt auth-header, 503 Health, 204 Delete, 400 ProblemDetails, 404 og tal som JSON-strenge.
8. Ved ændringer af nøgler: vær opmærksom på, at create/rollover returnerer hemmeligheder én gang, og de ikke må logges eller caches ukritisk.

## Kendte begrænsninger og afvigelser

- `servers` er ikke angivet i OpenAPI — BaseUrl skal udfyldes manuelt.
- Global `security` kræver API-key, men operationsteksten siger, at Health og default-billede er anonyme. Serviceimplementeringen følger de specifikke endpointbeskrivelser.
- `Difficulty`-filteret returnerer altid tom liste ifølge dokumentationen, da Mambeno ikke registrerer sværhedsgrad.
- Ingen serverintegrationstest er udført; korrekt serveradresse og credentials kendes ikke.
- .NET SDK er ikke installeret i genereringsmiljøet; faktisk kompilering er derfor ikke udført. Statiske konsistenschecks udføres separat.
- OpenAPI-kildens JSON indeholder `integer|string` for flere talfelter. Klienten accepterer numeriske strenge, men modellen repræsenterer dem som nullable tal.
- Der er ingen ikke-implementerede endpoints i denne version.
