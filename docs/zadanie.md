# Semestrálny projekt – Moderné programovacie jazyky

Vytvorte funkčnú aplikáciu v C# na platforme .NET, ktorá rieši problém podľa vášho výberu. Cieľom projektu je preukázať schopnosť navrhnúť aplikáciu, implementovať vlastnú logiku a zmysluplne použiť techniky preberané na prednáškach a cvičeniach.

Vyberte si jeden z troch variantov:

- **Console** – konzolová aplikácia, voliteľne rozšírená o grafické rozhranie vo WinForms alebo Avalonia.
- **API** – webové API v ASP.NET Core.
- **Blazor** – interaktívna webová aplikácia.

Za každý variant môžete získať 20 bodov. Pri variante API alebo Blazor môžete navyše získať najviac 10 bonusových bodov za náročné rozšírenie. Pri variante Console rozšírenom o WinForms alebo Avalonia môžete získať najviac 5 bonusových bodov za samostatný desktopový bonus A. Bonusy sa nesčítavajú: maximum je 20 + 5 bodov pre desktopové rozšírenie a 20 + 10 bodov pre API alebo Blazor, aj keď projekt kombinuje viac technológií.

Použite .NET 10 (akceptuje sa aj novší .NET 11) v súlade s prostredím používaným na cvičeniach. Posledný commit aj push odovzdávanej verzie musíte vykonať najneskôr 10. januára 2027 do 23:59 (slovenského času).

## 1. Téma a rozsah projektu

Téma je voľná. Môžete vytvoriť napríklad rezervačný systém, evidenciu výpožičiek, správu tréningov, osobné financie, plánovač úloh, správu turnajov alebo inú aplikáciu vlastného návrhu.

Aplikácia musí obsahovať:

- Aspoň tri súvisiace doménové entity, napríklad zákazník, služba a rezervácia. Doménová entita reprezentuje pojem z riešeného problému. Pomocné DTO, konfiguračné triedy ani technické služby sa do tohto počtu nepočítajú.
- Aspoň päť používateľských funkcií, z toho aspoň dve s vlastnými pravidlami presahujúcimi bežné pridanie, zobrazenie, úpravu a odstránenie záznamu (CRUD).
- Trvalé uloženie údajov, ktoré zostanú dostupné aj po reštarte aplikácie.
- Vyhľadávanie alebo filtrovanie, triedenie a štatistický prehľad.
- Zmysluplné použitie požadovaných techník C#, vrátane generík, delegátov alebo udalostí, LINQ a async/await.

Príklady vlastných pravidiel:

- Rezerváciu nemožno vytvoriť ani presunúť do obsadeného termínu.
- Poplatok za výpožičku sa počíta podľa dĺžky omeškania a typu položky.
- Úloha môže prechádzať iba medzi povolenými stavmi.
- Výdavok sa vyhodnocuje voči rozpočtu danej kategórie.
- Poradie v turnaji sa určuje podľa bodov a pravidiel pri rovnosti bodov.

Samotná kontrola povinného textového poľa nie je samostatným doménovým pravidlom. Pravidlá musia byť súčasťou aplikačnej logiky a musia platiť pri všetkých relevantných operáciách.

### Návrh projektu

Pred začatím implementácie odovzdajte stručný návrh v rozsahu približne polovice strany:

- Názov aplikácie a problém, ktorý rieši.
- Cieľových používateľov.
- Zvolený variant: Console, API alebo Blazor.
- Hlavné entity a vzťahy medzi nimi.
- Aspoň päť plánovaných používateľských funkcií.
- Aspoň dve hlavné doménové pravidlá.
- Spôsob ukladania údajov a plánovanú asynchrónnu operáciu.
- Prípadný záujem o bonusové rozšírenie.

Návrh konzultujte s vyučujúcim, aby bol rozsah primeraný a umožňoval splniť hodnotiace kritériá.

## 2. Spoločné hodnotenie – 16 bodov

Tieto kritériá platia pre všetky tri varianty. Body sa prideľujú za funkčnú implementáciu zapojenú do aplikácie, ktorú viete vysvetliť a predviesť.

