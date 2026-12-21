# Brugseksempler

I eksemplerne er `ai` en instans af `IOpenAIService` fra dependency injection.
`ct` er en eksisterende CancellationToken.

```csharp
using web.Services.OpenAIService.Dtos;
using web.Services.OpenAIService.Interfaces;
using web.Services.OpenAIService.Exceptions;
using System.Text.Json;
```

## Enkelt svar

```csharp
var answer = await ai.AskAsync("Forklar dependency injection på dansk.", cancellationToken: ct);
```

## Avanceret chat med historik og model-override

```csharp
var request = new ChatRequest
{
    Model = "my-server-model-id", // null = standardmodellen
    Messages =
    [
        ChatMessage.System("Du er en C#-ekspert."),
        ChatMessage.User("Hvad er scoped services?")
    ],
    Temperature = 0.3,
    MaxTokens = 500 // Eller MaxCompletionTokens, afhængigt af modellen – ikke begge.
};
var response = await ai.ChatAsync(request, ct);
Console.WriteLine(response.Text);
Console.WriteLine(response.Usage?.TotalTokens);
```

Udelad Temperature og MaxTokens ved modeller, der afviser dem.
For lang historik må applikationen selv reducere konteksten eller vælge en større
model. Servicen tæller ikke tokens lokalt og beskærer ikke historikken.

## Streaming

```csharp
await foreach (var text in ai.StreamTextAsync(
    new ChatRequest { Messages = [ChatMessage.User("Skriv en kort historie.")] }, ct))
{
    Console.Write(text);
}
```

Til tool-calls, tokenstatistik, reasoning og finish reason bruges `StreamChatAsync`:
```csharp
await foreach (var chunk in ai.StreamChatAsync(new()
{
    Messages = [ChatMessage.User("Forklar MQTT")],
    StreamOptions = new() { IncludeUsage = true } // hvis serveren understøtter det
}, ct))
{
    foreach (var choice in chunk.Choices)
        Console.Write(choice.Delta?.Text);
    if (chunk.Usage is not null) Console.WriteLine(chunk.Usage.TotalTokens);
}
```

## JSON og DTO

```csharp
var result = await ai.AskJsonAsync<ProductDto>(
    "Returnér JSON med name og price for et eksempelprodukt.", cancellationToken: ct);
// DTO (i en separat fil): public record ProductDto(string Name, decimal Price);
```

Ved JSON Schema bruges et JsonElement, så alle standardens præcise
nøgleord bevares (fx additionalProperties). C#-objekters navne
serialiseres ellers til snake_case:

```csharp
var exactSchema = JsonDocument.Parse("""
    {"type":"object","properties":{"name":{"type":"string"},"price":{"type":"number"}},
     "required":["name","price"],"additionalProperties":false}
    """).RootElement.Clone();
var exact = new JsonSchemaDto { Name = "product", Strict = true, Schema = exactSchema };
var product = await ai.AskJsonAsync<ProductDto>("Skriv et eksempelprodukt.", schema: exact, cancellationToken: ct);
```

Typed JSON er deserialisering, ikke en fuld lokal JSON Schema validator. Validér
resultatets forretningsregler.

## Tool calling

```csharp
var schema = JsonDocument.Parse("""
  {"type":"object","properties":{"city":{"type":"string"}},"required":["city"]}
  """).RootElement.Clone();
var tool = new ToolDefinition
{
    Function = new FunctionDefinition
    {
        Name = "get_temperature",
        Description = "Hent temperatur for en by",
        Parameters = schema
    }
};
var messages = new List<ChatMessage> { ChatMessage.User("Hvad er temperaturen i Aalborg?") };
var result = await ai.ChatAsync(new() { Messages = messages, Tools = [tool], ToolChoice = "auto" }, ct);
var assistant = result.Choices[0].Message!;
messages.Add(assistant);
foreach (var call in assistant.ToolCalls ?? [])
{
    // Eksempel: alle værktøjsnavne og argumenter skal valideres.
    if (call.Function?.Name != "get_temperature" || call.Id == null)
        throw new InvalidOperationException("Ukendt tool.");
    using var args = JsonDocument.Parse(call.Function.Arguments ?? "{}");
    var city = args.RootElement.GetProperty("city").GetString();
    if (city != "Aalborg")
        throw new InvalidOperationException("Uventet by.");
    // Demoresultat – erstat med et godkendt vejrapi, før det bruges rigtigt.
    messages.Add(ChatMessage.Tool(call.Id, "{\"temperature\":12,\"unit\":\"C\",\"demo\":true}"));
}
var final = await ai.ChatAsync(new() { Messages = messages, Tools = [tool], ToolChoice = "none" }, ct);
```

Servicen håndterer wire-formatet, ikke selve tool-execution. Streaming returnerer
tool-call-fragmenter med index; applikationen samler argumenterne og validerer dem.

## Billedforståelse (Vision)

```csharp
var bytes = await File.ReadAllBytesAsync("photo.png", ct);
var dataUrl = "data:image/png;base64," + Convert.ToBase64String(bytes);
var result = await ai.ChatAsync(new()
{
    Messages = [ChatMessage.Vision("Hvad ser du her?", dataUrl)]
}, ct);
```

Kræver en model, der understøtter vision. Data sendes til den konfigurerede server.

## Responses API

