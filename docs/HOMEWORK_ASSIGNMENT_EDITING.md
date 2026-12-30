# PLUS 5 — Phase 12.2 · Izrada i uređivanje domaće zadaće (8.2)

**Phase 12.2 — FINAL LOCKED — SA odobreno 2026-12-30** · [Implementacija i dokazi](summaries/PHASE_12.2_HOMEWORK_ASSIGNMENT_EDITING_SUMMARY.md)

**G1–G7 — SA APPROVED.** Obvezujuće odluke unesene su u ovaj dokument i ADR-0040.
SA je 2026-12-29 odobrio implementaciju G1–G7. SA je 2026-12-30 prihvatio implementaciju, migraciju i vizualne dokaze.
Phase 12.1 ostaje FINAL LOCKED, a za 12.3 otvoren je samo dokumentacijski gate.

## Cilj i izvori

Učitelj prije dodjele mora moći provjeriti kome zadaje, što će učenik dobiti, zašto i do kada.
Spremanje nacrta i aktivacija imaju različite učinke. Rezultat aktivacije je jedna
dodjela u [8.1](source_specs/8.1_Pregled_domacih.md) s fiksnim primateljima i pojedinačnim identitetima radova.

- [8.0](source_specs/8.0_Domace_zadace.md), [8.2](source_specs/8.2_Nova_domaca_zadaca.md) i
  [8.3](source_specs/8.3_Detalj_domace_zadace.md) određuju tok i granicu faze. Pregledani su
  izvorni učiteljski DOCX „8.2 Nova domaća zadaća” i obje PNG varijante iz mape 8.2.
