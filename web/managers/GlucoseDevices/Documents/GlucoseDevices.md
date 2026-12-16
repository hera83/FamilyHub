# GlucoseDevices (manager)

**Formål:** Sensor (CGM) og indstik (pumpe) for blodsukker-API'ets familiemedlemmer: hvilket udstyr hvert medlem bruger, hvor mange dage det holder, og hvornår det sidst blev skiftet. Skærmen viser ud fra det, hvor lang tid der er tilbage, og om det snart skal skiftes.
**Brug det når:** blodsukker-menuen, forsiden eller pauseskærmen skal vise eller ændre sensor og indstik.
**Brug det ikke til:** medlemmerne og målingerne (det er `GlucoseManager`). Udstyret er familiens egne data i `app.db` og har intet med blodsukker-API'et at gøre.
**Bruger:** `repositories/GlucoseDevices/`. Singleton med `event Action? Changed`. Alle rækker ligger i hukommelsen og læses ved opstart (`LoadAsync`).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `LoadAsync()` | Læser alt udstyr fra `app.db`. Kaldes én gang ved opstart. |
| `GetDevices(Guid memberId)` | Det udstyr, medlemmet bruger, sensor først. Tom, hvis ingen. |
| `GetDevice(Guid memberId, GlucoseDeviceKind kind)` | Medlemmets udstyr af den type, eller `null`. |
| `SetUsedAsync(Guid memberId, GlucoseDeviceKind kind, bool used)` | Slår udstyret til (med typens standard og uden skiftetidspunkt) eller fra. Returnerer det udstyr, der blev slået fra, så skærmen kan fortryde, ellers `null`. |
| `RestoreAsync(GlucoseDeviceDto device)` | Lægger udstyret tilbage, som det var (fortryd). |
| `SetIntervalAsync(Guid memberId, GlucoseDeviceKind kind, int days)` | Hvor mange dage udstyret holder, holdt inden for 1-30. `false`, hvis medlemmet ikke bruger det. |
| `RegisterChangeAsync(Guid memberId, GlucoseDeviceKind kind, DateTimeOffset changedAt)` | Udstyret blev skiftet, så tællingen starter forfra. Op til et kvarter frem regnes som nu, længere frem giver `InFuture`. `NotUsed`, hvis medlemmet ikke bruger udstyret. |
| `RemoveMemberAsync(Guid memberId)` | Glemmer alt medlemmets udstyr. Kaldes, når medlemmet fjernes fra blodsukker-API'et. |

## Regler (`Rules/GlucoseDeviceRules`)
- Typerne i rækkefølge: **Sensor (CGM)** med 10 dage og **Indstik (pumpe)** med 3 dage som standard. Intervallet er hele dage fra 1 til 30.
- Skal skiftes (`DueAt`) = skiftetidspunktet + intervallet. Tiden regnes i timer (udstyrets levetid), så over sommertid flytter klokkeslættet en time.
- Status: `NotRegistered` uden skiftetidspunkt, `Soon` under et døgn tilbage, `Due` når tiden er gået, ellers `Ok`.
- Tekster: `ShortLeftText` ("4 d", "9 t", "35 min", "nu"), `DueText` ("skiftes i morgen kl. 07:00", "skulle have været skiftet i dag kl. 07:00") og `ChangedText` ("skiftet i går kl. 19:30") i husstandens tidszone med i dag, i morgen, i går, ugedagen den kommende uge og ellers datoen.

## Faldgruber
- Medlemmet kendes på sit id i blodsukker-API'et. Et medlem, der fjernes og tilføjes igen, får et nyt id og starter forfra. Fjernes et medlem uden om appen, bliver dets udstyr liggende uden at blive vist.
- Manageren kalder ikke `GlucoseManager`. Skærmen giver medlemmets id med og kalder `RemoveMemberAsync`, når et medlem er fjernet.
- Skiftetidspunkter logges ikke, og intet her sendes til blodsukker-API'et.
