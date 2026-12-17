# Print – C# Service (.NET 10)

Denne service indeholder alle 21 HTTP-endpoints fra brugerens **Print API 1.0.0** OpenAPI-definition. Den er beregnet til at blive kopieret direkte ind i et eksisterende ASP.NET Core-projekt.

## Installation

1. Kopiér mappen `Print/` ind i dit projekts eksisterende servicemappe (typisk `Services/Print/`).
2. Kontroller, at projektet anvender .NET 10, og at namespace `web.Services` passer.
3. Tilføj konfiguration som vist herunder.
4. Registrér servicen i `Program.cs`.

Der er ikke behov for særskilte NuGet-pakker i et standard ASP.NET Core .NET 10-projekt, fordi `HttpClientFactory`, `IConfiguration`, `ILogger` og `System.Text.Json` er tilgængelige. I et rent class-library-projekt kan referencer til `Microsoft.Extensions.Http`, `Microsoft.Extensions.Configuration.Abstractions` og `Microsoft.Extensions.Logging.Abstractions` være nødvendige, eller anvend en `FrameworkReference` til `Microsoft.AspNetCore.App`.

## Program.cs

```csharp
using web.Services.Print;
using web.Services.Print.Interface;

builder.Services.AddHttpClient<IPrint, Print>();
```

`Print`-konstruktøren konfigurerer `BaseAddress` og eventuel `TimeoutSeconds` fra `IConfiguration`. Der er ikke behov for yderligere DI-registrering af DTO'er.

## appsettings.json

```json
{
  "Print": {
    "BaseUrl": "https://print-api.example.invalid/",
    "MasterApiKey": "",
    "ApiKey": "",
    "TimeoutSeconds": 120
  }
}
```

- **BaseUrl:** API'ets faktiske rodadresse inkl. evt. path-prefix. OpenAPI angiver ingen `servers`, så adressen skal konfigureres manuelt.
- **MasterApiKey:** Bruges til Discovery, Keys, Logs og Printers. Skal være en master key, ikke en almindelig udstedt nøgle.
- **ApiKey:** Bruges til PrintJobs. Hvis tom, vælges `MasterApiKey` i stedet.
- **Health:** Kaldet sender ingen API-nøgle, jf. endpointets adgangsbeskrivelse.
- **TimeoutSeconds:** Valgfrit. Hvis udeladt, bruges HttpClients standardtimeout.

Gem aldrig rigtige API-nøgler i Git. Brug environment variables som `Print__MasterApiKey`, `Print__ApiKey` eller .NET User Secrets:

```bash
dotnet user-secrets set "Print:MasterApiKey" "DIN_HEMMELIGE_NØGLE"
dotnet user-secrets set "Print:ApiKey" "DIN_UDSTEDTE_NØGLE"
```

## Brug via dependency injection

```csharp
using web.Services.Print.Dtos;
using web.Services.Print.Interface;

public sealed class PrintExample(IPrint print)
{
    public async Task CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        var response = await print.GetHealthAsync(new GetHealthRequestDto(), cancellationToken);
        Console.WriteLine($"Status: {response.Status}; Online: {response.PrintersOnline}");
    }

    public async Task<Guid?> SubmitPdfAsync(Guid printerId, byte[] pdfBytes, CancellationToken ct = default)
    {
        var response = await print.SubmitPrintJobsAsync(new SubmitPrintJobsRequestDto
        {
            PrinterId = printerId,
            DocumentBase64 = Convert.ToBase64String(pdfBytes),
            Copies = 1,
            Color = false,
            Duplex = false
        }, ct);

        // PrintJob kan være asynkront: følg ID med GetByIdPrintJobsAsync.
        return response.Id;
    }
}
```

Brug `GetByIdPrintJobsAsync(new GetByIdPrintJobsRequestDto { Id = jobId }, ct)` til at følge et printjob og `GetByIdDiscoveryAsync` til at følge en netværkssøgning. Begge returnerer bl.a. `IsFinished` (valgfri/nullable ifølge OpenAPI).

## Vigtige detaljer

- 21 endpoints; alle har én `*RequestDto` og én `*ResponseDto` (plus afhængige modeller). `GetAllKeysAsync` og `GetAllPrintersAsync` returnerer lister af de respektive response-DTO'er.
- `GetHealthAsync` accepterer både **200** og **503** og læser den samme sundheds-DTO ved begge.
- REST-kald med **DELETE** returnerer HTTP 200 **uden JSON-body** og får en tom response-DTO.
- `StartDiscoveryAsync` accepterer `null` som request og sender da ingen JSON-body, som OpenAPI tillader.
- `UpdateKeysAsync` er en **PUT af alle felter**. `ContactName`, `ContactNote` og `ExpiresAt` bliver sendt som JSON `null`, når de er `null` i DTO'en, så de kan ryddes. `IsActive` er nullable i C# for at skelne mellem udeladt og angivet værdi. Angiv den eksplicit ved opdatering, så serverens default ikke overrasker.
- `UpdatePrintersAsync` ændrer kun de felter der sendes; `null` udelades, og en tom `Note` kan rydde noten.
- OpenAPI giver ofte `integer|string`. JSON-læsning understøtter begge via `JsonNumberHandling.AllowReadingFromString`, mens request sender tal som JSON-tal.
- Undgå at logge hele request/response-objekter. `CreateKeysAsync` og `RolloverKeysAsync` returnerer nye rå nøgler, som kun vises én gang.

## Begrænsninger og tilpasninger

- OpenAPI indeholder **ingen `servers`-adresse**, så `Print:BaseUrl` skal udfyldes.
- OpenAPI har global `x-api-key`-security, men **Health/Get** er samtidig eksplicit beskrevet som offentlig. Implementeringen følger endpoint-beskrivelsen og sender ingen nøgle til Health.
- Kun 503 for Health og 200 for øvrige endpoints er eksplicit dokumenteret. Andre HTTP-statuskoder giver `HttpRequestException` med HTTP-status og endpoint, men serverens body logges ikke (sikkerhed).
- Ingen automatisk retry ved print eller ændringer, så dubletter ikke opstår.
- API'et modtager PDF som Base64 i JSON, ikke multipart eller filupload.
- Live integration kan ikke testes uden API-URL, nøgler og adgang til printere.
- Se `Print/Documents/AI.md` for fuld teknisk dokumentation og oversigt over alle funktioner.
