# OpenAI Service – .NET 10

Universel HTTP-klient til OpenAI-kompatible API'er, fx OpenAI, Ollama, llama.cpp,
LM Studio, vLLM, LiteLLM, OpenRouter og egne gateways.

**Namespace:** `web.Services.OpenAIService`  
**Framework:** .NET 10 / C# 14  
**Afhængigheder:** .NET 10 SDK og ASP.NET Core shared framework. Ingen eksterne NuGet-pakker.

## 1. Installation

Vælg én metode:

**A. Project reference:** Pak arkivet ud, og tilføj en reference fra dit webprojekt:

```powershell
dotnet add web/web.csproj reference ./OpenAI-Service/OpenAIService/OpenAIService.csproj
```

Tilpas stierne, så de matcher din løsning.

**B. Kopiér kildekoden:** Kopiér mappen `OpenAIService` til `web/Services/`.
Hvis du anvender denne metode, skal du fjerne `OpenAIService.csproj` fra den
kopierede mappe. Anvend ikke samtidig en project reference, da det kan give dubletter.

## 2. Konfiguration

Tilføj dette i dit eksisterende `appsettings.json`:

```json
{
  "OpenAI": {
    "Url": "http://localhost:11434/v1",
    "ApiKey": "",
    "Model": "gemma4:12b"
  }
}
```

URL'en er API'ets **base-URL**, normalt inklusive `/v1`. Den må ikke slutte
med `/chat/completions`. Serverens model-ID skal være præcist det, API'et forventer.
`localhost` betyder den maskine eller container, hvor .NET-applikationen kører.

Eksempel med OpenAI:

```json
{
  "OpenAI": {
    "Url": "https://api.openai.com/v1",
    "ApiKey": "",
    "Model": "gpt-6.2-sol"
  }
}
```

Modelnavnene er alene eksempler. Kontrollér serverens modeller og dine adgange.

Opbevar helst nøglen i user-secrets eller en miljøvariabel – ikke i Git:

```powershell
dotnet user-secrets set "OpenAI:ApiKey" "<din api-nøgle>" --project web/web.csproj
```

Miljøvariabel: `OpenAI__ApiKey`. ChatGPT-abonnement er ikke i sig selv en
OpenAI API-nøgle; de to produkter kan have separat fakturering.

## 3. Registrering i Program.cs

```csharp
using web.Services.OpenAIService;

builder.Services.AddOpenAIService(builder.Configuration);
```

Registreringen sætter options-validering og typed HttpClient med
`IHttpClientFactory` op. Lad DI levere klienten; kald ikke `new OpenAIService`
for hver request. Der bruges en standard konfigurationssektion, og
konfigurationsændringer kræver genstart.

## 4. Brug servicen

```csharp
using web.Services.OpenAIService.Interfaces;

public sealed class MyAiService(IOpenAIService ai)
{
    public Task<string> AskAsync(string question, CancellationToken ct = default)
        => ai.AskAsync(question, "Du er en dansk IT-assistent.", cancellationToken: ct);
}
```

Det er det hele for et almindeligt tekstsvar.

## 5. Funktioner

- Chat, system-/developer-prompts, dialoghistorik, almindelig og streamet tekst.
- Thinking/reasoning effort, temperatur, tokenloft, top-p, stop, penalties, seed.
- Function/tool calling, multimodalt input, JSON og JSON Schema.
- Responses API, events, hent/slet/annullér response, input items.
- Embeddings og tokenstatistik.
- Modeloversigt, modelopslag og forbindelsestest.
- Lyd: tale, transskription, oversættelse, binært output og SSE for tale.
- Billeder: genér, redigér, base64 og SSE.
- Moderation, filer, batch jobs, conversations, vector stores og søgning.
- Fine-tuning wrappers (legacy, markeret Obsolete).
- Generiske JSON-, multipart-, SSE- og binære requests til nye endpoints.

70 offentlige metoder i `IOpenAIService`. Service og modeller kan udvides
uden at ændre transporten.

## 6. Dokumentation

- [Konfiguration og servervalg](Documents/Configuration.md)
- [Kodeeksempler](Documents/Examples.md)
- [API-metoder og endpoints](Documents/Endpoints.md)
- [Fejlhåndtering og drift](Documents/Operations.md)
- [Testvejledning og verifikation](Documents/Test.md)

## 7. Build og tests

Fra denne mappe:

```powershell
dotnet build OpenAIService/OpenAIService.csproj
dotnet run --project Tests/OpenAIService.Tests.csproj
```

Testprojektet bruger en simuleret HttpMessageHandler, så der ikke kræves GPU, API-nøgle
eller netværk. Koden skal stadig bygges og integrationstestes mod din konkrete API.

## Vigtige afgrænsninger

OpenAI-kompatibel betyder ikke, at alle endpoints og parametre er fælles. De fleste
funktioner afhænger af model og server. Fx er stateful Responses, image generation,
moderation og filer ikke nødvendigvis en del af en lokal servers API.
Servicen skjuler ikke HTTP-fejl og skifter ikke automatisk model, provider eller
endpoint. Den udfører heller ikke modelgenererede værktøjskald automatisk.

REST/HTTP og SSE er dækket; Realtime via WebSocket/WebRTC, leverandørspecifikke
login-flows, Ollamas native API, automatisk retry og komplet OpenAPI-schema er
ikke implementeret. Native API'er og avancerede REST endpoints kan tilgås via
de generiske metoder, hvis de bruger den konfigurerede base-URL og auth.
