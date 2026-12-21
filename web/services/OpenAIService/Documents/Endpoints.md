# Endpoints og metoder

Alle paths nedenfor er relative til `OpenAI:Url`, som normalt slutter med /v1.
HTTP-metoderne følger API-formatet. Leverandører kan implementere en delmængde.
Metoder er async og accepterer CancellationToken.

| Gruppe | HTTP / endpoint | Service-metoder |
| --- | --- | --- |
| Chat | POST chat/completions | AskAsync, AskJsonAsync, ChatAsync, StreamChatAsync, StreamTextAsync |
| Text completion | POST completions | CompleteAsync, StreamCompletionAsync |
| Responses | POST responses | CreateResponseAsync, StreamResponseAsync |
| Responses | GET responses/{id} | GetResponseAsync |
| Responses | DELETE responses/{id} | DeleteResponseAsync |
| Responses | POST responses/{id}/cancel | CancelResponseAsync |
| Responses | GET responses/{id}/input_items | GetResponseInputItemsAsync |
| Embeddings | POST embeddings | CreateEmbeddingsAsync, EmbedAsync |
| Models | GET models | GetModelsAsync, TestConnectionAsync |
| Models | GET models/{id} | GetModelAsync |
| Models | DELETE models/{id} | DeleteModelAsync |
| Lyd | POST audio/speech | GenerateSpeechAsync, CopySpeechToAsync, StreamSpeechEventsAsync |
| Lyd | POST audio/transcriptions | TranscribeAsync, TranscribeRawAsync |
| Lyd | POST audio/translations | TranslateAudioAsync, TranslateRawAsync |
| Billeder | POST images/generations | GenerateImagesAsync, StreamImagesAsync |
| Billeder | POST images/edits | EditImagesAsync |
| Moderation | POST moderations | ModerateAsync |
| Filer | POST files | UploadFileAsync |
| Filer | GET files | GetFilesAsync |
| Filer | GET files/{id} | GetFileAsync |
| Filer | GET files/{id}/content | DownloadFileAsync, CopyFileToAsync |
| Filer | DELETE files/{id} | DeleteFileAsync |
| Batch | POST batches | CreateBatchAsync |
| Batch | GET batches | GetBatchesAsync |
| Batch | GET batches/{id} | GetBatchAsync |
| Batch | POST batches/{id}/cancel | CancelBatchAsync |
| Conversations | POST conversations | CreateConversationAsync |
| Conversations | GET conversations/{id} | GetConversationAsync |
| Conversations | POST conversations/{id} | UpdateConversationAsync |
| Conversations | DELETE conversations/{id} | DeleteConversationAsync |
| Conversations | POST conversations/{id}/items | CreateConversationItemsAsync |
| Conversations | GET conversations/{id}/items | GetConversationItemsAsync |
| Conversations | GET conversations/{id}/items/{item_id} | GetConversationItemAsync |
| Conversations | DELETE conversations/{id}/items/{item_id} | DeleteConversationItemAsync |
| Vector store | POST vector_stores | CreateVectorStoreAsync |
| Vector store | GET vector_stores | GetVectorStoresAsync |
| Vector store | GET vector_stores/{id} | GetVectorStoreAsync |
| Vector store | POST vector_stores/{id} | UpdateVectorStoreAsync |
| Vector store | DELETE vector_stores/{id} | DeleteVectorStoreAsync |
| Vector store | POST vector_stores/{id}/search | SearchVectorStoreAsync |
| Vector store | POST vector_stores/{id}/files | AddVectorStoreFileAsync |
| Vector store | GET vector_stores/{id}/files | GetVectorStoreFilesAsync |
| Vector store | GET vector_stores/{id}/files/{file_id} | GetVectorStoreFileAsync |
| Vector store | DELETE vector_stores/{id}/files/{file_id} | DeleteVectorStoreFileAsync |
| Fine-tuning (legacy) | POST fine_tuning/jobs | CreateFineTuningJobAsync |
| Fine-tuning (legacy) | GET fine_tuning/jobs | GetFineTuningJobsAsync |
| Fine-tuning (legacy) | GET fine_tuning/jobs/{id} | GetFineTuningJobAsync |
| Fine-tuning (legacy) | POST fine_tuning/jobs/{id}/cancel | CancelFineTuningJobAsync |
| Fine-tuning (legacy) | GET fine_tuning/jobs/{id}/events | GetFineTuningEventsAsync |
| Fine-tuning (legacy) | GET fine_tuning/jobs/{id}/checkpoints | GetFineTuningCheckpointsAsync |
| Generisk | Valgfri metode + endpoint | SendAsync<T>, SendBinaryAsync, CopyBinaryToAsync |
| Generisk multipart | POST valgfrit endpoint | SendMultipartAsync<T>, SendMultipartBinaryAsync |
| Generisk streaming | POST valgfrit JSON SSE-endpoint | StreamAsync |

De 6 fine-tuning-metoder er markeret Obsolete, fordi OpenAI har annonceret
shutdown i december 2026. De findes alene til legacy/gateways, der stadig
implementerer denne kontrakt. De skal ikke antages at fungere på OpenAI.

Brug generisk JSON for funktioner, der ikke har egen typed wrapper, og JsonElement
til felter/API'er hvis struktur varierer. Det er ikke en fuld implementation
af alle OpenAI's API'er.

## DTO-struktur

- CommonDtos: fælles usage, lister, model, binær data og SSE-events.
- ChatDtos: chat, content parts, function/tool calls, response format.
- ResponsesDtos: Responses requests, output items og events.
- MediaDtos: embeddings, billede, audio og moderation.
- ManagementDtos: fil, batch, conversation, vector store, fine-tuning.

Unknown provider fields beholdes i AdditionalProperties på typed DTO'er.