| Oblasť | Maximum | Podmienky hodnotenia |
| --- | --- | --- |
| Funkčnosť a vlastná logika | 3 b | 1 b: aspoň päť používateľských funkcií a funkčný hlavný scenár od začiatku do konca. 1 b za každé z dvoch doménových pravidiel: pravidlo funguje pri všetkých relevantných operáciách vrátane úprav údajov. |
| Objektový návrh | 3 b | 1 b: vhodný model, súvisiace entity a zapuzdrenie. 1 b: oddelenie používateľského rozhrania, aplikačnej logiky a ukladania údajov; odovzdávanie závislostí zvonka. 1 b: vlastné rozhranie alebo abstraktná trieda s aspoň dvoma reálne používanými implementáciami a polymorfným volaním. |
| Generiká, delegáty a udalosti | 2 b | 1 b: vlastný generický typ alebo metóda použité aspoň pre dva rôzne typy. 1 b: vlastná metóda prijímajúca delegát alebo vlastná udalosť s reálnym odberateľom. Samotné použitie `List<T>` a lambdy vo `Where` nestačí. |
| LINQ | 2 b | 1 b: používateľské filtrovanie, triedenie a projekcia údajov. 1 b: zmysluplný report využívajúci zoskupenie s agregáciou a údaje z viacerých súvisiacich entít. |
| Ukladanie údajov | 2 b | 1 b: správne uloženie a obnovenie údajov po reštarte. 1 b: zachovanie väzieb medzi údajmi a ošetrenie chyby pri čítaní alebo zápise. Môžete použiť JSON alebo databázu. |
| Asynchrónne programovanie | 2 b | 1 b: skutočná asynchrónna I/O operácia s async/await. 1 b: funkčné zrušenie vybranej operácie cez `CancellationToken`, vrátane odovzdania tokenu do podporovaných volaní a korektného ukončenia. |
| Overenie a odovzdanie | 2 b | 1 b: aspoň päť zmysluplných unit alebo integračných (integračné ak si trúfate vyskúšať, ak nie unit testy stačia) testov vlastnej logiky vrátane neplatných a hraničných vstupov. 1 b: úplné README, návod na spustenie, ukážkové údaje a mapa kritérií na príslušné miesta v kóde. |
| **Spolu** | **16 b** | |

### Spresnenie technických požiadaviek

- **Polymorfizmus:** dve implementácie môžu predstavovať napríklad rôzne cenové pravidlá alebo exportné formáty. Musia byť použiteľné cez spoločný kontrakt a aplikácia ich musí skutočne používať. Dedičnosť nemusíte zavádzať do dátových entít, ak tam nemá zmysel.
- **Generiká:** vytvorte užitočnú znovupoužiteľnú časť, napríklad exportér alebo dávkové spracovanie. Nevyžaduje sa vlastná implementácia frontu ani inej kolekcie.
- **Delegáty alebo udalosti:** postačuje splniť jednu z týchto možností. Príkladom je odovzdanie pravidla spracovania cez `Func`, prípadne udalosť oznamujúca zmenu stavu s odberateľom, ktorý na ňu reaguje.
- **LINQ:** report musí poskytovať používateľovi užitočný výsledok, napríklad využitie služieb podľa kategórie alebo celkové výdavky podľa mesiaca. Súvisiace údaje môžete prepájať cez LINQ spojenia alebo navigačné vlastnosti pri práci s databázou.
- **Async:** použite napríklad asynchrónne čítanie súboru, zápis, databázovú operáciu alebo HTTP požiadavku. Samotné pridanie `async`, použitie `Task.Delay` alebo obalenie synchrónneho I/O do `Task.Run` požiadavku nenahrádza.
- **Zrušenie operácie:** musí existovať spôsob, ako zrušenie vyvolať a predviesť. Operácia musí skončiť definovaným spôsobom a ponechať údaje v konzistentnom stave. Na ukážku môžete použiť väčšie vstupné údaje alebo riadené spomalenie testovacieho scenára.
- **Testy:** overujte správanie a pravidlá aplikácie. Testy jednoduchých getterov alebo samotnej funkcionality knižníc nenahrádzajú testy vlastnej logiky.

## 3. Hodnotenie zvoleného variantu – 4 body

