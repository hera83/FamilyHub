# Fejlhåndtering og drift

## HTTP-status

Servicen kaster OpenAIApiException ved alle HTTP-statusser uden for 2xx.
Exception har StatusCode, Endpoint, RequestId, ErrorCode, RetryAfter og ErrorBody.

```csharp
try
{
    var answer = await ai.AskAsync("Hej", cancellationToken: ct);
}
catch (OpenAIApiException ex) when (ex.IsRateLimited)
{
    // Brug en kontrolleret retry-policy i den kaldende applikation.
    // RetryAfter kan være null.
    logger.LogWarning("Rate limit. Request id: {Id}. Retry after: {Delay}",
        ex.RequestId, ex.RetryAfter);
}
catch (OpenAIApiException ex)
{
    logger.LogWarning("API {Route}: {Status}, RequestId={Id}",
        ex.Endpoint, ex.StatusCode, ex.RequestId);
}
catch (OperationCanceledException) when (!ct.IsCancellationRequested)
{
    // Service-deadline eller connect timeout.
    logger.LogWarning("AI-kaldet overskred timeout.");
}
```

| Status | Typisk årsag |
| --- | --- |
| 400 / 422 | Parameter eller model accepteres ikke, eller input er ugyldigt. |
| 401 | Manglende/ugyldig auth. |
| 403 | Begrænset adgang til model eller funktion. |
| 404 | Forkert URL, model, ressource-ID eller ikke-implementeret endpoint. |
| 405 | HTTP-metode ikke understøttet. |
| 429 | Rate limit eller kvote. Undersøg ErrorCode og retry-after. |
| 500–599 | Fejl eller midlertidigt problem hos serveren. |

404 er ikke altid en capabilities-fejl. Der anvendes ingen automatisk retry eller
fallback fordi POST kan koste penge eller have sideeffekter. Indfør eventuel
retry centralt og kun hvor semantikken er sikker. 429 kan skyldes permanent kvote.

Ugyldigt JSON eller forkert streamingformat giver OpenAIProtocolException.
Ved transportproblemer kan HttpRequestException eller OperationCanceledException
forekomme. Ved streamfejl kan allerede leverede delresultater være ufuldstændige.
Kontrollér finish_reason eller responses terminal event for at bekræfte afslutning;
generisk SSE tolererer EOF uden [DONE] for lokale implementationer.

## Timeouts og load

TimeoutSeconds gælder hele kaldet inkl. læsning af response/SSE, ikke kun headers.
Streamens cancellation token er knyttet til denne deadline. Ved lokale GPU'er kan
du fx starte med 600 sekunder. For parallelle kald skal din scheduler styre
GPU-job, VRAM og kø (HttpClient connection count er ikke en GPU-scheduler).

Servicen har typed HttpClient med pooling via HttpClientFactory; undgå at holde
en typed client i en singleton for evigt. Config læses ved opstart. Der anvendes
ingen automatisk modeludvælgelse efter context window.

## Sikkerhed

- Sæt API-nøglen i user-secrets, miljøvariabler eller en secret manager.
- Brug HTTPS til credentials og følsomme data.
- API URL skal konfigureres af en betroet administrator. Giv ikke slutbrugere
  fri adgang til URL, Headers, QueryParameters eller generiske endpoints.
- Relative request-stier er scoped til konfigureret origin/præfiks; redirects
  er slået fra via DI-registreringen. Hvis du selv konstruerer HttpClient, skal
  du sikre at dens handler ikke følger redirects.
- Servicen logger metode, route, HTTP-status og tid til response headers på
  debug-niveau; ikke prompten, auth eller body. Undgå følsomme oplysninger
  i routens sti. Undgå at logge ErrorBody og modelresultater i produktion.
- TLS-certifikater valideres normalt; vi slår ikke certifikatvalidering fra.
- Begræns filstørrelser, promptstørrelser og parallelle kald i applikationen.
- Byte[]-funktioner buffer hele resultatet; brug CopySpeechToAsync,
  CopyFileToAsync eller CopyBinaryToAsync ved større binære outputs.
- Uploads læses fra ApiFile.Content's nuværende position. Servicen holder
  callerens stream åben; caller skal dispose den efter await. De generiske
  multipart-metoder overtager ejerskabet af HttpContent-formularen.
- Tool-call output er ikke betroet kode. Validér navne og argumenter,
  samt brug adgangskontrol og en maksimal længde på tool-loopet.
- Aktivér ikke provider-side lagring uden at vurdere datahåndtering og retention.
  Store feltet er ikke sat som standard for maksimal kompatibilitet;
  leverandørens egen standard kan derfor gælde.

## Kompatibilitet

OpenAI-standardens modelparametre og endpoints er ikke en garanti for
kompatibilitet. Prøv først GetModelsAsync og AskAsync. Test derefter avancerede
funktioner enkeltvis mod den konkrete server.

SSE er tekstbaserede server-sent events. Der understøttes ikke native NDJSON,
WebSocket, WebRTC, vendor OAuth eller dobbeltrettet realtidslyd.

## Officielle referencer

- OpenAI API: https://developers.openai.com/api/reference/
- Chat: https://developers.openai.com/api/reference/resources/chat/subresources/completions/methods/create
- Responses guide: https://developers.openai.com/api/docs/guides/migrate-to-responses
- Ollama OpenAI compatibility: https://docs.ollama.com/api/openai-compatibility
- llama.cpp HTTP server: https://github.com/ggml-org/llama.cpp/blob/master/tools/server/README.md
- LM Studio: https://lmstudio.ai/docs/developer/openai-compat
- vLLM: https://docs.vllm.ai/en/latest/serving/openai_compatible_server/
- OpenAI speech: https://developers.openai.com/api/reference/resources/audio/subresources/speech/methods/create
- OpenAI fine-tuning (legacy shutdown): https://developers.openai.com/api/reference/typescript/resources/fine_tuning/subresources/jobs/methods/cancel

Referencer kontrolleret under udarbejdelse 21. december 2026.