- [12.1 FINAL LOCKED](HOMEWORK_OVERVIEW.md), SA-12-01–07 i [ADR-0039](DECISION_LOG.md#adr-0039--homework-overview-and-operational-queues)
  određuju vlasništvo, identitet, verzije, vremena i brojače. [Sažetak 12.1](summaries/PHASE_12.1_HOMEWORK_OVERVIEW_SUMMARY.md)
  bilježi postojeću implementaciju.
- [Grupe](GROUP_FOUNDATION.md), [završetak sata](LESSON_CLOSURE.md) i [povijest sata](SESSION_HISTORY.md)
  određuju članstvo, izvorni prijedlog i povijesni opseg.
- [Biblioteka](MATERIAL_LIBRARY.md), [dijeljenje](MATERIAL_SHARING.md), [verzije zadataka](ASSESSABLE_TASK_METADATA.md),
  [komponente znanja](KNOWLEDGE_COMPONENT_MODEL.md) i [Evidence](EVIDENCE_EVENT.md) određuju
  granice korištenja sadržaja. [Sigurnost](SECURITY_ENGINEERING_STANDARD.md) i
  [dizajn](DESIGN_SYSTEM_ALIGNMENT.md) vrijede i za editor.

### Izvorni paket 8.2

| Pregledani izvor | SHA-256 |
| --- | --- |
| 8.2 Nova domaća zadaća - izradi vlastitu domaću zadaću.png | `B683E98C97FD4EFF977E1D7044357D68CCAB7D8BE992CD545788D27F672C0896` |
| 8.2 Nova domaća zadaća.docx | `6E1EF117C55D7E9FB454E91599E76CBB9E9502D9CD7202B8246B75AD4DFCDD75` |
| 8.2 Nova domaća zadaća.png | `E3AFAD5EB5D35BA94FE816D72BE9D3D9FB015E48F11FFD206F1FF846D450339F` |

## Kako 12.2 proširuje zaključanu 12.1

| Postojeća zaštita | Primjena u 8.2 |
| --- | --- |
| [Domena](../backend/src/Plus5.Domain/Homework/HomeworkAssignment.cs) i [EF](../backend/src/Plus5.Infrastructure/Persistence/HomeworkConfigurations.cs) traže naslov i pozitivnu reviziju. | Za spremanje nacrta dovoljan je naslov. G1 i G7 vrijede za sve naredbe. |
| [SQL 12.1](../backend/src/Plus5.Infrastructure/Persistence/Migrations/20261226140235_AddHomeworkOverview.cs) štiti vlasnika, grupu, izvor i vrijeme nastanka. Draft nema operativni rok ni vrijeme dodjele. | G1 zahtijeva novi ID za drugi kontekst. G6 razdvaja planirani rok i stvarni rok. |
| Primatelji se mijenjaju samo u Draftu. Prazan identitet rada pripada aktiviranoj dodjeli. | G2 i G3 definiraju redoslijed unutar iste transakcije bez zaobilaženja SQL zaštita. |
| [Teacher API](../backend/src/Plus5.Api/HomeworkEndpoints.cs) nudi pregled i opcije nad postojećim dodjelama. | Odabir primatelja za izradu treba raditi i kad učitelj još nema nijednu dodjelu. |
| [Pregled 8.1](../frontend/src/homework/HomeworkPage.tsx) čita stvarne brojače. | Poslije commita ponovno dohvatiti pregled. Nema lokalnog povećanja broja predanih radova. |

## G1–G7 — obvezujuće odluke za Phase 12.2

[Sažetak odluka](OPEN_QUESTIONS.md#phase-122--homework-assignment-creation--editing) i
[ADR-0040](DECISION_LOG.md#adr-0040--homework-assignment-creation-and-editing) bilježe SA odobrenje.
Za 8.2 vrijede sljedeća pravila i sve postojeće zaštite iz 12.1.

### G1 — Izrada, nacrti i dupliciranje

| Akcija | Učinak |
| --- | --- |
| Otvori novu formu | Bez stvaranja SQL retka. |
| Spremi nacrt | Stvara privatni `Draft` s naslovom. Dopušteno je izostaviti učenike, sadržaj, materijal i rok. Bez operativnog roka i predaja. |
| Uredi nacrt | Isti ID, provjera `ExpectedRevision` i povećanje revizije. Sadržaj, planirani rok i primatelji mogu se mijenjati unutar fiksnog konteksta. |
| Dodijeli odmah | Učitelj prolazi pregled i potvrdu bez prethodnog zasebnog spremanja nacrta. Vrijedi cijeli G2. |
| Dupliciraj | Iz bilo kojeg autoriziranog stanja nastaje novi privatni `Draft` s novim ID-om. Izvornik i njegova revizija ostaju očuvani. |
| Odustani | Čuva posljednje spremljeno stanje. Za nespremljene promjene ponuditi nastavak uređivanja ili odbacivanje promjena i povratak na 8.1. |

Server prije upisa provjerava stvarni naslov (1–200 znakova nakon uklanjanja rubnih razmaka),
cilj do 1.000 znakova, učeničke upute do 10.000 znakova i do 20 sadržajnih referenci po dodjeli.
Nepotpuna polja razlikuju se od nevaljanih vrijednosti. Nedostupna referenca mora biti vidljiva
kao problem uz izričitu odluku učitelja o uklanjanju ili zamjeni. Spremanje je ne smije tiho ispustiti.

Kopija prenosi naslov, cilj, učeničke upute i ponovno autorizirane reference sadržaja u izvornom
redoslijedu. Primatelji, grupa, izvorni sat, rok, predaje, rezultati, Evidence i izvorni audit ostaju
na izvorniku. Kopiranje ima vlastitu potvrdu operacije i audit. Za promjenu grupe ili izvornog
sata spremljenog nacrta učitelj mora stvoriti novi nacrt. Vlasnik uvijek proizlazi iz sesije.

### G2 — Pregled i atomska aktivacija

Prije potvrde učitelj mora vidjeti sadržaj, broj i identitet primatelja, rok ili izričito stanje
bez roka te točne verzije materijala i zadataka. Server vraća reviziju i potvrdu
(`confirmation token`) vezanu uz učitelja, kontekst i cijeli pregledani sadržaj. Kod novog obrasca
pregled predstavlja još nespremljenu namjeru, bez poslovnog SQL zapisa. Kod spremljenog nacrta
potvrda obuhvaća i ID te stvarnu reviziju. Promjena nakon pregleda zahtijeva novi pregled i potvrdu.
Potvrda ne zamjenjuje provjere ovlasti i aktualnog stanja.

Za novu, još neizvršenu naredbu nakon G7 server unutar **jedne SQL transakcije**:

1. Utvrđuje vlasnika, `Draft` i očekivanu reviziju. Pri neposrednoj dodjeli unutar iste transakcije
   nastaje novi nacrt iz potvrđenog zahtjeva. Ponovno provjerava podudarnost s pregledom.
2. Provjerava naslov, sadržaj, redoslijed i sve točne verzije prema G4.
3. Provjerava primatelje, grupu, članstvo i eventualni održani sat prema G3 i G5.
4. Određuje autoritativni `AssignedAtUtc`, provjerava UTC rok i uspoređuje ga s pregledom prema G6.
5. Dok je dodjela još nacrt, usklađuje jedinstvene parove dodjela–učenik s točno potvrđenim skupom
   i priprema zaključane reference sadržaja.
6. Prelazi u `Active` uz vrijeme dodjele, operativni rok i novu reviziju. Time SQL zamrzava primatelje.
   Zatim unutar iste transakcije osigurava **točno jedan** logički `HomeworkSubmission` po primatelju.
   Ovaj redoslijed poštuje postojeći SQL uvjet da predaja pripada aktivnoj dodjeli.
7. Upisuje audit i minimalnu potvrdu operacije. Jedan commit potvrđuje cijeli rezultat.

Pogreška i na zadnjem upisu vraća prethodno spremljeno stanje. Izravna dodjela pri grešci ne
ostavlja nacrt. Prazan identitet rada nema vrijeme predaje ili pregleda. Za N primatelja 8.1
Prikazuje jednu dodjelu s 0/N. Uspjeh se prikazuje tek nakon commita i povratka na `/homework`
uz svježe podatke servera. Aktivacija nema učinke slanja ni ocjenjivanja.

### G3 — Odabir primatelja i povijesni skup

| Opseg | Pravilo pri aktivaciji |
| --- | --- |
| Samostalno, bez grupe | Točno jedan aktivni učenik učitelja. Aktivni bivši član grupe može dobiti samostalnu dodjelu. |
| Cijela grupa | Jedna autorizirana grupa i eksplicitno potvrđeni popis svih aktualnih dopuštenih članova. |
| Podskup | Jedan ili više odabranih aktivnih članova iste grupe. Jedan član u tom kontekstu zadržava grupni opseg. |
| Nedopušteno | Prazan skup, arhivirani učenik, bivši član prikazan kao aktualan član, više grupa ili više učenika bez zajedničkog grupnog konteksta. |

Nacrt pamti konkretan izbor `StudentId`. „Cijela grupa” je pomoć pri odabiru. Pri potvrdi se
ponovno provjerava vremenski važeće članstvo prema 2.3. Promjena članstva nakon pregleda vraća
konflikt i zahtijeva novi pregled. Server ne dodaje nove učenike niti prešutno izbacuje odabrane.
Zamrznuti skup ostaje isti nakon kasnijeg ulaska, izlaska ili arhiviranja. Individualni i grupni
brojači slijede SA-12-02. Za dodjelu sa sata dodatno vrijedi G5.

**Primjer:** na satu su bili A i B, a sada su u grupi B i C. Za vezanu grupnu dodjelu dopušten
je B. C je izvan snimke sata. A može dobiti samostalnu individualnu dodjelu ako je aktivan.
Učitelj mora vidjeti i potvrditi stvarni skup. Višestruki odabir iz `1 DOCX-a i glavnog PNG-a
ograničen je na jednu grupu.

### G4 — Sadržaj, cilj, KC i vezivanje verzija

| Oblik | Uvjet dodjele |
| --- | --- |
| A · Tekstualna ili offline | Naslov i smislene upute za učenika, primjerice „Riješi zadatke 12–20 u bilježnici.” Materijal, procjenjivi zadatak, KC i bodovanje nisu obvezni. Prazna biblioteka ili KC katalog ne blokiraju ovaj oblik. |
| B · Materijali | Jedan ili više dopuštenih materijala u zadanom redoslijedu s točnim `MaterialVersionId`. Mogu biti bez digitalnog ocjenjivanja. |
| C · Procjenjivi zadaci | Postojeći valjani `AssessableTaskVersion` i njegov zaključani KC mapping unutar točne verzije materijala. Vrijede obvezni podaci iz Phase 6.5. |

Pedagoški cilj može biti slobodan tekst. Za običnu offline vježbu je opcionalan. Oznake dodjele
ne nadjačavaju zaključane veze zadatka. KC je obvezan samo gdje ga zahtijeva postojeći ugovor
procjenjivog zadatka. Digitalni Quick Check koristi postojeću verziju i poslužiteljsku definiciju
točnog odgovora. Editor 8.2 ne omogućuje prepisivanje ključa, novi tip odgovora ni izvršavanje rada.

- Dostupni su vlastiti materijali i vlastite autorizirane kopije. Izravno dijeljeni materijal
  ostaje izvan odabira za Homework čak i ako učitelj ima pravo uporabe u Lesson tijeku. Grant `Use` iz 6.8 ne proširuje se na Homework.
- Pri odabiru i spremanju čuvaju se točni identifikatori i redoslijed. Učitelj može pregledati
  odabranu verziju. Pri aktivaciji server ponovno provjerava vlasništvo, dostupnost, pripadnost
  zadatka verziji materijala i valjanost mapiranja. Aktivacija zaključava potvrđene reference.
- Nova verzija ne zamjenjuje odabranu. Povučena, arhivirana ili nedostupna verzija blokira
  aktivaciju i traži novi odabir. Zadatak dostupan samo u nacrtu ne može se aktivirati.
  Povijesni rad zadržava svoj sadržaj i izvorne odgovore.
- „Izradi vlastitu” koristi postojeći tijek 4.3/7.5 putem navigacije uz zaštitu promjena.
  U 8.2 nema zasebnog editora, novih tipova, hintova, bodovnih politika, automatskih preporuka,
  randomizacije ili opcija bez izvršnog ugovora. Upute su odvojene od nastavničkih kriterija.

### G5 — Ručno zadavanje i održani sat

Ručna dodjela nema obvezan izvor. Prijedlog `LessonClosure.HomeworkSuggestionText` ostaje
Privatan tekst. Učitelj može iz 6.5 nakon završetka ili iz 7.2 otvoriti 8.2 s opcionalnim
`SourceLessonSessionId`. Veza s održanim satom dopuštena je i kad prijedlog ne postoji.
Samo zasebna izričita akcija učitelja smije kopirati prijedlog u učeničke upute. GET, završetak
sata i otvaranje forme sami ne stvaraju dodjelu. Privatne bilješke, follow-up, odgovori, pokušaji,
ocjene i Evidence ostaju izvan kopije. Status follow-upa se ne mijenja.

Server provjerava vlasnika, stanje održanog sata i povijesni skup sudionika pri spremanju veze,
pregledu i aktivaciji. Svi primatelji moraju biti u izvornoj snimci uz aktualna pravila G3.

| Kada je sat poništen | Posljedica |
| --- | --- |
| Prije aktivacije | Već spremljeni nacrt ostaje sačuvan, aktivacija s tim izvorom blokirana. Učitelj može duplicirati u samostalni nacrt s novim ID-om i bez izvorne veze. |
| Nakon aktivacije | Dodjela, primatelji, povijest i izvorna veza ostaju očuvani. 8.1 prikazuje oznaku poništenog sata. |

### G6 — Rokovi i uređivanje nakon aktivacije

| Stanje | Sadržaj | Rok | Primatelji |
| --- | --- | --- | --- |
| Draft | Urediv | Neobvezan planirani rok | Uredivi unutar nepromjenjivog konteksta |
| Active bez predaje | Zaključan | Uz razlog i audit | Zaključani |
| Active s predajama | Zaključan | Uz razlog i audit | Zaključani |
| Closed ili Cancelled | Zaključan | Zaključan | Zaključani |

Sadržaj, redoslijed, verzije i primatelji zaključavaju se pri aktivaciji, prije prve predaje.
Za sadržajnu promjenu učitelj stvara novu dodjelu. Promjena nema retroaktivan utjecaj na stari rad.
Closed i Cancelled ostaju terminalni i mogu biti izvori za kopiju prema G1.

- Planirani rok u nacrtu čuva se zasebno. Pri aktivaciji rok može izostati, inače mora vrijediti
  `DueAtUtc > AssignedAtUtc`. Ponovno provjeriti planirani rok u trenutku dodjele.
- Unos i prikaz koriste `Europe/Zagreb`. Server pohranjuje UTC. Primjerice, 29. ožujka 2026.
  u 02:30 ne postoji i zahtijeva novi unos. Za 25. listopada 2026. u 02:30 učitelj odabire
  +02:00 ili +01:00, odnosno 00:30 ili 01:30 UTC.
- Dok je dodjela Active učitelj može produžiti, skratiti ili ukloniti rok uz obvezan razlog.
  Zasebna operacija čuva SQL uvjet za svaki zadani rok. Audit sadrži staru i novu vrijednost,
  razlog, učitelja, vrijeme i novu reviziju. Povijest mora biti vidljiva ovlaštenom učitelju.
- Novi rok vrijedi za buduće predaje i trenutačni operativni pregled. Već potvrđene predaje
  čuvaju tadašnju pravodobnost i izvorni trenutak. Ne računati povijesnu pravodobnost
  usporedbom stare predaje samo s posljednjim rokom. Sačuvati sljedivost do tada važećeg roka
  na granici s 12.3, bez evidentiranja stvarnog primitka rada u 12.2.

### G7 — Idempotentnost, konkurentnost i sigurnost

Za svaki upis server provjerava `OperationId` i `ExpectedRevision`. Vlasnik proizlazi iz interne
Teacher sesije, i pri prijavi preko Googlea. Promjena načina prijave ne mijenja interni identitet učitelja. Za postojeći objekt primjenjuje se njegova revizija,
za kopiju revizija izvornika. Nova dodjela nema prethodno spremljenu reviziju. Pregled iz G2
mora vezati i izravnu dodjelu uz potvrđeni sadržaj. Potvrda pregleda i ključ operacije imaju
različite svrhe.

| Situacija | Obvezno ponašanje |
| --- | --- |
| Učitelj ponovi istu operaciju s istim ključem i istim kanonskim zahtjevom | Nakon ponovne autentikacije i provjere trenutačnih prava i vlasništva vratiti izvorni rezultat. Ne ponavljati učinke ni audit uspjeha. |
| Isti ključ uz izmijenjen sadržaj | `409` bez upisa. Promjena redoslijeda odabranih sadržaja mijenja namjeru. |
| Zastarjeli ExpectedRevision za novu naredbu | `409` bez prepisivanja. Učitelj može ponovno učitati aktualno stanje. |
| Paralelno spremanje i aktivacija istog nacrta | Samo jedna naredba može uspjeti na istoj reviziji. |
| Ponavljanje dupliciranja | Jedan novi nacrt. Ponovljena aktivacija ne stvara nove identitete predaja. |
| Ponavljanje nakon gubitka ovlasti | Odbiti prije vraćanja spremljenog rezultata, bez otkrivanja podataka drugog učitelja. |

Nakon provjere ovlasti prepoznati potvrđeno ponavljanje prije odbijanja već potrošene revizije.
Zapis operacije vezati uz učitelja, vrstu naredbe, identitet, reviziju i kanonski sadržaj zahtjeva.
U zapisu operacije čuvati samo minimalne identifikatore i podatke potrebne za prepoznavanje zahtjeva.
Potvrda operacije ne sadrži privatni tekst. Retencija se odnosi na evidenciju operacije, a ne na trajanje tokena pregleda. Minimalna retencija je **90 dana**. Audit se čuva dulje prema
budućem GDPR ugovoru. Nakon isteka zaštitu i dalje pružaju revizija i SQL ograničenja jedinstvenosti.
Ne obećavati trajno prepoznavanje stare namjere samo na temelju ključa.

### Primjeri za kratki SA pregled

| Scenarij | Očekivani rezultat |
| --- | --- |
| Naslov i upute za bilježnicu, bez KC-a i materijala | Nacrt se može spremiti. Za dodjelu učitelj još potvrđuje primatelje i pregled, a rok može izostaviti. |
| Spremljen nacrt bez grupe, učitelj naknadno bira grupu | Novi identitet prema G1. Nema UPDATE-a izvornog grupnog konteksta. |
| Nakon pregleda odabrani učenik napusti grupu | Konflikt i obnovljeni pregled. Nema automatskog izbora zamjene, aktivnih primatelja ni djelomičnog upisa. |
| Aktivacija uspije, odgovor se izgubi i isti zahtjev stigne opet | Nakon provjere prava vratiti potvrđeni ID i reviziju čak i ako je aktivacijom potrošena revizija iz zahtjeva. |
| Potvrđena predaja u 17:00 uz tadašnji rok 18:00. Učitelj poslije skrati rok na 16:00 istog dana, nakon vremena dodjele. | Ranija predaja ostaje pravodobna. Novi rok određuje buduće predaje. Povijest prikazuje oba roka i razlog. To je uvjet kompatibilnosti s budućim pregledom u 12.3. |

## Ugovor operacija i podataka

| Namjera | Ulaz i poslužiteljska provjera | Potvrđeni učinak |
| --- | --- | --- |
| Otvaranje, opcije i pregled | Teacher, autorizirani kontekst, dostupne opcije i verzije | Ograničena privatna projekcija. Pregled G2 vraća reviziju i potvrdu, bez aktivacije ili dodjele. |
| Spremanje novog nacrta ili izmjena postojećeg | G1, G3–G5, planirani rok, G7 | Novi ili postojeći ID, Draft, aktualna revizija i potvrđeno stanje uređivanja. |
| Dupliciranje | Izvorni ID, revizija i ponovna provjera sadržaja | Novi Draft prema G1, bez izmjene izvornika. |
| Dodjela iz nacrta ili neposredna dodjela | Potvrda pregleda, ista namjera, verzije, primatelji, rok i G7 | Jedna Active dodjela, revizija, vrijeme, opcionalni rok i N logičkih identiteta predaje. |
| Izmjena aktivnog roka | ID, revizija, novi rok ili uklanjanje, razlog i G7 | Nova revizija, vidljiva povijest i osvježen pregled 8.1. |

Sva čitanja i upisi zahtijevaju Teacher ovlasti. Prije pretrage, brojanja, opcija, dupliciranja,
pregleda, upisa i ponavljanja provjeriti vlasništvo na serveru. Za svaki upis vrijede CSRF,
audit, server-side validacija i ograničene veličine podataka. Primijeniti `no-store`, privatnost
i isti `404` za tuđi i nepostojeći resurs. Bez imena učenika, odgovora, bilješki, ključeva
odgovora, uputa ili tokena u URL-u, logovima i telemetriji. Ponovno provjeriti autorizaciju
svakog ID-a. Upute za učenika ne smiju sadržavati privatni ključ odgovora ili učiteljeve bilješke.

### Aditivna pohrana i zaštita povijesti

- Proširiti postojeći `HomeworkAssignment` za nacrt, sadržaj, planirani rok i uređene reference.
  Koristiti postojeće `HomeworkAssignmentRecipient` i `HomeworkSubmission`, jedinstvene parove,
  Teacher FK, zaštitu članstva, provjeru izvora i `Revision`. Bez paralelnog agregata.
- Odvojeno sačuvati povijest roka, audit naredbi i potvrde operacija. SQL mora štititi zamrznute
  primatelje, točne veze i zabranu naknadnog prepisivanja aktivnog sadržaja. Pravila iz 12.1
  ostaju na snazi. Za dokazani tehnički sukob traži se zasebna SA odluka prije promjene.
- Aditivna migracija mora očuvati sve retke, postojeće ID-eve, status, upućivanja i povijesne
  trenutke. Nema izmišljanja sadržaja, primatelja ili predaja, produkcijskog seeda ni popravaka
  zaključanih migracija. Prazna baza ostaje valjana. MIG-12.1-01 ostaje CLOSED.
  Generator idempotentne skripte ne mijenja se u ovoj fazi.

## Ekran 8.2 i vizualni acceptance

Za izradu koristiti glavni PNG za primatelje, biblioteku, rok, cilj, upute i živi pregled.
Drugi PNG opisuje tijek vlastitog materijala. U 12.2 otvara se postojeći editor iz 4.3/7.5.
Zaključane odluke i [DS](DESIGN_SYSTEM_ALIGNMENT.md) određuju dostupne funkcije i izgled.

- Ulazi iz 8.1 preko nove dodjele, nacrta i dupliciranja te izričit ulaz iz 6.5 ili 7.2.
  Akcije jasno razlikuju „Spremi nacrt”, „Dodijeli” i „Dupliciraj”. Izlaz „Odustani” štiti promjene.
- Pregled navodi točne učenike, broj, sadržaj, verzije i rok. Izmjena poništava prethodnu potvrdu.
  Kod promjene članstva prikazati razliku i tražiti novi pregled. Kod nedostupne reference
  sačuvati izbor vidljivim i ponuditi zamjenu. Korisnik mora moći nastaviti nakon konflikta.
- Prikazati učitavanje, praznu biblioteku, nedostupnost, grešku, ponavljanje i nespremljene izmjene.
  Nakon commita vratiti se na 8.1. Na mobilnom prikazu zadržati čitljiv slijed koraka. Akcije
  su ispod profila. Nema vodoravnog prelijevanja ni preklapanja.
- Prikaz sa slike o automatskoj vidljivosti, podsjetnicima i obavijestima čeka zasebno odobrenje
  prema SA-12-07. Bez simulacije slanja, automatske promjene follow-upa ili učeničkog računa.

## Ciljana validacija implementacije

| Obvezna provjera | Kriterij prihvata |
| --- | --- |
| Backend i autorizacija | Release i ciljani testovi izrade, uređivanja, kopije, pregleda, aktivacije i promjene roka. Teacher, tuđi ID, CSRF, revizija, granice polja, privatni odgovor i audit. |
| Stvarni SQL | U grupi A/B/C odabir A i B daje 0/2 i dvije prazne predaje. Greška pri zadnjem upisu vraća cijelu operaciju. Izravna dodjela pri grešci ne ostavlja nacrt. Dvije kartice, ponovljena kopija, izmijenjeni zahtjev i izgubljeni odgovor čuvaju jedinstvenost. |
| Primatelji i sat | Promjena članstva nakon pregleda traži novu potvrdu. Nakon aktivacije ostaje 0/2. Testirati arhivu, bivšeg člana, jednog učenika u grupi, prazan skup, povijesnog sudionika, poništenje prije i poslije aktivacije te eksplicitno preuzimanje prijedloga. |
| Verzije i prava | Odbiti tuđu verziju, dijeljeni materijal bez vlasništva, nedopuštenu kopiju, neusklađene verzije materijala i zadatka, povučeni sadržaj i Task u nacrtu. Novi broj verzije ne zamjenjuje odabir. Dokazati offline rad bez KC-a i očuvanje izvornog odgovora. |
| Rok i povijest | Testirati prazni rok, jednakost pri aktivaciji, oba DST ruba, izmjenu s razlogom i bez njega, zatečenu pravodobnost i zaključan sadržaj Active i terminalnih stanja. |
| Migracije | Nadogradnja baze 12.1 uz provjeru postojećih podataka, prazna baza, stvarni SQL apply, idempotentni replay, EF drift i SQL invarijante. |
| Frontend i arhitektura | Ciljani testovi editora, oporavak nakon konflikta i 8.1 → 8.2 → 8.1. Arhitekturne provjere za zahvaćene granice. |
| Vizualni dokaz | Stvarna prijava, API i SQL, jedna desktop i jedna mobilna snimka. Usporedba s 8.2, bez grešaka preglednika, horizontalnog prelijevanja i preklapanja s profilom. |

Široka regresija zahtijeva zaseban rizik ili nalog. Docker provjera i dependency audit ostaju
izvan opsega bez relevantnih promjena. Ovaj dokumentacijski korak traži samo `git diff --check`.

## Granice i sljedeća odluka

12.3 ima zaseban gate za stvarnu predaju, verzije rada, doradu, pregled, ocjenjivanje i lifecycle.
12.2 ne registrira rad, ne mijenja rezultate ili status follow-upa, ne šalje obavijesti i ne otvara
Student ili Guardian pristup. Nema generiranja Evidencea, promjene Masteryja ili novih AI funkcija.
`SEC-MAINT-001` i GDPR production readiness ostaju zasebne produkcijske prepreke.

**SA 2026-12-29:** TECH-12.2-01–03 obvezuju provedbu G2, G6 i G7. Potvrda pregleda mora imati zaštitu integriteta i ograničeno trajanje. Aktivacija i svi identiteti predaja dijele jedan commit. Promjena roka čuva tadašnju pravodobnost već potvrđenih predaja.