Realizujte jeden z nasledujúcich variantov. Každá očíslovaná požiadavka má hodnotu 1 bod.

### Variant A: Console (voliteľne s WinForms alebo Avalonia)

Konzolovú aplikáciu môžete rozšíriť o grafické rozhranie vo WinForms alebo Avalonia. Konzolová aj grafická časť majú používať spoločnú aplikačnú logiku. Nižšie uvedené požiadavky môžete predviesť v konzole alebo v grafickom rozhraní; pri GUI zodpovedá menu alebo príkazom prehľadná navigácia a ovládacie prvky. Základné hodnotenie tohto variantu zostáva 20 bodov. S rozšírením vo WinForms alebo Avalonia môžete navyše získať najviac 5 bonusových bodov podľa kapitoly 4. Samotné pridanie grafického rozhrania na bonus nestačí.

1. **Ovládanie:** prehľadné menu alebo príkazy s nápovedou; hlavné funkcie sú dostupné používateľovi.
2. **Vstupy:** ošetrenie neplatných vstupov a možnosť návratu alebo opakovania vstupu bez pádu aplikácie.
3. **Výstupy:** čitateľné zoznamy, detail záznamu a report; používateľ môže zadávať filtre a spôsob triedenia.
4. **Dávkové spracovanie:** import alebo export viacerých položiek s výsledným súhrnom a informáciou o chybných položkách, ak sa vyskytnú.

### Variant B: ASP.NET Core API

1. **Endpointy:** konzistentné endpointy pre hlavné entity aj doménové operácie.
2. **HTTP kontrakt:** vhodné HTTP metódy a stavové kódy; samostatné vstupné a výstupné DTO.
3. **Validácia a chyby:** validácia na serveri a jednotné chybové odpovede vrátane neexistujúceho záznamu a konfliktu doménových pravidiel.
4. **Použiteľnosť API:** filtrovanie, triedenie a stránkovanie zoznamu; dokumentácia OpenAPI a pripravené ukážkové požiadavky na predvedenie hlavných scenárov.

Grafické používateľské rozhranie sa pri tomto variante nevyžaduje. Aplikáciu môžete predviesť pomocou pripravených HTTP požiadaviek alebo testovacieho klienta.

### Variant C: Blazor

1. **Obrazovky:** prepojené obrazovky zoznamu, detailu a vytvorenia alebo úpravy záznamu.
2. **Formuláre:** validácia vstupov a zrozumiteľné zobrazenie chýb. Doménové pravidlá musia byť overované aj v aplikačnej logike.
3. **Komponenty:** vlastný komponent použitý aspoň na dvoch miestach, s parametrami a komunikáciou s rodičovským komponentom.
4. **Stavy rozhrania:** korektné zobrazenie načítavania, prázdneho výsledku a chyby; ochrana pred opakovaným odoslaním počas spracovania.

Samostatné API nie je povinné. Blazor aplikácia môže podľa zvolenej architektúry používať aplikačné služby priamo.

## 4. Bonusové rozšírenie – najviac 10 bodov

Bonus je dostupný pre varianty API a Blazor a pre Console rozšírenú o WinForms alebo Avalonia. Vo všetkých prípadoch sa hodnotí po získaní aspoň 16 z 20 základných bodov, pri funkčnom hlavnom scenári aplikácie a po konzultácii s vyučujúcim.

Vyberte si jeden bonusový balík určený pre váš variant. Body z viacerých balíkov sa nesčítavajú:

- Console s WinForms alebo Avalonia: samostatný bonus A; päť požiadaviek po 1 bode, spolu najviac 5 bodov.
- API alebo Blazor: bonus B alebo C; päť požiadaviek po 2 body, spolu najviac 10 bodov.

Spoločné sú podmienky získania bonusu uvedené vyššie. Technické požiadavky a scenáre obhajoby sa riadia zvoleným balíkom. Samotné pridanie knižnice, konfigurácie alebo prázdneho grafického rozhrania nestačí.

### Bonus A: Desktopové rozšírenie vo WinForms alebo Avalonia (najviac 5 bodov)

