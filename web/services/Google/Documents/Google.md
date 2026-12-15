# Google (service)

**Formål:** Login med en Google-konto (OAuth 2.0 med PKCE) og de få kald til Google Calendar API v3, som kalenderen bruger: kalenderlisten og aftaler (hent, opret, ret, slet).
**Brug det når:** opgaven skal hente fra eller sende til Google.
**Brug det ikke til:** konti, valgte kalendere og den lokale kopi af aftalerne. De ligger i `app.db` (repositories `GoogleAccounts`, `CalendarPreferences` og `CalendarSnapshots`), og `CalendarManager` binder det hele sammen.
**Eksternt system og konfiguration:** Googles egne adresser (`accounts.google.com`, `oauth2.googleapis.com`, `www.googleapis.com/calendar/v3`) står som konstanter i `GoogleSettings` og ændres aldrig. Sektion `Google`: `ClientId` og `ClientSecret` (secret), eller `KeyFile` (stien til den JSON-fil, Google Cloud giver, relativ til appens mappe), og `RequestTimeoutSeconds` (standard 30). Mønster: full. Ingen SDK, kun HTTP og JSON.

Servicen er tilstandsløs. Hver Google-konto har sin egen adgangsnøgle, så den sendes med hvert kald (`accessToken`) og sættes ikke i `GoogleHttpClientFactory`. Igangværende login (state og PKCE) og adgangsnøgler gemmes i `CalendarManager`.

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `IsConfiguredAsync()` | – | Om OAuth-klienten er sat op (`ClientId` og `ClientSecret`, eller en læsbar `KeyFile`). |
| `CreateAuthorizationUrlAsync(AuthorizationUrlRequestDto request)` | `GET accounts.google.com/o/oauth2/v2/auth` | Googles login-side med de smalle scopes (`Scopes`), `access_type=offline`, `prompt=consent select_account` og PKCE-challenge. |
| `ExchangeCodeAsync(ExchangeCodeRequestDto request)` | `POST oauth2.googleapis.com/token` | Bytter engangskoden til tokens og læser `sub` og `email` fra id-tokenet. Mangler refresh token eller id, kastes `InvalidResponse`. |
| `RefreshAccessTokenAsync(string refreshToken)` | `POST oauth2.googleapis.com/token` | Ny adgangsnøgle ud fra kontoens refresh token. |
| `ListCalendarsAsync(string accessToken)` | `GET users/me/calendarList` | Alle kalendere, kontoen kan læse (alle sider). |
| `ListEventsAsync(string accessToken, string calendarId, DateTimeOffset from, DateTimeOffset to)` | `GET calendars/{id}/events` | Aftaler i perioden med gentagelser foldet ud (`singleEvents=true`, alle sider). |
| `InsertEventAsync(string accessToken, string calendarId, InsertEventRequestDto request)` | `POST calendars/{id}/events` | Opretter en aftale med titel og tid. |
| `PatchEventAsync(string accessToken, string calendarId, string eventId, PatchEventRequestDto request)` | `PATCH calendars/{id}/events/{eventId}` | Ændrer kun de felter, der sendes. `Status = "confirmed"` henter en slettet aftale tilbage. |
| `DeleteEventAsync(string accessToken, string calendarId, string eventId)` | `DELETE calendars/{id}/events/{eventId}` | Sletter aftalen (eller denne forekomst). 404 og 410 tæller som udført. |

## Fejl
Alle fejl kastes som `GoogleException` med `StatusCode` (det, appen ville svare med), `Kind` (`GoogleErrorKind`, som kalenderen vælger sin status ud fra) og `UpstreamStatusCode`. Beskederne indeholder aldrig tokens, nøgler eller kalender-id'er (de er ofte e-mailadresser).

| Situation | `Kind` | `StatusCode` |
|---|---|---|
| `ClientId`/`ClientSecret`/`KeyFile` mangler | `NotConfigured` | 500 |
| Token-endpoint svarer `invalid_client` | `ClientRejected` | 502 |
| Token-endpoint svarer andet med 400/401 (fx `invalid_grant`) | `NeedsReconnect` | 502 |
| Calendar API svarer 401 (adgangsnøglen er udløbet før tid) | `AccessTokenRejected` | 502 |
| Calendar API svarer 403 | `Rejected` | 403 |
| Andre fejlsvar | `Rejected` | Googles statuskode |
| Google kan ikke nås | `Unreachable` | 502 |
| Intet svar inden `RequestTimeoutSeconds` | `Timeout` | 504 |
| Svaret kan ikke læses | `InvalidResponse` | 502 |

## Faldgruber
- Login virker kun fra https eller en loopback-adresse (localhost). Google sender ikke tilbage til andre http-adresser.
- `prompt=consent` er nødvendig. Uden den sender Google ingen refresh token, når en konto forbindes igen.
- Er appen i Google Cloud stadig i tilstanden "Testing", udløber refresh tokens efter 7 dage (`invalid_grant`).
- Tider i et svar er i kalenderens egen tidszone. `GoogleEventMapping` i `managers/Calendars/Rules/` omregner til husstandens tidszone.
