# Konfiguration

Minimum: Url, Model og eventuelt ApiKey. Standardsektion: OpenAI.

| Felt | Standard | Beskrivelse |
| --- | --- | --- |
| Url | påkrævet | Absolut HTTP(S)-base-URL inklusive API-version/stipræfiks. |
| ApiKey | tom | Ingen auth-header ved tom nøgle. |
| Model | påkrævet | Standardmodel. Vælg et ID fra serverens /models. |
| EmbeddingModel | tom | Valgfri specialmodel til embeddings. |
| SpeechModel | tom | Valgfri speech/TTS-model. |
| TranscriptionModel | tom | Valgfri STT-model. |
| TranslationModel | tom | Oversættelsesmodel; falder tilbage til TranscriptionModel hvis null, derefter Model. |
| ImageModel | tom | Billedmodel. |
| ModerationModel | tom | Moderationsmodel. |
| ApiKeyHeader | Authorization | Skift fx til x-api-key eller api-key. |
| ApiKeyPrefix | Bearer | Sæt "" for rå API-nøgle. |
| Headers | {} | Faste ekstra request-headers, fx OpenAI-Project. |
| QueryParameters | {} | Faste URL-parametre, fx api-version, hvis krævet. Ingen hemmeligheder her. |
| TimeoutSeconds | 300 | Deadline for hele HTTP-kaldet inkl. læsning af stream. |
| ConnectTimeoutSeconds | 15 | TCP-forbindelses-timeout. |
| MaxConnectionsPerServer | 16 | Grænse for samtidige TCP-forbindelser, ikke GPU-job. |
| AllowInsecureHttpWithApiKey | false | Skal vælges aktivt ved auth på ukrypteret HTTP; bør undgås. |
| MaximumErrorBodyCharacters | 16384 | Maks. antal tegn i API-fejlens ErrorBody. |

Prioritet for specialfunktioner: Model på request > relevant specialmodel >
OpenAI:Model. Brug samme base-URL og nøgle for alle kald i denne service.
Har du adskilte speech- og chatservere, skal du have separate instanser/clients
med hver deres konfiguration; det er ikke automatisk multi-provider routing.

## Servereksempler

| Server | Eksempel på Url | ApiKey |
| --- | --- | --- |
| OpenAI | https://api.openai.com/v1 | Din OpenAI API-nøgle |
| Ollama (lokal) | http://localhost:11434/v1 | Tom ved lokal standardopsætning |
| Ollama Cloud | https://ollama.com/v1 | Din Ollama Cloud-nøgle |
| llama.cpp | http://localhost:8080/v1 | Tom eller serverens nøgle |
| LM Studio | http://localhost:1234/v1 | Tom eller serverens nøgle |
| vLLM | http://localhost:8000/v1 | Serverens nøgle hvis aktiveret |
| LiteLLM proxy | http://localhost:4000/v1 | Proxyens nøgle hvis aktiveret |
| OpenRouter | https://openrouter.ai/api/v1 | Din OpenRouter API-nøgle |

Porte er almindelige eksempler og kan være ændret lokalt. Brug serverens fulde
base-URL, og brug HTTPS ved en API-nøgle. LiteLLM, OpenRouter og andre gateways
kan eksponere en egen delmængde af API'et. Azure OpenAI-varianter kan kræve
deployment-præfiks og en anden auth-header eller token; de er ikke live-testet.

## Thinking (reasoning)

Sæt fx på den enkelte ChatRequest:

```csharp
ReasoningEffort = "high"
```

Eller "low", "medium" mv., når modellen understøtter værdien. Servicen lader
feltet være null som standard og sender derfor ingen thinking-indstilling, hvis du
ikke beder om det. Serverens native thinking-felter er ikke ens. Brug
AdditionalProperties for ekstra OpenAI-kompatible felter, og kontrollér serverens
dokumentation. Til Responses API er feltet `Reasoning = new { effort = "high" }`.

## Specialmodel-eksempel

```json
{
  "OpenAI": {
    "Url": "http://ai-server:11434/v1",
    "ApiKey": "",
    "Model": "gemma4:12b",
    "EmbeddingModel": "nomic-embed-text",
    "TimeoutSeconds": 600
  }
}
```

Bemærk: modelnavne er kun eksempler; kontrollér hvad der rent faktisk er installeret.
