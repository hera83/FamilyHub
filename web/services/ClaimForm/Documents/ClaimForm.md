# ClaimForm (service)

**Formål:** Udfylder Rubin Medicals reklamationsblanket til Dexcom G7-sensorer (Lime Forms) i en browser uden skærm og returnerer det, blanketten ville sende, og den udfyldte side som PDF. **Sender aldrig.**
**Brug det når:** en reklamation over en sensor skal udfyldes (baggrundsjobbet for reklamationer, step 78).
**Brug det ikke til:** reklamationerne selv, pumpebrugerens oplysninger eller sensorens skift (det er `GlucoseClaims` og `GlucoseDevices` i appens egen database).
**Eksternt system og konfiguration:** blanketten på `https://rubinmedical.lime-forms.se/forms/<id>`, en Vue-app (custom element `<lime-form>`), der henter sin definition fra `/forms/<id>/json`. Sektion `ClaimForm` (`Url`, `TimeoutSeconds` = 90, `BrowserChannel`, tom = Playwrights Chromium). Mønster: light uden HTTP (Microsoft.Playwright).

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `FillAsync(FillRequestDto request)` | `GET <ClaimForm:Url>` og blankettens scripts | Åbner blanketten, tjekker at felterne og valgene findes, udfylder dem, kører blankettens validering og læser det, den ville sende. Returnerer felterne som label og værdi og den udfyldte side som PDF (`Pdf`, A4, step 81). |

## Sikkerhed: intet sendes
- Der findes ingen kode, der trykker på en knap. **Næste** er blankettens submit-knap, og Enter i et tekstfelt kunne sende, så der trykkes aldrig Enter (`FillAsync` skriver uden taster).
- Alle forespørgsler, der ikke er GET, HEAD eller OPTIONS, afbrydes, før de forlader browseren. Prøver siden alligevel (eller viser den en dialog), så er resultatet `FormChanged`, og intet er sendt.
- Testene tjekker begge dele for hver kombination, og `RealServerChecks.The_claim_form_is_filled_without_sending` gør det mod den rigtige blanket.

## Den udfyldte blanket som PDF (step 81)
- Når blanketten har godtaget alle værdier, skriver den samme browser siden ud som PDF (`page.PdfAsync`, A4, margen 12/10/16/10 mm). En PDF hører til udfyldningen: fejler den, er udfyldningen ikke lykkedes (`Unreachable`, nyt forsøg som ved andre browserfejl).
- Siden vises, som den ser ud på skærmen (`EmulateMedia` med `screen`), ikke med blankettens print-stil. Bredden sættes først til 718 px (A4 minus margen), så felterne står i én kolonne i fuld bredde.
- `ClaimFormScripts.FitForPdf` gør klar: et felt og dets overskrift deles ikke mellem to sider (`break-inside: avoid`), et tekstområde bliver så højt som teksten, og et tekstfelt med mere tekst end feltets bredde erstattes af en boks med hele teksten i samme stil. Intet sendes, og der trykkes ikke på noget.
- Sidefoden er »Udfyldt <dato og tid> · Side x af y« (browserens egen dato). Ingen adresse og intet sidehoved.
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
- Fejlene oversættes: tom eller ugyldig `ClaimForm:Url` → `NotConfigured` (500), browser eller driver mangler eller ukendt kanal → `BrowserMissing` (500), kan ikke hentes → `Unreachable` (502), for langsom → `Timeout` (504), ændret blanket → `FormChanged` (502), afvist værdi eller manglende svar → `Rejected` (400). Beskederne nævner felternes navne, aldrig værdierne.
- Én browser pr. kald (ca. 4 sekunder, med PDF'en ca. 5). Servicen er en singleton og logger intet: felterne er persondata.
- Blankettens indledning siger, at en reklamation skal ske senest 3 måneder efter fejlen.
