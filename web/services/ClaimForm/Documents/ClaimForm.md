# ClaimForm (service)

**Formål:** Udfylder Rubin Medicals reklamationsblanket til Dexcom G7-sensorer (Lime Forms) i en browser uden skærm og returnerer det, blanketten ville sende, og den udfyldte side som PDF (`FillAsync`, sender aldrig), og sender den, når familien har sagt ja med **Reklamér** eller **Send** (`SendAsync`, step 85, kan ikke fortrydes).
**Brug det når:** en reklamation over en sensor skal udfyldes eller sendes (baggrundsjobbet for reklamationer).
**Brug det ikke til:** reklamationerne selv, pumpebrugerens oplysninger eller sensorens skift (det er `GlucoseClaims` og `GlucoseDevices` i appens egen database).
**Eksternt system og konfiguration:** blanketten på `https://rubinmedical.lime-forms.se/forms/<id>`, en Vue-app (custom element `<lime-form>`), der henter sin definition fra `/forms/<id>/json`. Sektion `ClaimForm` (`Url`, `TimeoutSeconds` = 90, `BrowserChannel`, tom = Playwrights Chromium). Mønster: light uden HTTP (Microsoft.Playwright).

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `FillAsync(FillRequestDto request)` | `GET <ClaimForm:Url>` og blankettens scripts | Åbner blanketten, tjekker at felterne og valgene findes, udfylder dem, kører blankettens validering og læser det, den ville sende. Returnerer felterne som label og værdi og den udfyldte side som PDF (`Pdf`, A4, step 81). Trykker ikke på noget. |
| `SendAsync(FillRequestDto request, IReadOnlyList<FilledFieldDto> approved)` | det samme, `GET /js/confirmation.<hash>.js` og ét `POST <ClaimForm:Url>` | Udfylder som `FillAsync`, tjekker, at blanketten ville sende præcis `approved` (felterne, reklamationen blev udfyldt med), trykker **Næste**, gemmer siden »Bekræft oplysninger« som PDF og trykker **Send** én gang. Returnerer `SendResponseDto`: `Outcome` (`Sent` eller `Unconfirmed`), felterne, `ConfirmationPdf`, `ReceiptPdf`, blankettens takketekst (`ReceiptText`), et id fra svaret (`Reference`, hvis der er et), blankettens eget forespørgsels-id (`RequestId`) og hele svaret (`ResponseBody`). Sender kun, når `SendsForReal` er sand, ellers `TestMode`. |
| `SendsForReal` | – | Om `SendAsync` sender for alvor: kun i miljøet `Production`, eller når `ClaimForm:Url` er en adresse på maskinen selv (`localhost`, `127.0.0.1`). |

## Kun produktion sender (step 89)
- Tjekket ligger i `SendAsync`, så ingen manager, skærm eller et script kan komme udenom. Alle andre miljøer end `Production` er test, også et ukendt. Docker kører `Production`, og `launchSettings.json` kører `Development`.
- I test låses porten (`ClaimFormSendGate.Lock`), før siden åbnes. Blanketten udfyldes, sammenlignes med `approved`, og adressen tjekkes præcis som i produktion, men der trykkes hverken på **Næste** eller **Send**. Svaret er `ClaimFormException` med `TestMode` (409). Alle andre problemer (`Outdated`, `FormChanged`, `Unreachable` …) kommer som i produktion.
- En blanket på maskinen selv er den lokale kopi (`demo-claim-form.mjs` og testenes `LocalClaimForm`) og sendes i alle miljøer. Kun `Uri.IsLoopback` tæller, ikke andre navne for maskinen.

## Sikkerhed: `FillAsync` sender aldrig
- `FillAsync` trykker ikke på en knap og aldrig på Enter (den skriver uden taster).
- Alle forespørgsler, der ikke er GET, HEAD eller OPTIONS, afbrydes, før de forlader browseren. Prøver siden alligevel (eller viser den en dialog), så er resultatet `FormChanged`, og intet er sendt.
- Testene tjekker begge dele for hver kombination, og `RealServerChecks.The_claim_form_is_filled_without_sending` gør det mod den rigtige blanket.