Rozšírte konzolovú aplikáciu o plnohodnotné desktopové rozhranie vo WinForms alebo Avalonia. Tento balík má vlastné požiadavky; požiadavky bonusov B a C sa naň nevzťahujú. Konzolová aj desktopová časť musia zostať funkčné a používať spoločnú aplikačnú logiku.

| Body | Požiadavka |
| --- | --- |
| +1 b | Prepojené obrazovky a aktualizácia údajov: zoznam, detail a editor záznamu tvoria ucelený pracovný postup. Úprava alebo odstránenie sa správne prejaví vo všetkých otvorených súvisiacich pohľadoch bez reštartu aplikácie. |
| +1 b | Práca s rozpracovanými zmenami: editor umožňuje uloženie aj zrušenie úprav, zobrazuje chyby pri konkrétnych poliach a pri zatvorení alebo prechode na iný záznam upozorní na neuložené zmeny. Zrušenie úprav nemení uložené údaje. |
| +1 b | Responzívne spracovanie dlhšej operácie: počas importu, exportu alebo inej reálnej operácie zostáva okno ovládateľné, zobrazuje priebeh a umožňuje zrušenie. Ovládacie prvky rešpektujú stav operácie a po dokončení, chybe aj zrušení sa vrátia do správneho stavu. Aktualizácie GUI prebiehajú bezpečne na vlákne rozhrania. |
| +1 b | Vlastný opakovane použiteľný komponent: vytvorte komponent použitý aspoň na dvoch miestach aplikácie, napríklad výber súvisiacej entity alebo editor položiek. Musí mať nastaviteľné vstupy a oznamovať zmeny cez udalosti alebo väzby; nestačí skopírovaný formulár ani samotný štandardný ovládací prvok. |
| +1 b | Vrátenie a opakovanie úpravy (Undo/Redo): implementujte históriu aspoň troch po sebe nasledujúcich používateľských úprav vo vybranej časti aplikácie. Po Undo a novej úprave sa neplatná vetva Redo zruší. Rozhranie správne povoľuje a zakazuje príslušné akcie; ukladanie a zrušenie editácie majú jasne definované správanie. |

**Povinný scenár na obhajobu:** otvorte zoznam a detail, upravte záznam a predveďte aktualizáciu oboch pohľadov. Ukážte neplatný vstup, zrušenie editácie a upozornenie na neuložené zmeny. Spustite dlhšiu operáciu, počas nej pracujte s oknom a následne ju zrušte. Predveďte obe použitia vlastného komponentu a postupnosť úprav s Undo/Redo vrátane novej úpravy po Undo.

Bonus hodnotí desktopové správanie nad rámec základu: napríklad pri async sa v základe hodnotí samotná operácia a jej zrušenie, v bonuse ovládateľnosť okna, zobrazovanie priebehu a správne stavy GUI. Rovnaká základná funkcia sa samostatne druhýkrát neboduje. Automatizované GUI testy sa nevyžadujú; pripravte reprodukovateľný postup dema v README.

### Bonus B: Spoľahlivé spracovanie úloh na pozadí (API/Blazor, najviac 10 bodov)

Implementujte napríklad hromadný import, spracovanie súborov alebo tvorbu rozsiahleho reportu.

| Body | Požiadavka |
| --- | --- |
| +2 b | Úloha sa uloží do trvalého úložiska a spracuje na pozadí. Používateľ dostane identifikátor a môže sledovať jej stav. |
| +2 b | Funguje obmedzenie počtu súčasne vykonávaných úloh a zrušenie čakajúcej aj rozpracovanej úlohy. |
| +2 b | Po reštarte aplikácie sa nedokončené úlohy obnovia alebo bezpečne spustia znova. |
| +2 b | Opakovanie tej istej požiadavky ani opätovné spracovanie po chybe nevytvoria duplicitné výsledky. |
| +2 b | Pripravené a zdokumentované demonštračné scenáre pre súbeh, zrušenie a obnovu po prerušení. Pri obhajobe predvediete očakávané výsledky a vysvetlíte v kóde správu stavov úlohy, synchronizáciu a mechanizmus obnovy. |

**Povinný scenár na obhajobu:** počas spracovania úlohy sa aplikácia ukončí, znova spustí a zopakuje sa pôvodná požiadavka. Výsledok musí zostať konzistentný a bez duplicít. Pripravte aj ukážku zrušenia úlohy a dodržania limitu súbežného spracovania.

