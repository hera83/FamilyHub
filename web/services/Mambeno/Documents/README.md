# Mambeno service – web.Services.Mambeno

**Version:** .NET 10 (sprogligt kompatibel med .NET 8+).  
**Omfang:** Samtlige 16 endpoints i den vedlagte OpenAPI 3.1.1.  
**Namespace:** `web.Services.Mambeno`.

## Installation

1. Kopiér mappen `Mambeno` ind i dit eksisterende .NET webprojekts mappe `Services`, fx `web/Services/Mambeno/`.
2. Sørg for, at projektet inkluderer `.cs`-filerne (normalt automatisk i SDK-projekter).
3. Tilføj konfigurationen nedenfor og registrér klienten i `Program.cs`.

## Program.cs

```csharp
using web.Services.Mambeno;
using web.Services.Mambeno.Interface;

builder.Services.AddHttpClient<IMambeno, Mambeno>();
```

Det kræver `Microsoft.Extensions.Http`, `Microsoft.Extensions.Configuration` og `Microsoft.Extensions.Logging` via ASP.NET Core shared framework eller tilsvarende NuGet-referencer i et almindeligt class library.

## appsettings.json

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

**BaseUrl er et eksempel.** OpenAPI-filen indeholder ingen serveradresse; angiv adressen for dit eget API. Sæt aldrig rigtige nøgler i versionsstyret `appsettings.json`. Brug fx miljøvariablerne `Mambeno__ApiKey` og `Mambeno__MasterApiKey` eller .NET User Secrets:

```bash
dotnet user-secrets init
dotnet user-secrets set "Mambeno:ApiKey" "INDSÆT_DIN_NØGLE_LOKALT"
dotnet user-secrets set "Mambeno:MasterApiKey" "INDSÆT_DIN_MASTER_NØGLE_LOKALT"
```

- **ApiKey**: almindelige endpoints (kan udelades, når MasterApiKey er angivet).
- **MasterApiKey**: kræves til Keys, Logs og opdatering af ingredienser.
- **Health og standardbillede**: kræver ingen nøgle.

## NuGet

For et standard ASP.NET Core Web-projekt er **ingen ekstra NuGet-pakker** nødvendige. For en selvstændig klassebiblioteksprojekt uden ASP.NET Core shared framework:

```bash
dotnet add package Microsoft.Extensions.Http
dotnet add package Microsoft.Extensions.Configuration.Abstractions
dotnet add package Microsoft.Extensions.Logging.Abstractions
```

## Anvendelse via dependency injection

```csharp
using web.Services.Mambeno.Dtos;
using web.Services.Mambeno.Interface;

public sealed class RecipePage(IMambeno mambeno)
{
    public async Task<SearchRecipesResponseDto> SearchAsync(CancellationToken cancellationToken)
    {
        return await mambeno.SearchRecipesAsync(new SearchRecipesRequestDto
        {
            Search = "pasta",
            Page = 1,
            PageSize = 10,
            Servings = 5
        }, cancellationToken);
    }
}
```

Også tilgængelig: `GetAllCategoriesAsync(new GetAllCategoriesRequestDto())`, som giver en liste, `GetHealthAsync(new GetHealthRequestDto())` (returnerer DTO også ved HTTP 503), og `GetDefaultImageAsync(new GetDefaultImageRequestDto())`, der returnerer `ImageBytes`.

## Fejlhåndtering

- API-kald kaster `HttpRequestException` ved uventede HTTP-statuskoder. Exception indeholder endpoint, status, forventede statusser og eventuel `ProblemDetails`-information.
- JSON-fejl kaster `JsonException` med endpoint og HTTP-status.
- Anvend `CancellationToken` til afbrydelse. Ingen automatiske retries, især ikke for skriveoperationer.
- Ingen hemmelige værdier, query-parametre eller response bodies logges af klienten.
- Oprettelse og rotation af API-nøgle returnerer rå nøgle **én gang**. Behandl den sikkert og undgå at logge DTO'en.

## Kendte begrænsninger

- Ingen `servers`-definition i OpenAPI: `Mambeno:BaseUrl` skal sættes manuelt.
- Ingen integrationstest mod en faktisk Mambeno-server er udført; korrekte nøgler og BaseUrl skal leveres af værtsprojektet.
- `Difficulty` i opskriftssøgning giver ifølge API-definitionen ingen resultater, da Mambeno ikke har sværhedsgrader.
- DTO-typerne håndterer tal, der kommer som JSON-strenge, men afsendte JSON-tal skrives som tal.
- `GetAllCategoriesResponseDto` og `GetAllKeysResponseDto` er lister, fordi API'et returnerer JSON-arrays uden wrapper.
- .NET SDK var ikke tilgængelig under genereringen: kompilering er ikke gennemført. Se statiske kontroller i leveringsbeskeden.

Se `Mambeno/Documents/AI.md` for fuld teknisk dokumentation og vedligeholdelse.
