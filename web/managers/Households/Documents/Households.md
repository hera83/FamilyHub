# Households (manager)

**Formål:** Husstanden (navn og familiemedlemmer), som alle skærme deler. En ændring på én skærm vises straks på de andre.
**Brug det når:** en side, kalenderen eller skolen skal vise eller ændre husstanden eller finde et medlem.
**Brug det ikke til:** at gemme kalenderens eller skolens egne data. De gemmer kun medlemmets id.
**Bruger:** `IHouseholdRepository` (`app.db`, tabellerne `Households` og `FamilyMembers`).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `Current` | Husstanden lige nu (`HouseholdDto`). Tom, indtil `LoadAsync` har kørt. |
| `Changed` | Sendes efter hver vellykket gemning, med den nye husstand. Kan komme fra en anden tråd. |
| `LoadAsync()` | Læser husstanden fra `app.db`. Kaldes én gang i `Program.cs` efter importen af de gamle data. |
| `UpdateAsync(Func<HouseholdDto, HouseholdDto> update)` | Kører `update` på den nuværende husstand, renser resultatet med `HouseholdRules.Normalize`, gemmer, opdaterer `Current` og sender `Changed`. Én ad gangen, så to samtidige ændringer ikke taber hinanden. |

## Regler (`Rules/HouseholdRules`)
- Navnet højst `MaxNameLength` (40) tegn, et medlems navn højst `MaxMemberNameLength` (30) og højst `MaxMembers` (12) medlemmer.
- `Normalize`: trimmer tekst, fjerner medlemmer uden navn og dubletter (samme id), og en ukendt farve bliver `Sage`.
- `NextFreeColor`: den første farve, som intet medlem har, til et nyt medlem.

## Faldgruber
- Singleton med delt tilstand (projektets afvigelse 4). Komponenter abonnerer på `Changed` og afmelder sig i `Dispose`.
- En abonnent, der fejler, logges som advarsel, og de andre får stadig besked.
- Skolens manager bruger den midlertidigt direkte, indtil step 08 bygger den om. Kalenderen læser medlemmerne via `IHouseholdRepository`, og skærmene kobler kalendere og medlemmer med `CalendarOwners`.