Zrušenie jednej bežnej asynchrónnej operácie zo základného hodnotenia samo osebe nestačí na bonus. Bonus hodnotí správanie celého systému úloh vrátane frontu, stavov, obnovy a opakovania.

### Bonus C: Súbežné úpravy viacerými používateľmi (API/Blazor, najviac 10 bodov)

Implementujte bezpečnú spoluprácu viacerých používateľov, napríklad pri rezerváciách, správe skladu alebo plánovaní úloh.

| Body | Požiadavka |
| --- | --- |
| +2 b | Prihlasovanie a kontrola vlastníctva alebo rolí na serveri. Používateľ nemôže vykonať nepovolenú úpravu ani priamym volaním operácie. |
| +2 b | Aplikácia odhalí úpravu zastaranej verzie záznamu a neprepíše novšie údaje potichu. Konflikt oznámi klientovi. |
| +2 b | Kľúčové doménové pravidlo platí aj pri súčasných požiadavkách, napríklad posledné miesto môže získať iba jeden záujemca. |
| +2 b | História zmien: pri úspešnej zmene údajov sa uloží, kto, kedy a ktorý záznam zmenil, vrátane pôvodných a nových hodnôt menených údajov. Zmena údajov aj záznam histórie sa uložia v jednej databázovej transakcii: buď sa uložia obe, alebo ani jedna. Históriu konkrétneho záznamu možno zobraziť cez API alebo v Blazore; prístup rešpektuje oprávnenia používateľa. |
| +2 b | Pripravené a zdokumentované demonštračné scenáre pre konflikt úprav, pokus o neoprávnený prístup a súťaž o posledný dostupný zdroj. Pri obhajobe predvediete očakávané výsledky a vysvetlíte v kóde detekciu konfliktov, kontrolu oprávnení a ochranu doménového pravidla pri súbehu. |

**Povinné scenáre na obhajobu:** dvaja používatelia súčasne upravia rovnaký záznam a súčasne sa pokúsia získať posledný dostupný zdroj. Aplikácia musí konflikt korektne vyriešiť a oznámiť. Predveďte aj odmietnutie neoprávnenej operácie a zosynchronizovanie klienta po obnovení spojenia.

Pri API postačuje pripravený testovací klient alebo skript. Pri Blazore predveďte správanie v dvoch nezávislých reláciách prehliadača.

Samotné prihlasovanie, pekný dizajn, nasadenie aplikácie alebo použitie ďalšej knižnice nie sú samostatným bonusovým balíkom.

## 5. Odovzdanie

Odovzdajte Git repozitár obsahujúci:

- Zdrojový kód aplikácie a všetky projektové súbory potrebné na zostavenie.
- Automatizované testy a návod na ich spustenie.
- Ukážkové údaje alebo postup na ich vytvorenie.
- Databázové migrácie alebo iný jednoznačný postup inicializácie úložiska, ak používate databázu.
- Súbor README.md podľa požiadaviek nižšie.
- Pri použití AI celú históriu promptov súvisiacich s projektom podľa pravidiel nižšie.
- Pri API ukážkové HTTP požiadavky alebo testovací klient.
- Pri bonuse demonštračné scenáre: východiskové údaje, presný postup krokov, očakávaný výsledok a odkazy na časti kódu, ktoré zabezpečujú dané správanie.
- Odovzvávať zásadne na vytvorený GitHub v organizácií - upresním dodatočne.

### Priebežný vývoj a práca s Gitom

Projekt vyvíjajte priebežne a iteratívne: postupne implementujte funkcie, overujte ich správanie a upravujte riešenie podľa zistených problémov a konzultácií.

- Commit aj push vykonávajte pravidelne počas celého vývoja, napríklad po dokončení ucelenej funkcie, opravy alebo pracovnej etapy.
- Používajte výstižné správy commitov, z ktorých je zrejmé, čo sa zmenilo.
- História repozitára musí zachytávať postupný vývoj. Jednorazové nahratie hotového projektu na konci nestačí.
- Posledný commit aj push odovzdávanej verzie vykonajte najneskôr 10. januára 2027 do 23:59 (slovenského času). Do tohto termínu musí byť odovzdávaná verzia dostupná vo vzdialenom repozitári; samotný lokálny commit nestačí.