## Afsendelsen (step 85)
- **Næste sender intet** (undersøgt 2026-12-30): den henter kun scriptet til siden »Bekræft oplysninger«, der viser alle svar med **Redigere** (`button.prev-btn`) og **Send** (`button.submit-btn`). De to bekræftelser (logoet og de korrekte oplysninger) vises ikke dér, men er med i afsendelsen.
- **Send** laver ét POST til blankettens egen adresse (`state.form.endpoint`) med JSON: `data` med felterne pr. modul og `xLimeFormsRequestId`. Svaret på en rigtig reklamation (2026-12-30) var præcis `{"success":true,"redirect":{"url":null,"params":null}}`: intet id og intet sagsnummer. `redirect.url` null = blanketten viser sin takketekst i `.success-message` på samme adresse.
- **Porten** (`ClaimFormSendGate`): alt andet end GET, HEAD og OPTIONS spærres som i `FillAsync`. Lige før **Send** åbnes den for præcis ét POST til blankettens egen adresse, som skal have samme host som `ClaimForm:Url`. Et POST nummer to stoppes. `Lock()` lukker den for altid og svarer på, om noget nåede ud, så »intet er sendt« er en kendsgerning, også når et tryk og en timeout falder sammen.
- **Præcis én gang over nettet** (step 87): appen sender selv det POST, porten slap igennem (`PostClaimAsync`, `route.FetchAsync` uden omdirigeringer og uden nye forsøg), og giver siden svaret. Browseren må ikke sende det: Chromium sender en forespørgsel igen af sig selv, når serveren lukker en brugt forbindelse uden at svare, og følger en 307 med reklamationen én gang til, og begge dele sker uden om porten. Sidens headers og cookies kommer med.
- **Før** reklamationen har forladt siden, er enhver fejl en exception, og intet er sendt: ændrede oplysninger → `Outdated` (409), siden »Bekræft oplysninger« kom ikke, svarene ændrede sig, en anden adresse, eller **Send** gjorde ingenting → `FormChanged`, og ellers som i `FillAsync`.
- **Bagefter** kastes der ikke, undtagen når serveren afviser den: 2xx → `Sent`, 4xx → `Rejected` (ikke modtaget), og 3xx (følges ikke), 5xx, intet svar inden for 60 sekunder, en annullering eller en browser, der stopper → `Unconfirmed`. Så ved ingen, om den kom frem, og den må aldrig sendes igen, uden at familien siger det.
- Kvitteringen (teksten og PDF'en) er kun »hvis det går«: fejler den, er reklamationen stadig sendt.
- Et id findes af `ClaimFormReceipt.ReferenceOf` ud fra feltnavnet i svaret (fx `id`, `caseNumber`, `submissionId`, øverst eller ét niveau nede). Det rigtige svar har ingen af dem, så `Reference` er i praksis null. `RequestId` er `xLimeFormsRequestId`, som blanketten får, hver gang den åbnes, og sender med reklamationen. Om Rubin Medical kan slå den op, vides ikke, så den gemmes, men vises ikke på skærmen (step 90). Begynder svaret at have et id, vises det. Takketeksten har intet sagsnummer og gemmes uden sidens tomme linjer (`ClaimFormReceipt.TextOf`).
- Testene afspiller optagelsen (`claim-form.har`, også med bekræftelsessidens script) og besvarer selv POST'et, så intet når Rubin Medical (`ClaimFormSendTests`, `ClaimFormSendGateTests`, `ClaimFormReceiptTests`). `ClaimFormSendOnceTests` sender til en lokal kopi af blanketten på 127.0.0.1 og tæller, hvor mange gange reklamationen kommer frem: når forbindelsen lukkes uden svar, ved 302 og 307 og ved et almindeligt svar. Kald aldrig `SendAsync` mod den rigtige blanket fra en test, en demo eller et script.

## PDF'erne (step 81 og 85)
- Når blanketten har godtaget alle værdier, skriver den samme browser siden ud som PDF (`page.PdfAsync`, A4, margen 12/10/16/10 mm). En PDF hører til udfyldningen: fejler den, er udfyldningen ikke lykkedes (`Unreachable`, nyt forsøg som ved andre browserfejl).
- Siden vises, som den ser ud på skærmen (`EmulateMedia` med `screen`), ikke med blankettens print-stil. Bredden sættes først til 718 px (A4 minus margen), så felterne står i én kolonne i fuld bredde.
- `ClaimFormScripts.FitForPdf` gør klar: et felt og dets overskrift deles ikke mellem to sider (`break-inside: avoid`), et tekstområde bliver så højt som teksten, og et tekstfelt med mere tekst end feltets bredde erstattes af en boks med hele teksten i samme stil. Intet sendes, og der trykkes ikke på noget.
- Sidefoden er »Udfyldt <dato og tid> · Side x af y« (browserens egen dato), »Bekræftet …« på siden »Bekræft oplysninger« og »Sendt …« på kvitteringen. Ingen adresse og intet sidehoved.
- Efter PDF'en tjekkes igen, at siden ikke prøvede at sende noget eller viste en dialog (ellers `FormChanged`).
- PDF'en er persondata (pumpebrugerens oplysninger): servicen gemmer og logger den ikke. `GlucoseClaimManager` gemmer den med reklamationen (step 82).

## Blankettens felter (data-uuid i `ClaimFormFields`)
Faste: **Klistermærke med Rubin Medical logo** (bekræftelsen), **Forespørgsel** = »Reklamation«, **Produkt** = »Dexcom G7-Sensor« (`1050`) og **Informationen i reklamationsformularen** (»Jeg bekræfter, at alle oplysninger er korrekte og sandfærdige.«).
Pumpebrugeren: **Pumpebrugerens navn**, **Eventuelt værge** (valgfri), **E-mail**, **Telefon** (`^0045\d{7,9}$`), **Adresse**, **Postnr.** (`^DK-\d{3,4}$`, servicen skriver `DK-` foran de 4 cifre), **By**, **Serienummer Tandem insulinpumpe** (talfelt, mindst 6 cifre) og **Klinik**.
Sensoren (vises, når produktet er valgt): **Sensorens LOT-nummer** (7-10 tegn), **Sensorens udløbsdato**, **Isætningsdato** og **Datoen hvor sensoren fejlede** (højst i dag) og **Placering**.

| Fejl (`SensorIssue`) | Værdi | Spørgsmål, blanketten viser |
|---|---|---|
| `StuckInApplicator` »Sensoren sad fast i applikatoren (G7)« | 1109 | – |
| `AdhesiveLoosened` »Sensorens klister løsnede sig fra huden før tid (G7)« | 1186 | **Brugte du Dexcom Overpatch?** (Ja/Nej), **Rengjorde du indstiksstedet med en spritsserviet?** (Ja/Nej) |
| `StoppedShowingValues` »Sensoren stoppede med at vise værdier (G7)« | 1143 | **Hvilken fejlmeddelelse fik du i din Tandem insulinpumpe?**, **Rengjorde du …?**, **Hvor lang tid manglede sensorværdier, før du fjernede sensoren?** |
| `SensorError11` »Sensorfejl 11 (G7)« | 1091 | **Hvornår fik du sensorfejl 11?** (»Under sensorens opvarmningsperiode« / »Midt i igangværende sensorsession«), **Rengjorde du …?** |
| `WrongValues` »Sensoren viste fejlagtige glukoseværdier (G7)« | 1140 | **Har du forsøgt at kalibrere sensoren?** (Ja/Nej), **Eksempler på misvisende værdier (CGM + BG)**, **Rengjorde du …?** |
| `CouldNotPair` »Det var ikke muligt at parre sensoren (G7)« | 1139 | – |
| `Other` »Anden fejl« | 1043 | **Beskrivelse** (højst 400 tegn) |

## Faldgruber
- **Datofelterne er skrivebeskyttede** og hører til en bootstrap-datovælger. En tekst skrevet udefra kommer ikke med i afsendelsen. Servicen sætter datoen gennem feltets egen datovælger (`vm.dp.datepicker('setDate', …)`).
- **Fejl i blanketten ved 1143:** når **Hvor lang tid manglede sensorværdier …** udfyldes, skjuler blanketten **Hvilken fejlmeddelelse …** (en betingelse viser den kun, når svaret er »Reklamation«), og et skjult felt sendes ikke. Servicen vælger en anden fejl og så fejlen igen og skriver de skjulte svar igen (højst 3 gange).
- **Valideringen** (vee-validate) kører med den validator, der har flest felter. Den validerer også de skjulte G6-felter, så kun fejlene under de synlige felter tæller.
- **Det, blanketten ville sende**, er felterne i dens store (`$store.state.formData`) med `include_in_submission` og `has_input`, sorteret efter modul og felt.
- **En ændret blanket** (et felt eller et valg mangler) giver `FormChanged` med feltets navn, før noget udfyldes.
- Fejlene oversættes: tom eller ugyldig `ClaimForm:Url` → `NotConfigured` (500), browser eller driver mangler eller ukendt kanal → `BrowserMissing` (500), kan ikke hentes → `Unreachable` (502), for langsom → `Timeout` (504), ændret blanket → `FormChanged` (502), afvist værdi eller manglende svar → `Rejected` (400), andre oplysninger end familien har set → `Outdated` (409, kun `SendAsync`), ikke i produktion → `TestMode` (409, kun `SendAsync`). Beskederne nævner felternes navne, aldrig værdierne.
- Én browser pr. kald (ca. 4 sekunder, med PDF'en ca. 5, en afsendelse ca. 8). `SendAsync` må tage `ClaimForm:TimeoutSeconds` + 60 sekunder. Servicen er en singleton og logger intet: felterne er persondata.
- Blankettens indledning siger, at en reklamation skal ske senest 3 måneder efter fejlen.
