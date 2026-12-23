# GlucoseClaims (manager)

**Formål:** Reklamation over sensorer, der ikke holder deres dage. Familiemedlemmets oplysninger til reklamationsblanketten (pumpebrugerens navn, eventuelt værge, e-mail, telefon, adresse, postnummer, by, serienummeret på Tandem-insulinpumpen og klinikken), som skrives én gang på **Dexcom-indstillinger**, og familiens reklamationer: oprettet ved **Skiftet**, rettet, fjernet og fortrudt, og en kø, som `GlucoseClaimWorker` tager én ad gangen, så Rubin Medicals blanket udfyldes i baggrunden. Blanketten **sendes aldrig**: en reklamation ender som »Udfyldt, ikke sendt« med de felter, blanketten ville sende, og den udfyldte blanket som PDF (step 82).
**Brug det når:** blodsukker-menuen skal vise eller gemme et medlems oplysninger til reklamation eller en reklamation, eller jobbet skal udfylde den næste.
**Brug det ikke til:** sensorens oplysninger fra æsken og skiftene (det er `GlucoseDeviceManager`) eller medlemmerne og målingerne (`GlucoseManager`).
**Bruger:** `repositories/GlucoseClaimProfiles/`, `repositories/GlucoseClaims/`, `repositories/GlucoseClaimFiles/`, `repositories/GlucoseDevices/` (kun `GetLatestChangeAsync`) og `services/ClaimForm/` (`FillAsync`). Singleton med `event Action? Changed`. Alle rækker (også filernes, uden deres indhold) ligger i hukommelsen og læses ved opstart (`LoadAsync`).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `LoadAsync()` | Læser alle oplysninger, reklamationer og filer fra `app.db`. En reklamation, der var ved at blive udfyldt, da appen stoppede, kommer i køen igen. Filerne ryddes op: ingen fil uden reklamation, ingen række uden fil og en udfyldt blanket kun på en reklamation, der er udfyldt (`RemoveStrayAsync` og `DeleteForClaimsAsync`). Kaldes én gang ved opstart og vækker jobbet. |
| `GetProfile(Guid memberId)` | Medlemmets oplysninger, eller `null`, hvis der ikke er gemt nogen. |
| `IsProfileReady(Guid memberId)` | Medlemmets oplysninger har alt, en reklamation skal bruge, uden fejl (`ClaimProfileRules.IsReady`). |
| `SaveProfileAsync(Guid memberId, GlucoseClaimProfileDto profile)` | Gemmer medlemmets oplysninger renset med `ClaimProfileRules.Clean` for `memberId` (dto'ens `MemberId` bruges ikke). Er et udfyldt felt ugyldigt (e-mail, telefon, postnummer eller serienummer), gives `Invalid`, og intet gemmes. Er alle felter tomme, slettes medlemmets oplysninger. `Changed` kun, når noget er ændret. Bliver oplysningerne klar, og venter medlemmets reklamationer, vækkes jobbet. |
| `GetClaims(Guid memberId)` | Medlemmets reklamationer, nyeste først. |
| `GetClaim(Guid id)` | Én reklamation, eller `null`. |
| `FindClaimForChange(Guid changeId)` | Den seneste reklamation over sensoren fra det skift, eller `null`, så **Skiftet** kan vise en reklamation, der allerede er lavet. |
| `GetFiles(Guid claimId)` | Reklamationens filer (den udfyldte blanket som PDF), ældste først. Tom, når den ingen har. |
| `GetFile(Guid id)` | Én fil, eller `null`. |
| `PrepareAsync(GlucoseDeviceDto sensor)` | En ny reklamations start ud fra sensoren i brug: det seneste skift (`ChangeId`) med oplysningerne fra æsken, isætningsdatoen (skiftets dag i husstandens tid, eller sensorens `ChangedAt` for et skift fra før step 71) og i dag som dagen, den fejlede. Gemmer intet. |
| `CreateClaimAsync(Guid memberId, Guid? changeId, GlucoseClaimDetailsDto details)` | Gemmer en ny reklamation renset (`SensorClaimRules.Clean`) i køen og vækker jobbet. `Invalid`, når et felt har en fejl (`SensorClaimRules.Errors`). |
| `UpdateClaimAsync(Guid id, GlucoseClaimDetailsDto details)` | Retter svarene. Er de ændret, kommer reklamationen i køen igen (også en, der var udfyldt), den udfyldte blanket med de gamle svar slettes, og jobbet vækkes. Er de ikke ændret, skrives intet. `Invalid` eller `NotFound`. |
| `RetryAsync(Guid id)` | En reklamation, der ikke kunne udfyldes, eller som venter på et nyt forsøg, prøves igen med det samme. Også **Udfyld igen** på en udfyldt reklamation uden sin PDF (`ClaimFileRules.IsMissingFilledForm`: udfyldt før step 82, eller PDF'en er væk). `false` for en reklamation, der er udfyldt med sin PDF eller allerede i køen. |
| `RemoveClaimAsync(Guid id)` | Fjerner reklamationen og returnerer den til **Fortryd**, eller `null`. Filerne bliver i 10 minutter (`ClaimFileRules.KeptAfterRemoval`, kun i hukommelsen), så **Fortryd** får dem med. |
| `RestoreClaimAsync(GlucoseClaimDto claim)` | Sætter en fjernet reklamation tilbage med samme id og tidspunkt og med dens filer, hvis de ikke er slettet endnu. En, der blev fjernet, mens den blev udfyldt, kommer i køen. |
| `RemoveMemberAsync(Guid memberId)` | Glemmer medlemmets oplysninger og reklamationer og sletter deres filer med det samme, også fra reklamationer, der lige er fjernet. Kaldes, når medlemmet fjernes fra blodsukker-API'et. |
| `CleanUpAsync()` | Sletter filerne fra reklamationer, der blev fjernet for mere end 10 minutter siden og ikke er fortrudt. `GlucoseClaimWorker` kalder den i hver runde (mindst hvert minut). |
| `WaitForClaimsAsync()` | Venter, til der er noget for jobbet: en ny, rettet, prøvet igen eller fortrudt reklamation, oplysninger, der er blevet klar, eller opstart. Flere på én gang er én opvågning. |
| `ProcessNextAsync()` | Tager den ældste reklamation i køen, som skal prøves nu, og hvis medlems oplysninger er klar, markerer den som under udfyldning, udfylder blanketten uden for låsen og gemmer udfaldet. `false`, når der ikke var nogen. Er reklamationen rettet eller fjernet imens, gemmes udfaldet ikke. |

## Udfald af en udfyldning
- Blanketten er udfyldt: PDF'en gemmes med reklamationen (`GlucoseClaimFiles`, `FilledForm`, navnet »Udfyldt blanket <dag>.pdf« fra `ClaimFileRules.FilledFormName`, den erstatter en tidligere), og så `Filled` med tidspunktet og felterne, blanketten ville sende (label og værdi). En udfyldt reklamation har derfor altid sin PDF. Kan PDF'en ikke gemmes: `Failed` med `NotSaved` (»Blanketten blev udfyldt, men den kunne ikke gemmes som PDF. Prøv igen.«). Intet sendes.
- Blanketten kunne ikke nås, svarede ikke i tide, eller browseren mangler (`SensorClaimRules.IsTemporary`): i køen igen om 30 minutter (`RetryAfter`), højst 5 forsøg i træk (`MaxAttempts`), så `Failed`.
- Blanketten godtog ikke en værdi, er ændret, eller er ikke sat op (`ClaimForm:Url` tom): `Failed` med det samme med problemet og blankettens tekst (feltets navn, aldrig værdien). **Prøv igen** (`RetryAsync`) starter forfra.
- En uventet fejl: `Failed` med `Unexpected`. Kun exception-typen logges, aldrig beskeden.

## Regler
`Rules/ClaimProfileRules` (oplysningerne):
- Felterne (`ClaimProfileField`) i blankettens rækkefølge med blankettens navne (`Label`): **Pumpebrugerens navn**, **Eventuelt værge**, **E-mail**, **Telefon**, **Adresse**, **Postnr.**, **By**, **Serienummer Tandem insulinpumpe** og **Klinik**. `MissingName` er navnet i en sætning (»e-mail«, »postnummer«, »pumpens serienummer«), og `MaxInputLength` er, hvor langt det skrevne må være.
- Alle felter er valgfri at gemme. En reklamation skal bruge alle undtagen **Eventuelt værge** (`Required`, `Missing`, `IsReady`). Et udfyldt felt med en fejl tæller som manglende (fx et udenlandsk telefonnummer, der er gemt før step 78).
- Rensning (`Clean`): tekst trimmes med ét mellemrum mellem ordene, og et tomt felt er `null`. **Telefon** gemmes i blankettens format med `00` og landekoden (`CleanPhone`): mellemrum, bindestreger, punktummer, skråstreger og parenteser fjernes, `+` bliver til `00`, 8 cifre får `0045` foran, og 10 cifre, der starter med `45`, får `00` foran. **Postnr.** gemmes som 4 cifre uden `DK-` (`CleanPostalCode`). **Serienummer** gemmes uden mellemrum og bindestreger (`CleanSerialNumber`).
- Fejl (`Error`, vises under feltet): **E-mail** skal have ét `@`, intet mellemrum og et punktum i domænet (`EmailError`). **Telefon** skal være et dansk nummer, `0045` og 8 cifre (`PhoneError`), som blankettens felt. **Postnr.** skal være 4 cifre (`PostalCodeError`). **Serienummer** må kun have cifre og skal have mindst 6 (`SerialNumberDigitsError`, `SerialNumberLengthError`), som blankettens talfelt. Et tomt felt er aldrig en fejl.
- Status (`StatusText`) under medlemmets navn: »Oplysningerne til reklamation er ikke udfyldt.«, »Mangler e-mail og telefon til reklamation.« (et eller to felter), »Mangler 5 af 8 oplysninger til reklamation.« (flere) og »Oplysningerne til reklamation er udfyldt.«.

`Rules/SensorClaimRules` (reklamationen):
- **Skiftet** tilbyder en reklamation (`CanClaim`), når udstyret er en sensor med et registreret skift og mere end 12 timer tilbage (`ClaimWindow`). Et indstik reklameres ikke.
- Fejlene (`Issues`, `SensorClaimIssue`) i blankettens rækkefølge med blankettens tekster uden »(G7)« (`Label`), og spørgsmålene, blanketten viser for hver (`Questions`, blankettens egne betingelser): klisteret løsnede sig: **Brugte du Dexcom Overpatch?** og **Rengjorde du indstiksstedet …?**. Stoppede med at vise værdier: fejlmeddelelsen i pumpen, rengjort og hvor længe der manglede værdier. Sensorfejl 11: hvornår (under opvarmningen eller midt i sessionen) og rengjort. Fejlagtige værdier: kalibreret, eksempler (CGM + BG) og rengjort. Anden fejl: **Beskrivelse**. Sad fast i applikatoren og kunne ikke parres har ingen.
- **Placering** er fri tekst med forslagene **Arm venstre side**, **Arm højre side**, **Mave venstre side** og **Mave højre side** (`PlacementSuggestions`).
- Rensning (`Clean`): tekst trimmet med ét mellemrum, REF med store bogstaver, LOT uden mellemrum, og svar på spørgsmål, fejlen ikke har, fjernes (blanketten skjuler dem).
- Fejl (`Errors`, i den rækkefølge **Reklamér** viser felterne): placering og fejl skal vælges, hvert spørgsmål skal besvares, LOT skal have 7-10 cifre (`LotError`, som blanketten), holdbarhed og isætningsdato skal udfyldes, ingen dato efter i dag, sensoren kan ikke fejle før den blev sat i, og der skal reklameres senest 3 måneder efter, at den fejlede (`TooLateError`, blankettens regel). Tekst højst 200 tegn, beskrivelsen 400. REF og fremstillingsdatoen er ikke nødvendige.
- Hvor reklamationen er (`Progress`, `StatusText`): »Venter på oplysningerne til reklamation«, »Udfyldes snart«, »Prøver igen i dag kl. 14:30«, »Udfyldes nu«, »Udfyldt, ikke sendt« og »Kunne ikke udfyldes«. Problemet på dansk (`ProblemText`).

`Rules/ClaimFileRules` (filerne, step 82): `PdfContentType`, `KeptAfterRemoval` (10 minutter), `FilledFormName` (dagen i husstandens tid) og `IsMissingFilledForm`.

`Rules/SensorClaimMapping`: oplysningerne og reklamationen til blankettens `FillRequestDto`, blankettens problemer til reklamationens og felterne, den ville sende.

## Faldgruber
- Medlemmet kendes på sit id i blodsukker-API'et. Et medlem, der fjernes og tilføjes igen, får et nyt id og starter forfra.
- Manageren kalder ikke `GlucoseManager` eller `GlucoseDeviceManager`. Skærmen kalder `RemoveMemberAsync`, når et medlem er fjernet (efter `IGlucoseManager.RemoveMemberAsync` og `IGlucoseDeviceManager.RemoveMemberAsync`), og giver sensoren med til `PrepareAsync`.
- Blanketten sendes aldrig. `ClaimFormService` trykker aldrig på **Næste** og afbryder alt andet end at hente.
- Køen ligger i `app.db` (status `Queued` og `NextAttemptAt`), så den overlever en genstart. Én reklamation udfyldes ad gangen (ca. 4 sekunder).
- Filerne slettes altid af manageren: tabellen har ingen fremmednøgle. De fjernede reklamationers filer ventes kun på i hukommelsen, så en genstart sletter dem straks (`RemoveStrayAsync`).
- Persondata: oplysningerne, reklamationerne og PDF'erne logges aldrig (kun id, status, problem, antal og størrelse) og sendes ikke til blodsukker-API'et.