### Použitie AI

Ak pri práci na projekte použijete AI nástroje, k odovzdaniu priložte celú históriu promptov súvisiacich s projektom, vrátane následných otázok, opráv a iterácií. Priložte exporty konverzácií alebo priebežne vedené záznamy v čitateľnom formáte, napríklad Markdown, TXT alebo PDF, do priečinka `docs/ai/` v repozitári. Nestačí iba výber ukážok alebo súhrn použitých promptov.

V README uveďte použité AI nástroje, na čo ste ich využili a odkaz na priloženú históriu. Ak ste AI nepoužili, uveďte to v README. Za správnosť odovzdaného riešenia zodpovedáte vy a musíte vedieť vysvetliť aj kód vytvorený s pomocou AI.

### Obsah README

README musí obsahovať:

- Účel aplikácie a zvolený variant.
- Hlavné funkcie a doménové pravidlá.
- Stručný opis architektúry a modelu údajov.
- Požiadavky a presný postup spustenia vrátane nastavenia úložiska a načítania ukážkových údajov.
- Postup spustenia testov.
- Scenár krátkeho dema, ktorý umožní overiť hlavné funkcie.
- Mapu hodnotiacich kritérií na kód, napríklad podľa nasledujúcej tabuľky.
- Známe obmedzenia a prípadný opis bonusového rozšírenia.
- Informáciu o použití AI a pri jej použití odkaz na celú históriu promptov v repozitári.

| Kritérium | Miesto v kóde | Ako ho overiť |
| --- | --- | --- |
| Polymorfizmus | Rozhranie, jeho implementácie a miesto volania | Scenár využívajúci obe implementácie |
| Vlastná generická časť | Typ alebo metóda a dve použitia | Ukážka použitia s dvoma typmi |
| Delegát alebo udalosť | Definícia, volanie alebo vyvolanie a odberateľ | Scenár preukazujúci správanie |
| LINQ report | Dotaz a miesto zobrazenia výsledku | Vstupné údaje a očakávaný výsledok |
| Async a zrušenie | Asynchrónna operácia a odovzdávanie tokenu | Spustenie a zrušenie operácie |
| Doménové pravidlá | Implementácia a príslušné testy | Platný, neplatný a hraničný prípad |

Tabuľku doplňte konkrétnymi názvami súborov, tried a metód vo vašom projekte. Uveďte aj ostatné kritériá relevantné pre zvolený variant a bonus.

## 6. Pravidlá hodnotenia

Súčasťou obhajoby môže byť malá úprava existujúceho pravidla alebo funkcie. Musíte vedieť vysvetliť odovzdaný kód, jeho návrh a správanie.

Pri hodnotení platí:

- Hodnotí sa iba kód zapojený do fungovania aplikácie. Nepoužívaná trieda alebo udalosť vytvorená len kvôli bodom sa nepočíta.
- Plný počet bodov za položku získate po splnení všetkých jej uvedených podmienok a preukázaní porozumenia.
- Rovnaká vlastnosť sa nehodnotí dvakrát. Jedna funkcia však môže preukázať rôzne schopnosti: napríklad export trvalý zápis, asynchrónne I/O aj ovládanie cez konzolu. Každý aspekt sa posudzuje podľa príslušného kritéria.
- Bonusové scenáre predvediete pri obhajobe podľa pripraveného postupu a vysvetlíte použité programátorské mechanizmy. Automatizované integračné testy sa nevyžadujú. Samotný opis bez funkčnej ukážky a vysvetlenia nestačí na bod za demonštračné scenáre.
- Console umožňuje získať plných 20 bodov, s rozšírením vo WinForms alebo Avalonia 20 + 5 bodov. API a Blazor umožňujú získať 20 + 10 bodov pri splnení bonusových podmienok. Bonusy za rôzne technológie sa nesčítavajú.
- Bez odprezentovania projektu je možné získať maximálne polovicu z celkového hodnotenia, bonusové body nie je mozné bez konzultácie získať vôbec.
