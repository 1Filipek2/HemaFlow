# HemaFlow

Webové API pre krvnú banku. Transfúzna stanica v ňom eviduje darcov, odbery a krvné jednotky, nemocnica žiada o krv a aplikácia k žiadosti vyberie vhodné jednotky podľa krvnej skupiny a dátumu expirácie.

- **Predmet:** Moderné programovacie jazyky, semestrálny projekt
- **Variant:** B, ASP.NET Core API (.NET 10)
- **Používatelia:** laborant transfúznej stanice a pracovník nemocnice

> [!IMPORTANT]
> **Projekt je zameraný na C# a backend.** Webový frontend v priečinku `frontend/` nie je súčasťou hodnotenia, preto ho celý vytvorila AI (Claude Code, model Opus 5.6) podľa môjho zadania. Slúži len na pohodlnejšie ovládanie API, všetky pravidlá a oprávnenia kontroluje server.
>
> Pravidlá vychádzajú z reality, sú však zjednodušené pre potreby projektu. Komerčné použitie ani nasadenie v praxi nie je cieľom tejto verzie, po odovzdaní ju však plánujem ďalej rozvíjať, kým nebudem s jej stavom spokojný.

![Prehľad laboranta vo webovom frontende](docs/images/overview.gif)

*Prehľad laboranta*

## Použitie AI

Použité nástroje, účel a história konverzácií: [`docs/ai/README.md`](docs/ai/README.md)

## Spustenie

Potrebné sú [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), Docker s Docker Compose v2 a voľné porty 5246 a 5432. V koreňovom priečinku repozitára:

```powershell
docker compose up -d --wait
dotnet run --project src/HemaFlow.Api
```

Aplikácia pri štarte sama spustí migrácie a do prázdnej databázy (PostgreSQL 17) vloží ukážkové údaje: 2 transfúzne stanice, 3 nemocnice, 123 darcov, 109 odberov, 218 krvných jednotiek a 7 žiadostí. Dátumy sa počítajú od dňa prvého štartu.

- API: <http://localhost:5246>, skúšanie požiadaviek (Scalar): <http://localhost:5246/scalar>
- Jeden záznam `fail` o tabuľke `__EFMigrationsHistory` pri prvom štarte je v poriadku, tabuľka ešte neexistuje.
- Ak je port 5432 obsadený, zmeň ho v `docker-compose.yml` na `"5433:5432"` a v `src/HemaFlow.Api/appsettings.json`, kľúč `ConnectionStrings:HemaFlow`, na `Port=5433`.
- Údaje ostávajú aj po reštarte. Príkaz `docker compose down -v` **vymaže celú databázu**, po novom spustení sú v nej opäť ukážkové údaje.

### Prihlásenie

Token vráti `POST /api/auth/login` a posiela sa v hlavičke `Authorization: Bearer <token>`. Heslo všetkých účtov je `HemaFlow2026!`.

| Účet | Rola | Pracovisko |
| --- | --- | --- |
| `laborant1.ba@hemaflow.local`, `laborant2.ba@hemaflow.local` | laborant | stanica Bratislava |
| `laborant.ke@hemaflow.local` | laborant | stanica Košice |
| `nemocnica.ba@hemaflow.local` | nemocnica | Nemocnica Bratislava |
| `nemocnica.mt@hemaflow.local` | nemocnica | Nemocnica Martin |
| `nemocnica.ke@hemaflow.local` | nemocnica | Nemocnica Košice |

### Webový frontend