```csharp
var response = await ai.CreateResponseAsync(new()
{
    Input = "Forklar TCP på tre linjer",
    Instructions = "Svar på dansk",
    Reasoning = new { effort = "medium" }
}, ct);
Console.WriteLine(response.OutputText);
```

Følgende funktion kræver stateful Responses, som mange lokale servere ikke understøtter:
```csharp
var next = await ai.CreateResponseAsync(new()
{
    Input = "Giv et eksempel.",
    PreviousResponseId = response.Id
}, ct);
```

Til streaming:
```csharp
await foreach (var ev in ai.StreamResponseAsync(new() { Input = "Hej" }, ct))
{
    if (ev.Type == "response.output_text.delta") Console.Write(ev.Delta);
}
```
Kontrollér også terminal events og response status, fx response.completed,
response.incomplete og response.failed.

## Embeddings

```csharp
float[] vector = await ai.EmbedAsync("Tekst til vidensbanken", cancellationToken: ct);
var batch = await ai.CreateEmbeddingsAsync(new()
{
    Input = new[] { "første dokument", "andet dokument" },
    EncodingFormat = "float"
}, ct);
foreach (var entry in batch.Data.OrderBy(x => x.Index))
    Console.WriteLine(entry.GetVector().Length);
```

## Tale og lyd

```csharp
var audio = await ai.GenerateSpeechAsync(new()
{
    Input = "Hej, dette er en test.", Voice = "alloy", ResponseFormat = "mp3"
}, ct);
await File.WriteAllBytesAsync("output.mp3", audio.Data, ct);
```

```csharp
await using var recording = File.OpenRead("meeting.wav");
var text = await ai.TranscribeAsync(new()
{
    File = new ApiFile(recording, "meeting.wav", "audio/wav"),
    Language = "da",
    ResponseFormat = "json"
}, ct);
Console.WriteLine(text.Text);
```

AudioRequest understøtter multipart-felter. Ved SRT eller VTT bruges
`TranscribeRawAsync` og `Encoding.UTF8.GetString(result.Data)`. Til oversættelse
bruges TranslateAudioAsync/TranslateRawAsync; destinationen er bestemt af API'et,
typisk engelsk. Vælg en kompatibel model og stemme. OpenAI har annonceret
udfasning af de klassiske Speech API-modeller i januar 2027; Realtime er ikke en
del af denne HTTP-klient.

## Generér og redigér billede

```csharp
var image = await ai.GenerateImagesAsync(new() { Prompt = "En grøn skov", Size = "1024x1024" }, ct);
if (image.Data[0].B64Json != null)
    await File.WriteAllBytesAsync("image.png", image.Data[0].GetBytes(), ct);
else
    Console.WriteLine(image.Data[0].Url);
```

```csharp
await using var file = File.OpenRead("input.png");
var edited = await ai.EditImagesAsync(new()
{
    Prompt = "Gør baggrunden lysere",
    Images = [new ApiFile(file, "input.png", "image/png")]
}, ct);
```

## Kontrol af forbindelse

```csharp
var check = await ai.TestConnectionAsync(ct);
Console.WriteLine($"Success={check.Success}, Models={check.ModelCount}, Found={check.DefaultModelFound}");
```

Dette tester models-endpointet; det er ikke en inferenstest.

## Filer og batch

```csharp
await using var input = File.OpenRead("requests.jsonl");
var fileInfo = await ai.UploadFileAsync(new(input, "requests.jsonl", "application/jsonl"), "batch", ct);
var job = await ai.CreateBatchAsync(new() { InputFileId = fileInfo.Id }, ct);
var status = await ai.GetBatchAsync(job.Id, ct);
if (status.OutputFileId != null)
{
    await using var target = File.Create("results.jsonl");
    await ai.CopyFileToAsync(status.OutputFileId, target, ct);
}
```

Batchfilens enkelte linjer skal selv indeholde model og body efter serverens regler.

## Vector store (server-side RAG)

```csharp
var store = await ai.CreateVectorStoreAsync(new() { Name = "Manualer" }, ct);
// Upload en understøttet fil først; tilknyt file-ID og vent på indeksering.
var hits = await ai.SearchVectorStoreAsync(store.Id, new() { Query = "Hvordan nulstilles adgangskoden?" }, ct);
foreach (var hit in hits.Data) Console.WriteLine($"{hit.Filename}: {hit.Score}");
```

## Generiske requests og vendor extensions

Nye REST endpoints kan kaldes uden en ændring i serviceklassen:

```csharp
var raw = await ai.SendAsync<JsonElement>(HttpMethod.Get, "models", cancellationToken: ct);
var payload = new { model = "model-id", input = "demo" };
var custom = await ai.SendAsync<JsonElement>(HttpMethod.Post, "responses", payload, ct);
```

Generiske endpoints indsættes relativt til Url, uden indledende skråstreg.
Modellen indsættes kun automatisk i de typede request wrappers.

```csharp
var request = new ChatRequest
{
    Messages = [ChatMessage.User("Hej")],
    AdditionalProperties = new()
    {
        ["my_vendor_option"] = OpenAIJson.Element(123)
    }
};
```

Navne i AdditionalProperties skrives ordret. Undgå duplikater af typede felter
som model, messages og stream. Modellen/serveren afgør, om parameteren findes.
