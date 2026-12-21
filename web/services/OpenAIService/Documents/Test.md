# Test og verifikation

Testprojektet er en standalone konsolapplikation med en lille test runner.
Der bruges ikke xUnit eller andre NuGet-pakker. En mock HttpMessageHandler
simulerer serverens svar.

Kør:

```powershell
dotnet --version
dotnet build OpenAIService/OpenAIService.csproj
dotnet run --project Tests/OpenAIService.Tests.csproj
```

Der skal være installeret .NET 10 SDK. Resultatet viser PASS/FAIL for hver test;
exitcode er 0 ved succes og 1 ved fejl.

Dækningen omfatter requestformat, modelvalg, auth, SSE, tool calling, JSON,
Responses, embeddings, multipart, speech, HTTP-fejl, URL-validering, cancellation
og DI.

## Status ved levering

.NET SDK var ikke installeret i arbejdsområdet. Derfor er C#-koden og testpakken
ikke kompileret eller testkørt her. Pakken har gennemgået statisk gennemgang,
kontrol af interface-signaturer, JSON-syntaks og ZIP-integritet.
Der er ikke udført live-kald til dine AI-servere eller fakturerbare cloud-API'er.

## Anbefalet lokal integrationstest

1. Sæt Url til din Ollama-/OpenAI-kompatible server og Model til korrekt ID.
2. Kald TestConnectionAsync; undersøg default model match.
3. Kald AskAsync.
4. Afprøv StreamTextAsync.
5. Hvis din server har en embeddingmodel, sæt EmbeddingModel og kald EmbedAsync.
6. Afprøv thinking, tools, billeder og lyd enkeltvis på kompatible modeller.
7. Test timeout, parallelle kald og eventuelle rate limits i dit lokale setup.