Frontend je voliteľný. Potrebný je [Node.js](https://nodejs.org) 24 (aspoň 24.15), voľný port 4200 a spustené API.

```powershell
cd frontend
npm ci
npm start
```

Aplikácia beží na <http://localhost:4200>.

## Testy

```powershell
dotnet test
```

Testy nepotrebujú databázu ani Docker. Spúšťa ich aj GitHub Actions pri každom pushi ([`ci.yml`](.github/workflows/ci.yml)).

## Funkcie

- **Darcovia:** evidencia s hľadaním, filtrom, triedením a stránkovaním, hromadný import z CSV ([`samples/donors.csv`](samples/donors.csv))
- **Odbery:** záznam, úprava a výsledok vyšetrenia, z každého odberu vzniknú erytrocyty a plazma
- **Sklad:** prehľad krvných jednotiek a vyradenie jednotky
- **Žiadosti nemocníc:** vytvorenie, úprava, pridelenie, výdaj a zrušenie
- **Dostupnosť krvi:** nemocnica vidí zásoby svojej stanice iba slovne (`None`, `Low`, `Enough`)
- **Report:** vydaná krv podľa nemocnice a mesiaca
- **Prihlásenie a roly:** laborant spravuje sklad a žiadosti svojej stanice, nemocnica iba svoje žiadosti. Darcovia a ich odbery sú viditeľní pre všetky stanice, aby pravidlo 90 dní platilo aj medzi nimi, upravuje ich však iba stanica, ktorá ich zaevidovala.
- **História zmien:** pri zázname vidno, kto, kedy a čo zmenil

## Doménové pravidlá

- **P1, pridelenie krvi:** iba dostupná jednotka správneho typu z vlastnej stanice, neexpirovaná a vhodná pre skupinu pacienta. Erytrocyty a plazma majú opačné pravidlá kompatibility. Prednosť majú jednotky, ktoré expirujú skôr. Prideľuje sa všetko alebo nič, pri nedostatku prejde žiadosť do `OnHold`.
- **P2, spôsobilosť darcu:** vek 18 až 65 rokov, medzi odbermi aspoň 90 dní, odber nemôže byť v budúcnosti. Hranice sú v `appsettings.json`.
- **P3, prechody stavov:** povolené sú iba prechody z tabuľky.
- **P4, neznáma skupina:** žiadosť bez skupiny pacienta je možná iba s prioritou `Emergency` a dostane len erytrocyty O- alebo plazmu AB.

| Záznam | Prechody |
| --- | --- |
| Odber | `Collected` → `Released` alebo `Discarded` |
| Krvná jednotka | `Quarantined` → `Available` alebo `Discarded`, `Available` → `Allocated` alebo `Discarded`, `Allocated` → `Issued`, `Available` alebo `Discarded` |
| Žiadosť | `New` → `OnHold`, `Allocated` alebo `Cancelled`, `OnHold` → `New`, `OnHold`, `Allocated` alebo `Cancelled`, `Allocated` → `Issued` alebo `Cancelled` |

## Architektúra

```
src/HemaFlow.Domain          entity a doménové pravidlá, bez závislostí
src/HemaFlow.Application     služby, DTO, filtrovanie, import, report
src/HemaFlow.Infrastructure  EF Core, PostgreSQL, migrácie, ukážkové údaje
src/HemaFlow.Api             controllery, spracovanie chýb, spustenie
src/HemaFlow.DemoClient      konzolový klient s ukážkou bonusu C
tests/HemaFlow.Tests         unit testy
```

Controller iba zavolá službu. Služba načíta entity, zavolá ich metódy a uloží zmeny. Pravidlá sú v entitách s privátnymi settermi, takže sa nedajú obísť.

```mermaid
erDiagram
    BloodEstablishment ||--o{ Hospital : zasobuje
    BloodEstablishment ||--o{ Donor : eviduje
    BloodEstablishment ||--o{ Donation : odobera
    BloodEstablishment ||--o{ BloodUnit : skladuje
    BloodEstablishment ||--o{ BloodRequest : vybavuje
    Donor ||--o{ Donation : daruje
    Donation ||--|{ BloodUnit : "deli sa na 2"
    Hospital ||--o{ BloodRequest : ziada
    BloodRequest |o--o{ BloodUnit : "ma pridelene"
```

Chyby majú formát ProblemDetails a pole `code`, zoznam kódov je v [`ErrorCodes`](src/HemaFlow.Api/Http/ErrorCodes.cs) a [`RuleCodes`](src/HemaFlow.Domain/RuleCodes.cs).

## Krátke demo

Požiadavky sú v [`HemaFlow.http`](src/HemaFlow.Api/HemaFlow.http) a spúšťajú sa vo Visual Studiu alebo v Rideri, v poradí zhora nadol nad čerstvými ukážkovými údajmi. V názve každej je očakávaný stav.

| Časť | Čo ukáže |
| --- | --- |
| 1 | hlavný scenár: darca → odber → vyšetrenie → sklad → žiadosť → pridelenie → výdaj → report s 2 vydanými jednotkami |
| 2 | neznáma skupina dostane O-, plazma, nedostatok krvi, vyradenie jednotky a import s chybnými riadkami |
| 3 | každé porušené pravidlo vráti svoj kód |
| 4 | požiadavky bez tokenu alebo bez oprávnenia |
| 5 | súbežná úprava toho istého darcu |
| 6 | história zmien |
| 7 | dostupnosť krvi pre nemocnicu |

Premenná `donationDate` je nastavená na 23. 12. 2026. Musí to byť deň z posledných 42 dní, preto ju od 4. 2. 2027 treba prepísať na aktuálny deň.

### Zrušenie importu

Import 100 000 darcov sa po 2 sekundách preruší. Pred aj po pokuse je `totalCount` 0, pretože všetci darcovia sa ukladajú v jednej transakcii.

<details>
<summary>Príkazy pre PowerShell</summary>

```powershell
1..100000 | ForEach-Object { "Test$_;Hromadny;1990-01-01;A+;" } |
    Set-Content "$env:TEMP\donors-rows.csv"
"firstName;lastName;dateOfBirth;bloodGroup;email" | Set-Content "$env:TEMP\donors-large.csv"
Get-Content "$env:TEMP\donors-rows.csv" | Add-Content "$env:TEMP\donors-large.csv"

$login = @{ email = "laborant1.ba@hemaflow.local"; password = "HemaFlow2026!" } | ConvertTo-Json
$token = (Invoke-RestMethod http://localhost:5246/api/auth/login -Method Post -ContentType "application/json" -Body $login).accessToken

curl.exe -H "Authorization: Bearer $token" "http://localhost:5246/api/donors?search=hromadny&pageSize=1"
curl.exe --max-time 2 -H "Authorization: Bearer $token" -F "file=@$env:TEMP\donors-large.csv" http://localhost:5246/api/donors/import
curl.exe -H "Authorization: Bearer $token" "http://localhost:5246/api/donors?search=hromadny&pageSize=1"
```

</details>

## Bonus C: súbežné úpravy

Úprava (`PUT`) vyžaduje hlavičku `If-Match` s hodnotou `ETag` z načítaného záznamu. Scenáre predvádza konzolový klient, ktorý používa iba HTTP API. Pri spustenej aplikácii v druhom termináli:

```powershell
dotnet run --project src/HemaFlow.DemoClient
```

Každý krok vypíše `OK` alebo `FAIL` s očakávaným a skutočným výsledkom. **Východiskové údaje:** ukážkové údaje, dvaja laboranti a dve nemocnice stanice Bratislava. Klient po sebe upratuje, možno ho spustiť opakovane. Posunie však čísla nových záznamov, preto `HemaFlow.http` spusti ako prvý.

| Scenár | Kroky | Očakávaný výsledok | Kód |
| --- | --- | --- | --- |
| 1. Neoprávnený prístup | požiadavka bez tokenu; nemocnica číta darcov, prideľuje krv a ruší cudziu žiadosť | 401, 403, 403 a 404 | [`BloodRequestsController`](src/HemaFlow.Api/Controllers/BloodRequestsController.cs), `VisibleToCurrentUser` v [`BloodRequestService`](src/HemaFlow.Application/Services/BloodRequestService.cs) |
| 2. Súbežná úprava | dvaja laboranti načítajú toho istého darcu a naraz uložia rôzne zmeny | jeden 200, druhý 409 `STALE_VERSION` alebo `CONCURRENT_UPDATE`; po zopakovaní ostanú obe zmeny | [`Versioning`](src/HemaFlow.Application/Versioning.cs), [`ETags`](src/HemaFlow.Api/Http/ETags.cs), [`HemaFlowDbContext`](src/HemaFlow.Infrastructure/HemaFlowDbContext.cs) |
| 3. Posledná jednotka | dvaja laboranti naraz pridelia poslednú jednotku O- dvom žiadostiam | získa ju práve jedna, druhý laborant dostane 409 `BLOOD_UNIT_TAKEN`; po zopakovaní je jeho žiadosť `OnHold` | [`AllocationService`](src/HemaFlow.Application/Services/AllocationService.cs) |
| 4. Obnovenie spojenia | laborant 2 stratí spojenie (klient ho simuluje), laborant 1 zmení darcu, laborant 2 sa vráti so starou verziou | 409 `STALE_VERSION`; klient načíta aktuálny záznam a zmenu zopakuje | [`Scenarios.ReconnectAsync`](src/HemaFlow.DemoClient/Scenarios.cs) |

Ak v scenári 3 jedna požiadavka skončí skôr, ako druhá začne, konflikt sa neprejaví a klient kolo zopakuje.

## Mapa kritérií

| Kritérium | Miesto v kóde | Ako ho overiť |
| --- | --- | --- |
| Hlavný scenár a funkcie | controllery v [`Controllers`](src/HemaFlow.Api/Controllers), služby v [`Services`](src/HemaFlow.Application/Services) | `HemaFlow.http`, časť 1 |
| Doménové pravidlo P1 | [`BloodUnit.EnsureCanAllocateTo`](src/HemaFlow.Domain/BloodUnit.cs), [`FefoSelection`](src/HemaFlow.Domain/FefoSelection.cs), [`BloodRequest.Update`](src/HemaFlow.Domain/BloodRequest.cs) | požiadavky 1.8, 2.6 a 3.12, [`AllocationTests`](tests/HemaFlow.Tests/AllocationTests.cs) |
| Doménové pravidlo P2 | [`EligibilityRule`](src/HemaFlow.Domain/Eligibility.cs), [`Donor.EnsureCanDonate`](src/HemaFlow.Domain/Donor.cs), [`Donation.Update`](src/HemaFlow.Domain/Donation.cs) | požiadavky 3.6 až 3.8, hranice 89/90 dní a 18/65 rokov v [`DonorEligibilityTests`](tests/HemaFlow.Tests/DonorEligibilityTests.cs) |
| Model a zapuzdrenie | entity v [`HemaFlow.Domain`](src/HemaFlow.Domain): privátne settery, `IReadOnlyCollection`, zmeny len cez metódy | prechody stavov v [`BloodRequest`](src/HemaFlow.Domain/BloodRequest.cs) |
| Oddelenie vrstiev a DI | [`IHemaFlowDbContext`](src/HemaFlow.Application/IHemaFlowDbContext.cs), [`DependencyInjection`](src/HemaFlow.Application/DependencyInjection.cs), [`Program.cs`](src/HemaFlow.Api/Program.cs) | `HemaFlow.Domain` nemá žiadnu referenciu na iný projekt |
| Polymorfizmus | [`IComponentCompatibility`](src/HemaFlow.Domain/ComponentCompatibility.cs) s `RedCellCompatibility` a `PlasmaCompatibility`, volanie v [`AllocationService`](src/HemaFlow.Application/Services/AllocationService.cs) | požiadavky 2.2 (erytrocyty) a 2.5 (plazma), [`CompatibilityTests`](tests/HemaFlow.Tests/CompatibilityTests.cs) |
| Vlastná generická časť | [`PagedResult<T>` a `ToPagedResultAsync<T>`](src/HemaFlow.Application/PagedResult.cs), použité pre darcov, jednotky a žiadosti; [`SortBy<T, TKey>`](src/HemaFlow.Application/Sorting.cs) | požiadavky 1.1 a 1.5 |
| Delegát | [`CsvReader.ReadAsync<T>`](src/HemaFlow.Application/Import/CsvReader.cs) prijíma `Func<string[], T>`, odovzdáva ho [`DonorCsvParser`](src/HemaFlow.Application/Import/DonorCsvParser.cs) | požiadavka 2.8, [`DonorImportTests`](tests/HemaFlow.Tests/DonorImportTests.cs) |
| LINQ filtrovanie, triedenie, projekcia | [`DonorService.ListAsync`](src/HemaFlow.Application/Services/DonorService.cs), [`Responses.cs`](src/HemaFlow.Application/Dto/Responses.cs) | požiadavky 1.1 a 1.5 |
| LINQ report | [`ReportService.GetUsageAsync`](src/HemaFlow.Application/Services/ReportService.cs): `GroupBy`, `Count` a `Sum` nad jednotkami, žiadosťami a nemocnicami | požiadavka 1.10 |
| Uloženie po reštarte | [`HemaFlowDbContext`](src/HemaFlow.Infrastructure/HemaFlowDbContext.cs), [migrácie](src/HemaFlow.Infrastructure/Migrations) | vytvor darcu, reštartuj aplikáciu a načítaj ho |
| Väzby a chyby úložiska | cudzie kľúče s `Restrict`, [`DatabaseErrors`](src/HemaFlow.Infrastructure/DatabaseErrors.cs), [`HemaFlowExceptionHandler`](src/HemaFlow.Api/Http/HemaFlowExceptionHandler.cs) | `docker stop hemaflow-db`, požiadavka vráti 503; po `docker start hemaflow-db` funguje bez reštartu |
| Async a zrušenie | [`DonorImportService`](src/HemaFlow.Application/Services/DonorImportService.cs), token ide až do `ReadLineAsync` a `SaveChangesAsync` | [Zrušenie importu](#zrušenie-importu) |
| Testy | [`tests/HemaFlow.Tests`](tests/HemaFlow.Tests) | `dotnet test` |
| API: endpointy a HTTP kontrakt | [`Controllers`](src/HemaFlow.Api/Controllers), vstupné [`Requests.cs`](src/HemaFlow.Application/Dto/Requests.cs) a výstupné [`Responses.cs`](src/HemaFlow.Application/Dto/Responses.cs) | stavy 200, 201, 204, 400, 404 a 409 |
| API: validácia a chyby | anotácie v [`Requests.cs`](src/HemaFlow.Application/Dto/Requests.cs), [`ErrorCodes`](src/HemaFlow.Api/Http/ErrorCodes.cs), [`HemaFlowExceptionHandler`](src/HemaFlow.Api/Http/HemaFlowExceptionHandler.cs) | `HemaFlow.http`, časť 3 |
| API: použiteľnosť | [`PagedResult.cs`](src/HemaFlow.Application/PagedResult.cs), [`Sorting.cs`](src/HemaFlow.Application/Sorting.cs), OpenAPI a Scalar, [`HemaFlow.http`](src/HemaFlow.Api/HemaFlow.http) | <http://localhost:5246/scalar> |
| Bonus C: prihlásenie a roly | [`AuthService`](src/HemaFlow.Application/Services/AuthService.cs), [`JwtTokenIssuer`](src/HemaFlow.Api/Auth/JwtTokenIssuer.cs), [`ICurrentUser`](src/HemaFlow.Application/ICurrentUser.cs) | `HemaFlow.http`, časť 4, scenár 1 klienta, [`ServiceAuthorizationTests`](tests/HemaFlow.Tests/ServiceAuthorizationTests.cs) |
| Bonus C: súbežná úprava a posledná jednotka | tabuľka scenárov [vyššie](#bonus-c-súbežné-úpravy) | scenáre 2 až 4, [`VersioningTests`](tests/HemaFlow.Tests/VersioningTests.cs), [`LastUnitTests`](tests/HemaFlow.Tests/LastUnitTests.cs) |
| Bonus C: história zmien | [`HemaFlowDbContext`](src/HemaFlow.Infrastructure/HemaFlowDbContext.cs), [`ChangeHistoryService`](src/HemaFlow.Application/Services/ChangeHistoryService.cs) | `HemaFlow.http`, časť 6, [`ChangeHistoryTests`](tests/HemaFlow.Tests/ChangeHistoryTests.cs) |

## Známe obmedzenia

- Účty sú iba ukážkové. Aplikácia nemá registráciu ani zmenu hesla.
- Import načíta existujúcich darcov do pamäte, aby našiel duplicity. Pre veľmi veľkú databázu by ich bolo treba hľadať po dávkach.
- Sklad vedie iba transfúzna stanica. Zásoby v nemocnici aplikácia neeviduje, vydaná krv je pre ňu vybavená.
- Dostupnosť pre nemocnicu hovorí o presnej skupine, nie o kompatibilných.
- Jednotky po expirácii sa samy nevyraďujú, iba sa nedajú prideliť ani vydať.
- Heslo k databáze a podpisový kľúč tokenov v `appsettings.json` sú určené len na lokálne spustenie.