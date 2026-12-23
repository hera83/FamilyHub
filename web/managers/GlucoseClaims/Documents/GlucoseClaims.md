# GlucoseClaims (manager)

**Formål:** Reklamation over sensorer, der ikke holder deres dage. Indtil videre familiemedlemmets oplysninger til reklamationsblanketten (pumpebrugerens navn, eventuelt værge, e-mail, telefon, adresse, postnummer, by, serienummeret på Tandem-insulinpumpen og klinikken), som skrives én gang på **Dexcom-indstillinger**. Selve reklamationen kommer i en senere plan.
**Brug det når:** blodsukker-menuen skal vise eller gemme et medlems oplysninger til reklamation.
**Brug det ikke til:** sensorens oplysninger fra æsken og skiftene (det er `GlucoseDeviceManager`) eller medlemmerne og målingerne (`GlucoseManager`).
**Bruger:** `repositories/GlucoseClaimProfiles/`. Singleton med `event Action? Changed`. Alle rækker ligger i hukommelsen og læses ved opstart (`LoadAsync`).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `LoadAsync()` | Læser alle medlemmers oplysninger fra `app.db`. Kaldes én gang ved opstart. |
| `GetProfile(Guid memberId)` | Medlemmets oplysninger, eller `null`, hvis der ikke er gemt nogen. |
| `SaveProfileAsync(Guid memberId, GlucoseClaimProfileDto profile)` | Gemmer medlemmets oplysninger renset med `ClaimProfileRules.Clean` for `memberId` (dto'ens `MemberId` bruges ikke). Er et udfyldt felt ugyldigt (e-mail, telefon eller postnummer), gives `Invalid`, og intet gemmes. Er alle felter tomme, slettes medlemmets oplysninger. `Changed` kun, når noget er ændret. |
| `RemoveMemberAsync(Guid memberId)` | Glemmer medlemmets oplysninger. Kaldes, når medlemmet fjernes fra blodsukker-API'et. |

## Regler (`Rules/ClaimProfileRules`)
- Felterne (`ClaimProfileField`) i blankettens rækkefølge med blankettens navne (`Label`): **Pumpebrugerens navn**, **Eventuelt værge**, **E-mail**, **Telefon**, **Adresse**, **Postnr.**, **By**, **Serienummer Tandem insulinpumpe** og **Klinik**. `MissingName` er navnet i en sætning (»e-mail«, »postnummer«, »pumpens serienummer«), og `MaxInputLength` er, hvor langt det skrevne må være.
- Alle felter er valgfri at gemme. En reklamation skal bruge alle undtagen **Eventuelt værge** (`Required`, `Missing`).
- Rensning (`Clean`): tekst trimmes med ét mellemrum mellem ordene, og et tomt felt er `null`. **Telefon** gemmes i blankettens format med `00` og landekoden (`CleanPhone`): mellemrum, bindestreger, punktummer, skråstreger og parenteser fjernes, `+` bliver til `00`, 8 cifre får `0045` foran, og 10 cifre, der starter med `45`, får `00` foran. **Postnr.** gemmes som 4 cifre uden `DK-` (`CleanPostalCode`). **Serienummer** gemmes med store bogstaver.
- Fejl (`Error`, vises under feltet): **E-mail** skal have ét `@`, intet mellemrum og et punktum i domænet (`EmailError`). **Telefon** skal være `0045` og 8 cifre eller `00` og 6-15 cifre for et andet land (`PhoneError`). **Postnr.** skal være 4 cifre (`PostalCodeError`). Et tomt felt er aldrig en fejl.
- Status (`StatusText`) under medlemmets navn: »Oplysningerne til reklamation er ikke udfyldt.«, »Mangler e-mail og telefon til reklamation.« (et eller to felter), »Mangler 5 af 8 oplysninger til reklamation.« (flere) og »Oplysningerne til reklamation er udfyldt.«.

## Faldgruber
- Medlemmet kendes på sit id i blodsukker-API'et. Et medlem, der fjernes og tilføjes igen, får et nyt id og starter forfra.
- Manageren kalder ikke `GlucoseManager`. Skærmen kalder `RemoveMemberAsync`, når et medlem er fjernet (efter `IGlucoseManager.RemoveMemberAsync` og `IGlucoseDeviceManager.RemoveMemberAsync`).
- Persondata: oplysningerne logges aldrig og sendes ikke til blodsukker-API'et.
