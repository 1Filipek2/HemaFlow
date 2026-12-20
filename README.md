# HemaFlow

Webové API pre krvnú banku. Transfúzna stanica v ňom eviduje darcov, odbery a krvné jednotky, nemocnica žiada o krv a aplikácia k žiadosti vyberie vhodné jednotky podľa krvnej skupiny a dátumu expirácie.

- **Predmet:** Moderné programovacie jazyky, semestrálny projekt
- **Variant:** B, ASP.NET Core API (.NET 10)
- **Používatelia:** laborant transfúznej stanice a pracovník nemocnice

Pravidlá vychádzajú z reality, sú však zjednodušené pre potreby projektu. Komerčné použitie ani nasadenie v praxi nie je cieľom tejto verzie, po odovzdaní ju však plánujem ďalej rozvíjať, kým nebudem s jej stavom spokojný.

## Spustenie

Potrebné sú [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) a Docker s Docker Compose v2. Porty 5246 a 5432 musia byť voľné. Príkazy sa spúšťajú v koreňovom priečinku repozitára:

```powershell
docker compose up -d --wait
dotnet run --project src/HemaFlow.Api
```

Prvý príkaz spustí PostgreSQL 17 a počká, kým prijíma spojenia. Aplikácia pri štarte sama spustí migrácie a do prázdnej databázy vloží ukážkové údaje. Pripojenie k databáze je v `src/HemaFlow.Api/appsettings.json`, kľúč `ConnectionStrings:HemaFlow`.

- API: <http://localhost:5246>
- Dokumentácia a skúšanie požiadaviek (Scalar): <http://localhost:5246/scalar>
- OpenAPI dokument: <http://localhost:5246/openapi/v1.json>

Pri prvom štarte je v logu jeden záznam `fail` o tabuľke `__EFMigrationsHistory`. Je to v poriadku, tabuľka ešte neexistuje. Ak databáza nebeží, aplikácia vypíše `Database is not available` a skončí s kódom 1.

Údaje ostávajú v Docker volume aj po reštarte. Návrat k pôvodným ukážkovým údajom **vymaže celú databázu**:

```powershell
docker compose down -v
docker compose up -d --wait
```

### Ukážkové údaje

Po prvom štarte sú v databáze 2 transfúzne stanice, 3 nemocnice, 123 darcov, 109 odberov, 218 krvných jednotiek a 7 žiadostí v rôznych stavoch. Dátumy sa počítajú od dňa prvého štartu, preto sú jednotky stále použiteľné. Súbor na import je [`samples/donors.csv`](samples/donors.csv).

## Testy

```powershell
dotnet test
```

Testy overujú doménové pravidlá, triedenie, stránkovanie a import. Databázu ani Docker nepotrebujú. Rovnaké testy spúšťa aj GitHub Actions pri každom pushi ([`ci.yml`](.github/workflows/ci.yml)).

## Funkcie

| Funkcia | Požiadavka |
| --- | --- |
| Evidencia darcov s hľadaním, filtrom, triedením a stránkovaním | `GET`, `POST /api/donors`, `GET`, `PUT`, `DELETE /api/donors/{id}` |
| Hromadný import darcov z CSV | `POST /api/donors/import` |
| Záznam a úprava odberu | `GET`, `POST /api/donors/{id}/donations`, `GET`, `PUT /api/donations/{id}` |
| Výsledok vyšetrenia odberu | `POST /api/donations/{id}/test-result` |
| Sklad krvných jednotiek | `GET /api/blood-units`, `GET /api/blood-units/{id}` |
| Vyradenie jednotky | `POST /api/blood-units/{id}/discard` |
| Žiadosti nemocnice o krv | `GET`, `POST /api/blood-requests`, `GET`, `PUT /api/blood-requests/{id}` |
| Pridelenie, výdaj a zrušenie žiadosti | `POST /api/blood-requests/{id}/allocation`, `/issue`, `/cancellation` |
| Prehľad vydanej krvi podľa nemocnice a mesiaca | `GET /api/reports/usage?from=&to=` |
| Číselníky staníc a nemocníc | `GET /api/blood-establishments`, `GET /api/hospitals` |

## Doménové pravidlá

**P1 – Pridelenie krvi.** Prideliť možno iba dostupnú jednotku správneho typu z vlastnej stanice, ktorá nie je po expirácii a je vhodná pre krvnú skupinu pacienta. Pri erytrocytoch a plazme platia opačné pravidlá kompatibility. Najprv sa vyberajú jednotky, ktoré expirujú skôr. Prideľuje sa všetko alebo nič: ak jednotiek nie je dosť, žiadosť prejde do stavu `OnHold`. Po pridelení už nemožno zmeniť typ, skupinu, počet ani prioritu. Expirácia sa kontroluje znova pri výdaji.

**P2 – Spôsobilosť darcu.** Darca musí mať 18 až 65 rokov a medzi odbermi musí byť aspoň 90 dní. Platí to pri zázname aj pri úprave odberu. Odber nemôže byť v budúcnosti. Hranice sa dajú zmeniť v `appsettings.json`.

**P3 – Prechody stavov.** Povolené sú iba tieto prechody:

