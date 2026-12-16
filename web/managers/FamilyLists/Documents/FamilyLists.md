# FamilyLists (manager)

**Formål:** Familiens lister (menuen **Lister**): lister med afsnit (Tjekliste, Gæster, Gaver, Ønsker) og punkter, kopi, arkiv, sletning med fortryd og pinkoden, der holder fx julegavelisten skjult for børnene. Delt mellem alle skærme (singleton) med `event Action<Guid>? Changed` (listens id).
**Brug det når:** opgaven handler om en liste, dens afsnit eller punkter, eller om at låse en liste op eller med en pinkode.
**Brug det ikke til:** indkøbslisten (manageren `ShoppingLists`) eller madplanen.
**Bruger:** `repositories/FamilyLists/` (`IFamilyListRepository`), `IConfiguration` (`Lists:MasterPin`) og `TimeProvider`.

## Adgang og pinkode
- Manageren er den eneste, der afgør, om indholdet af en låst liste må læses eller ændres. `OpenAsync` giver kun navn og dato (`Locked`) uden en gyldig `ListAccess`, og alle skrivninger til en låst liste kræver den. Uden adgang returnerer de `null` og ændrer intet.
- `ListAccess` udstedes af `UnlockAsync`, `ResetPinAsync`, `SetPinAsync`, `RestorePinAsync` og `CopyAsync` og kan kun laves af manageren. Skærmen (siden) holder den selv, så en oplåsning kun gælder den skærm.
- En adgang holder op med at virke, når skærmen kalder `Lock`, efter 12 timer (`FamilyListRules.AccessLifetime`), og når listens kode sættes, skiftes, fjernes eller nulstilles med masterkoden. Så mister alle andre skærme adgangen med det samme.
- Pinkoden er 4 cifre og gemmes kun som hash (`PasswordHasher`). Efter 5 forkerte koder i træk til en liste må alle skærme vente 30 sekunder, og hver ny fejl fordobler ventetiden op til 5 minutter (`FamilyListRules.PinWait`). En rigtig kode nulstiller. Masterkoden har sin egen tæller efter samme regler. Alt holdes i hukommelsen, så en genstart låser alle lister.
- Masterkoden står i `Lists:MasterPin` (4-8 cifre). Den kan kun sætte en ny kode på en låst liste (`ResetPinAsync`) og sammenlignes som SHA-256 i konstant tid. Tom eller ugyldig = `IsMasterPinConfigured` er `false`, og `ResetPinAsync` svarer `Unavailable`. `Program.cs` skriver en advarsel ved start, hvis værdien er ugyldig.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetSummariesAsync()` | Alle lister til oversigten: aktive efter dato (uden dato sidst) og navn, arkiverede nyeste først. Låste lister uden `Tally`. |
| `OpenAsync(Guid id, ListAccess? access)` | `Open` med hele listen, `Locked` med kun navn og dato, eller `NotFound`. |
| `IsValid(ListAccess? access)` | Virker adgangen stadig? |
| `UnlockAsync(Guid id, string pin)` | `Unlocked` med adgang, `WrongPin` (med `RetryAfter`, når en ventetid starter), `Throttled`, `NotFound` eller `NotLocked`. |
| `Lock(ListAccess? access)` | Låser listen igen på denne skærm. |
| `ResetPinAsync(Guid id, string masterPin, string newPin)` | **Glemt koden?**: masterkoden sætter en ny kode. Svarer som `UnlockAsync` og `Unavailable` uden masterkode. |
| `SetPinAsync(Guid id, ListAccess? access, string newPin)` | **Lås med pinkode** og **Skift pinkode**. Kræver adgang, ikke den gamle kode. Returnerer en ny adgang. |
| `RemovePinAsync` / `RestorePinAsync` | **Fjern pinkode** og **Fortryd**. |
| `CreateAsync(FamilyListDraft draft)` | Ny liste med skabelonens afsnit (`ListTemplates`). `ArgumentException` uden navn. |
| `CopyAsync(Guid id, ListAccess? access)` | Kopi med samme afsnit og punkter, statusser forfra, uden dato og med »(kopi)«. Beholder koden og giver adgang til kopien. |
| `UpdateAsync(id, access, name, date)` | Nyt navn og ny dato. |
| `SetArchivedAsync(id, access, archived)` | Til arkivet eller tilbage. |
| `DeleteAsync` / `RestoreAsync` | Sletter straks og lægger tilbage med samme id'er og kode. |
| `AddSectionAsync`, `RenameSectionAsync`, `MoveSectionAsync`, `RemoveSectionAsync`, `RestoreSectionAsync` | Afsnit: tilføj sidst (tomt navn = typens navn), omdøb, flyt til venstre/højre, fjern med fortryd. Det sidste afsnit kan ikke fjernes. |
| `AddItemAsync`, `UpdateItemAsync`, `SetItemStatusAsync`, `RemoveItemAsync`, `RestoreItemAsync` | Punkter: tilføj sidst, ret (og flyt til et andet afsnit), skift status, fjern med fortryd. |
| `AddItemsAsync(Guid listId, ListAccess? access, Guid sectionId, IReadOnlyList<ListItemDraft> drafts)` | Flere punkter sidst i et afsnit i én gemning (**Fra ønskeliste**). Alle eller ingen: `ArgumentException` uden punkter, med et tomt punkt eller når listen ikke har plads. `null` uden adgang, eller når listen eller afsnittet er væk. |
| `GetWishListsAsync()` | **Fra ønskeliste**: ønskerne fra afsnit af typen Ønsker på lister uden pinkode, der ikke er arkiveret (`FamilyListRules.WishLists`). Lister med dato først, så navn. Lister uden ønsker er ikke med. |

## Regler (`Rules/`)
- `FamilyListRules`: grænserne (8 afsnit og 500 punkter pr. liste, beløb 0-10.000.000 kr., antal 1-99), rensning af navne, tekster, personer og noter, pinkoder (`IsValidPin`, `IsValidMasterPin`, `PinWait`, `AccessLifetime`), optælling (`Tally`, ønsker for sig, fordi de aldrig er klaret), kopi (`Copy`, `CopyName`), oversigtens rækkefølge (`OverviewOrder`) og ønskelisterne til **Fra ønskeliste** (`WishLists`).
- `ListSectionKinds`: typernes navne (`Label`), statusser i rækkefølge (`Statuses`, `DefaultStatus`, `StatusFor`), hvad der mangler (`IsMissing`), om typen har antal (`HasCount`) og statussernes navne.
- `ListTemplates`: skabelonerne **Tom liste**, **Fest**, **Julegaver**, **Ønskeliste** og **Projekt** med navn, beskrivelse og afsnit.
- `ListEdits`: ændringer af en liste som rene funktioner (find, indsæt, erstat, flyt og fjern afsnit og punkter), `list.ToSummary()` og `draft.ToItem(kind, existing)`.

## Faldgruber
- Skrivninger læser hele listen, ændrer den og gemmer den under én lås, så to skærme ikke overskriver hinandens punkter.
- Forkert input (tomt navn, en kode, der ikke er 4 cifre, en fuld liste, en status, typen ikke har) giver `ArgumentException` med en dansk besked. Skærmene forhindrer det på forhånd.
- Loggen skriver kun id'er og antal, aldrig navne, indhold eller koder.
- `GetWishListsAsync` læser aldrig en låst liste: en ønskeliste med pinkode kan ikke hentes over på en gaveliste, og intet fra den vises.
- `Changed` kan komme fra enhver tråd. Komponenter bruger `InvokeAsync`. En skærm med en låst liste åben skal tjekke sin adgang igen ved `Changed`, fordi en ny kode trækker adgangen tilbage.
