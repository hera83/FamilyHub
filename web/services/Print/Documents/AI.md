# Print – udvikler- og AI-dokumentation

Dette dokument er skrevet til Claude Code, Codex og GitHub Copilot, så servicen kan vedligeholdes uden den oprindelige samtale.

## Formål og kontekst

Integrér Print API version `1.0.0` fra den vedhæftede OpenAPI 3.1.1-definition i eksisterende ASP.NET Core-applikationer. Servicen håndterer printer discovery, printerregistrering, printerstatus, API-nøgler, logs og asynkrone PDF-printjobs.

- Servicenavn: **Print**.
- Framework: **.NET 10** (C# understøttet af .NET 10).
- Namespace: `web.Services.Print`.
- DTO-namespace: `web.Services.Print.Dtos`.
- Interface: `web.Services.Print.Interface.IPrint`.
- OpenAPI-kilde: `Documents/openapi.json`, den komplette JSON-tekst fra uploadet indhold (uden Markdown code fences).
- Omfang: **21 ud af 21 endpoints**.

## Filstruktur

```text
README.md (i ZIP-roden)
Print/
  Print.cs
  Interface/IPrint.cs
  Dtos/*.cs              (alle requests, responses og fælles undermodeller)
  Documents/openapi.json
  Documents/AI.md
```

Hver servicefunktion har en `{FunctionName}RequestDto.cs` og en `{FunctionName}ResponseDto.cs` i `Dtos`. API-schemareferencer er egne klasser. GET/DELETE uden JSON-input har DTO'er til path og query-parametre eller tomme DTO'er; sti-parametre i body-DTO'er har `[JsonIgnore]` og overføres kun via URL.

## Implementerede public funktioner

Metoderne er alle `Task`-baserede, tager en RequestDto og har valgfri `CancellationToken` til sidst. Alle metoder findes i `IPrint`. Listen nedenfor bruger C#-metodenavn inkl. `Async`.

| Funktion | Metode og endpoint | Input | Returtype | Nøgle |
|---|---|---|---|---|
| `StartDiscoveryAsync` | `POST /api/Discovery/Start` | `StartDiscoveryRequestDto`: ingen sti-/query-parametre; JSON-body: StartDiscoveryRequestDto | `StartDiscoveryResponseDto` | master |
| `GetByIdDiscoveryAsync` | `GET /api/Discovery/GetById/{id}` | `GetByIdDiscoveryRequestDto`: id (path); ingen JSON-body | `GetByIdDiscoveryResponseDto` | master |
| `GetHealthAsync` | `GET /api/Health/Get` | `GetHealthRequestDto`: ingen sti-/query-parametre; ingen JSON-body | `GetHealthResponseDto` | uden nøgle |
| `GetAllKeysAsync` | `GET /api/Keys/GetAll` | `GetAllKeysRequestDto`: ingen sti-/query-parametre; ingen JSON-body | `List<GetAllKeysResponseDto>` | master |
| `GetByIdKeysAsync` | `GET /api/Keys/GetById/{id}` | `GetByIdKeysRequestDto`: id (path); ingen JSON-body | `GetByIdKeysResponseDto` | master |
| `CreateKeysAsync` | `POST /api/Keys/Create` | `CreateKeysRequestDto`: ingen sti-/query-parametre; JSON-body: CreateKeysRequestDto | `CreateKeysResponseDto` | master |
| `UpdateKeysAsync` | `PUT /api/Keys/Update/{id}` | `UpdateKeysRequestDto`: id (path); JSON-body: UpdateKeysRequestDto | `UpdateKeysResponseDto` | master |
| `DeleteKeysAsync` | `DELETE /api/Keys/Delete/{id}` | `DeleteKeysRequestDto`: id (path); ingen JSON-body | `DeleteKeysResponseDto` | master |
| `RolloverKeysAsync` | `POST /api/Keys/Rollover/{id}` | `RolloverKeysRequestDto`: id (path); ingen JSON-body | `RolloverKeysResponseDto` | master |
| `SearchLogsAsync` | `GET /api/Logs/Search` | `SearchLogsRequestDto`: Level (query), Text (query), FromUtc (query), ToUtc (query), Page (query), PageSize (query); ingen JSON-body | `SearchLogsResponseDto` | master |
| `GetAllPrintersAsync` | `GET /api/Printers/GetAll` | `GetAllPrintersRequestDto`: IsActive (query); ingen JSON-body | `List<GetAllPrintersResponseDto>` | master |
| `GetByIdPrintersAsync` | `GET /api/Printers/GetById/{id}` | `GetByIdPrintersRequestDto`: id (path); ingen JSON-body | `GetByIdPrintersResponseDto` | master |
| `RegisterPrintersAsync` | `POST /api/Printers/Register` | `RegisterPrintersRequestDto`: ingen sti-/query-parametre; JSON-body: RegisterPrintersRequestDto | `RegisterPrintersResponseDto` | master |
| `UpdatePrintersAsync` | `PUT /api/Printers/Update/{id}` | `UpdatePrintersRequestDto`: id (path); JSON-body: UpdatePrintersRequestDto | `UpdatePrintersResponseDto` | master |
| `RefreshPrintersAsync` | `POST /api/Printers/Refresh/{id}` | `RefreshPrintersRequestDto`: id (path); ingen JSON-body | `RefreshPrintersResponseDto` | master |
| `PrintTestPagePrintersAsync` | `POST /api/Printers/PrintTestPage/{id}` | `PrintTestPagePrintersRequestDto`: id (path); ingen JSON-body | `PrintTestPagePrintersResponseDto` | master |
| `DeletePrintersAsync` | `DELETE /api/Printers/Delete/{id}` | `DeletePrintersRequestDto`: id (path); ingen JSON-body | `DeletePrintersResponseDto` | master |
| `SubmitPrintJobsAsync` | `POST /api/PrintJobs/Submit` | `SubmitPrintJobsRequestDto`: ingen sti-/query-parametre; JSON-body: SubmitPrintJobsRequestDto | `SubmitPrintJobsResponseDto` | master eller udstedt nøgle |
| `GetByIdPrintJobsAsync` | `GET /api/PrintJobs/GetById/{id}` | `GetByIdPrintJobsRequestDto`: id (path); ingen JSON-body | `GetByIdPrintJobsResponseDto` | master eller udstedt nøgle |
| `GetAllPrintJobsAsync` | `GET /api/PrintJobs/GetAll` | `GetAllPrintJobsRequestDto`: PrinterId (query), Status (query), Page (query), PageSize (query); ingen JSON-body | `GetAllPrintJobsResponseDto` | master eller udstedt nøgle |
| `CancelPrintJobsAsync` | `POST /api/PrintJobs/Cancel/{id}` | `CancelPrintJobsRequestDto`: id (path); ingen JSON-body | `CancelPrintJobsResponseDto` | master eller udstedt nøgle |

Ved en tom response-body (DELETE) returneres en tom `DeleteKeysResponseDto` eller `DeletePrintersResponseDto`. Lister er `List<GetAllKeysResponseDto>` og `List<GetAllPrintersResponseDto>`.

## Typemapping og serialisering

- `string/uuid` mappes til `Guid`, `string/date-time` til `DateTimeOffset`.
- `integer` med `int64` er `long`; `int32` er `int`.
- OpenAPI-union `integer|string` med numerisk format mappes til `int`/`long`; JSON-deserialisering tillader også quoted tal.
- `boolean` er `bool`, arrays er `List<T>`, `additionalProperties` er `Dictionary<string,T>`.
- Properties uden `required` markeres nullable (`?`), så manglende JSON-felter ikke forveksles med værdien 0 eller false. OpenAPI kræver næsten ingen response-properties.
- `JsonPropertyName` sikrer JSON-property-navne, inkl. camelCase.
- Requests anvender JSON og undlader som udgangspunkt null-felter. Undtagelser: `UpdateKeysRequestDto.ContactName`, `ContactNote` og `ExpiresAt` sender `null` eksplicit for at kunne nulstilles. `SubmitPrintJobsRequestDto.PrinterId` sender også eksplicit `null`, hvilket er tilladt af det deklarerede nullable schema, selv om serveren normalt forventer en identificeret printer.
- `StartDiscoveryRequestDto` har ikke påkrævede felter, og operationen må have ingen body eller JSON-null. Implementeringen sender ingen body ved `null` request.

## Authentication og konfiguration

OpenAPI beskriver headeren `x-api-key`. Brug indstillingerne i konfigurationssektionen `Print`:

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

- `MasterApiKey`: **Discovery, Keys, Logs og Printers**.
- `ApiKey`: **PrintJobs**, alternativt `MasterApiKey` hvis `ApiKey` er tom.
- `Health/Get`: ingen nøgle. Dette er bevidst, fordi endpointbeskrivelsen siger *Everyone, also without a key*, selvom OpenAPI's globale security kræver ApiKey.
- Ingen autenticeringstokens eller password-login er dokumenteret; tilføj ikke sådanne mekanismer uden ny definition.
- Brug miljøvariabler (`Print__MasterApiKey`, `Print__ApiKey`), .NET User Secrets eller en secret manager til produktionsnøgler.
- `BaseUrl` skal konfigureres manuelt; OpenAPI har ikke `servers`.

## Fejlhåndtering, logning og sikkerhed

- Kun HTTP **200** er accepteret for alle endpoints, undtagen **Health/Get**, der også accepterer **503** og deserialiserer den dokumenterede `GetHealthResponseDto`.
- Andre HTTP-responser resulterer i `HttpRequestException` med HTTP-statuskode, endpoint, medietype og varighed.
- Ugyldig eller tom JSON-response resulterer i `JsonException` med kontekst.
- `CancellationToken` sendes til HTTP-request og body-læsning; cancellation propagateres.
- Der foretages ikke automatisk retry. PrintJob Submit, Keys Create/Update/Rollover og andre POST/PUT/DELETE må ikke retries uden idempotensgaranti.
- Logs indeholder aldrig x-api-key, JSON-body, response-body eller query-strengen. Query-feltet `Text` i logsøgning kan være følsomt.
- **Særligt:** `CreateKeysResponseDto.Key` og `RolloverKeysResponseDto.Key` indeholder hemmelige rå nøgler, som aldrig vises igen. Disse må ikke logges eller udstilles uforsigtigt.

## Workflow og eksempler

### Program.cs

```csharp
using web.Services.Print;
using web.Services.Print.Interface;

builder.Services.AddHttpClient<IPrint, Print>();
```

### Discovery (master)

```csharp
var discovery = await print.StartDiscoveryAsync(new StartDiscoveryRequestDto
{
    TimeoutSeconds = 3,
    ScanSubnet = false,
    IncludeNonHp = false
}, cancellationToken);

// Gentag senere dette API-kald efter behov, indtil IsFinished == true.
var result = await print.GetByIdDiscoveryAsync(
    new GetByIdDiscoveryRequestDto { Id = discovery.Id ?? Guid.Empty }, cancellationToken);
```

En discovery-scanning kan fortsætte i baggrunden på serveren; selve klientservicen poller **ikke** automatisk.

### PDF-print (alle nøgler)

```csharp
var job = await print.SubmitPrintJobsAsync(new SubmitPrintJobsRequestDto
{
    PrinterId = printerId,
    DocumentBase64 = Convert.ToBase64String(pdfBytes),
    Copies = 1,
    Color = false,
    Duplex = true,
    Pages = "1-3"
}, cancellationToken);

if (job.Id is Guid jobId)
{
    var current = await print.GetByIdPrintJobsAsync(
        new GetByIdPrintJobsRequestDto { Id = jobId }, cancellationToken);
    // current.IsFinished: true ved Completed/Failed/Canceled.
}
```

### Printerliste og online-check

```csharp
var printers = await print.GetAllPrintersAsync(new GetAllPrintersRequestDto
{
    IsActive = true
}, cancellationToken);
var health = await print.GetHealthAsync(new GetHealthRequestDto(), cancellationToken);
```

### Nøgleopdatering

```csharp
var updated = await print.UpdateKeysAsync(new UpdateKeysRequestDto
{
    Id = keyId,          // URL-sti: serialiseres ikke i JSON
    Name = "Integration A",
    ContactName = null, // sendes som JSON null (rydder feltet)
    ContactNote = null,
    ExpiresAt = null,
    IsActive = true
}, cancellationToken);
```

PUT erstatter de relevante nøglefelter og er ikke delvis opdatering.

## Kendte begrænsninger og vigtige OpenAPI-kendetegn

1. Ingen `servers`-definition: BaseUrl skal sættes af integrationen.
2. Global `security` kræver ApiKey, mens Health endpoint-beskrivelsen siger, at ingen nøgle kræves; vi følger beskrivelsen på Health.
3. Ingen dokumenterede 400/401/403/404/500-responsmodeller. Andre statuser end nævnt ovenfor er fejl; fejlbody analyseres ikke, da den kan rumme følsomme oplysninger.
4. `UpdateKeys` beskrives som en fuld PUT; nullable body-værdier nulstiller kontaktfelter. `UpdatePrinters` ændrer kun de felter, som faktisk sendes. De må ikke forveksles.
5. Discovery's subnet-scanning kan tage tid; `GetByIdDiscovery` giver status og fremskridt.
6. Kun HP-printere kan registreres ifølge Discovery-printerbeskrivelsen; `IncludeNonHp` ændrer kun, hvad der vises ved søgning.
7. PrintJobs understøtter **kun PDF som Base64 i JSON** og returstatus er asynkron; indsendelse garanterer ikke afsluttet print.
8. Der er ingen serveradresse, ingen test credentials og ingen printeradgang i leverancen. Ingen faktisk integrationstest.
9. API-modellerne har generelt ikke angivne required response-properties; nullable typer er en bevidst, schema-tro strategi.
10. `PrinterId` er samtidig `required` og nullable i OpenAPI's Submit body. Denne inkonsistens er bevaret i DTO'en; almindelig brug skal angive en faktisk GUID.

## Regler for videreudvikling

- Hold alle endpoints i `Print.cs` og metodesignaturerne identiske i `Interface/IPrint.cs`.
- Opret altid parret `{FunctionName}RequestDto.cs` + `{FunctionName}ResponseDto.cs`, og læg eventuelle undermodeller i individuelle DTO-filer.
- Brug `Documents/openapi.json` som sandhedskilde; opfind ikke endpoints, headers eller JSON-properties.
- Hold rå nøgler ude af logs, exceptions og commit-historik.
- Bevar korrekt håndtering af `Health/Get` HTTP 503 som et læsbart status-svar.
- Bevar `.NET 10`, `web.Services.Print.*` namespaces, `CancellationToken`, `HttpClient` og `System.Text.Json`.
- Efter ændringer: kontrollér alle 21 endpoints, build med `dotnet build` i et midlertidigt ASP.NET Core-projekt og lav integrationstest med et rigtigt API-miljø.