| Záznam | Prechody |
| --- | --- |
| Odber | `Collected` → `Released` alebo `Discarded` |
| Krvná jednotka | `Quarantined` → `Available` alebo `Discarded`, `Available` → `Allocated` alebo `Discarded`, `Allocated` → `Issued`, `Available` alebo `Discarded` |
| Žiadosť | `New` → `OnHold`, `Allocated` alebo `Cancelled`, `OnHold` → `New`, `OnHold`, `Allocated` alebo `Cancelled`, `Allocated` → `Issued` alebo `Cancelled` |

**P4 – Neznáma krvná skupina.** Žiadosť bez skupiny pacienta je možná iba s prioritou `Emergency`. Pridelia sa len univerzálne jednotky: erytrocyty O- alebo plazma AB.

Okrem toho sa po prvom odbere nedá zmeniť krvná skupina ani dátum narodenia darcu, darcu s odberom nemožno vymazať a ten istý darca nemôže byť zaevidovaný dvakrát.

## Architektúra

```
src/HemaFlow.Domain          entity a doménové pravidlá, bez závislostí
src/HemaFlow.Application     služby, DTO, filtrovanie, import, report
src/HemaFlow.Infrastructure  EF Core, PostgreSQL, migrácie, ukážkové údaje
src/HemaFlow.Api             controllery, spracovanie chýb, spustenie
tests/HemaFlow.Tests         unit testy
```

Controller iba prijme požiadavku a zavolá službu. Služba načíta entity, zavolá ich metódy a uloží zmeny. Pravidlá sú v entitách, ktoré majú privátne settery, takže sa nedajú obísť. Aplikačná vrstva pozná databázu iba cez rozhranie `IHemaFlowDbContext`. Závislosti sa odovzdávajú konštruktorom a registrujú sa v súboroch `DependencyInjection.cs`.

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

### Chybové odpovede

Všetky chyby majú formát ProblemDetails a pole `code`:

| Stav | Kód |
| --- | --- |
| 400 | `VALIDATION_FAILED`, `INVALID_INPUT` |
| 404 | `NOT_FOUND` |
| 405 | `METHOD_NOT_ALLOWED` |
| 409 | kódy pravidiel (`P1_...` až `P4_...`, `DUPLICATE_DONOR`, `DONOR_HAS_DONATIONS`, `DONOR_LOCKED_AFTER_DONATION`), `CONCURRENT_UPDATE`, `CONSTRAINT_VIOLATION` |
| 415 | `UNSUPPORTED_MEDIA_TYPE` |
| 500 | `INTERNAL_ERROR` |
| 503 | `DATABASE_UNAVAILABLE` |

## Krátke demo

Požiadavky sú pripravené v [`src/HemaFlow.Api/HemaFlow.http`](src/HemaFlow.Api/HemaFlow.http) a spúšťajú sa priamo vo Visual Studiu alebo v Rideri. V názve každej je očakávaný stav.

1. Spusti aplikáciu nad čerstvými ukážkovými údajmi. ID na začiatku súboru platia pre ne; inak ich prepíš podľa odpovedí. `donationDate` musí byť deň z posledných 42 dní, nie budúci.
2. **Časť 1, hlavný scenár:** darca → odber → vyšetrenie → sklad → žiadosť → pridelenie → výdaj → report. Po kroku 1.9 je žiadosť `Issued` a v reporte pribudne aktuálny mesiac s 2 jednotkami.
3. **Časť 2, ďalšie operácie:** neznáma skupina dostane O-, plazma používa druhé pravidlo kompatibility, pri nedostatku prejde žiadosť do `OnHold`, vyradenie jednotky a import s chybnými riadkami.
4. **Časť 3, chyby:** každé porušené pravidlo vráti svoj kód.

Požiadavky treba spúšťať v poradí zhora nadol.

### Zrušenie importu

Pri spustenej aplikácii vytvor veľký súbor a preruš jeho import po 2 sekundách:

```powershell
1..100000 | ForEach-Object { "Test$_;Hromadny;1990-01-01;A+;" } |
    Set-Content "$env:TEMP\donors-rows.csv"
"firstName;lastName;dateOfBirth;bloodGroup;email" | Set-Content "$env:TEMP\donors-large.csv"
Get-Content "$env:TEMP\donors-rows.csv" | Add-Content "$env:TEMP\donors-large.csv"

curl.exe "http://localhost:5246/api/donors?search=hromadny&pageSize=1"
curl.exe --max-time 2 -F "file=@$env:TEMP\donors-large.csv" http://localhost:5246/api/donors/import
curl.exe "http://localhost:5246/api/donors?search=hromadny&pageSize=1"
```

`curl` ukončí spojenie, ASP.NET Core zruší `CancellationToken` a import sa zastaví. Pred aj po pokuse je `totalCount` 0, pretože všetci darcovia sa ukladajú v jednej transakcii.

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

## Známe obmedzenia

- Prihlasovanie zatiaľ chýba. Aplikácia pracuje ako pevný používateľ stanice a nemocnice v Bratislave ([`FixedUser`](src/HemaFlow.Api/Http/FixedUser.cs)).
- Import načíta existujúcich darcov do pamäte, aby našiel duplicity. Pre veľmi veľkú databázu by ich bolo treba hľadať po dávkach.
- Jednotky po expirácii sa samy nevyraďujú, iba sa nedajú prideliť ani vydať.
- Heslo k databáze v `appsettings.json` je určené len na lokálne spustenie.

## Použitie AI

Použité nástroje, účel a história konverzácií: [`docs/ai/README.md`](docs/ai/README.md)