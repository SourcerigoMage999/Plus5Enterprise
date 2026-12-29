# PLUS 5 — Phase 12.1 Pregled domaćih zadaća (8.1)

**FINAL LOCKED — SA odobreno 2026-12-29** · [Sažetak](summaries/PHASE_12.1_HOMEWORK_OVERVIEW_SUMMARY.md) · [Vizualni dokazi](visual-acceptance/phase-12.1/README.md)

**SA CONTRACT APPROVED / DOCUMENTATION GATE PASSED — SA-12-01–07 prihvaćeni.** Minimalni persistence je odobren kao
tehnički preduvjet za Teacher read-only pregled. [ADR-0039](DECISION_LOG.md#adr-0039--homework-overview-and-operational-queues)
i [registar odluka](OPEN_QUESTIONS.md#phase-121--pregled-domacih-zadaca) određuju granice podfaza.

## Izvori i autoritet

- [8.0 Modul](source_specs/8.0_Domace_zadace.md), [8.1 Popis](source_specs/8.1_Pregled_domacih.md),
  [8.2 Izrada](source_specs/8.2_Nova_domaca_zadaca.md) i [8.3 Detalj](source_specs/8.3_Detalj_domace_zadace.md).
- Pregledani su učiteljski DOCX izvori 8.1–8.3 iz `Za programera - novo/UČITELJ/8.0 Domaće zadaće/`.
  Izvor za layout je `8.1 Pregled domaćih zadaća/8.1 Pregled domaćih zadaća.png` uz
  [DS-001](DESIGN_SYSTEM_ALIGNMENT.md). Slika određuje raspored, dok SA pravila u nastavku
  određuju tabove, dostupne akcije i operativne podatke.
- [Završetak sata § SA-10.5-05](LESSON_CLOSURE.md#sa-105-05--notes-homework-follow-up-and-history-72),
  [povijest sata 7.2](SESSION_HISTORY.md), [autentifikacija](AUTHENTICATION_REQUIREMENTS.md),
  [grupe](GROUP_FOUNDATION.md), [verzije zadataka](ASSESSABLE_TASK_METADATA.md),
  [Evidence](EVIDENCE_EVENT.md), [metadata](EVIDENCE_METADATA.md) i [Mastery](MASTERY_READINESS.md).

## SA-12-01 — Izvor i minimalna SQL shema

Jedan red na 8.1 predstavlja jednu stvarnu dodjelu. U produkciji novi Teacher dobiva prazno
stanje. Za razvoj i acceptance služe izolirani SQL fixturei sa sintetičkim podacima kroz iste
domenske i relacijske invariante. Phase 12.1 uvodi tri cjeline, njihove indekse, migraciju
i čitanje. Pisanje kroz javni API počinje u odgovarajućim odobrenim podfazama.

| Cjelina | Autoritativni podaci i integritet |
| --- | --- |
| `HomeworkAssignment` | Stabilan ID, vlasnik Teacher, naslov, izvor s opcionalnim `SourceLessonSessionId`, kontekst grupe kad postoji, lifecycle, UTC vremena nastanka, dodjele i promjene stanja, opcionalni rok i revizija. |
| `HomeworkAssignmentRecipient` | Jedinstven par dodjela–učenik pod istim vlasnikom. Čuva odabranog učenika i izvorni kontekst dodjele. Aktivirani skup je fiksan. |
| `HomeworkSubmission` | Najviše jedan stabilan identitet po paru dodjela–učenik. Veza vodi na konkretnog primatelja. Vrijeme predaje i učiteljeva potvrda pregleda odnose se na aktualnu verziju. |

SQL mora zaštititi vlasništvo, jedinstvenost parova, pripadnost predaje primatelju, dopuštena
stanja i vremenske ovisnosti. Povijesne veze čuva restriktivno brisanje. Operativne oznake i
brojači izvode se iz spremljenih činjenica. Tablice budućih pokušaja, odgovora, ocjena i
auditiranih događaja predaje/pregleda pripadaju 12.3. Buduće verzije dijele isti logički identitet
predaje kroz append-only audit ili istovrijednu sljedivu povijest.

## SA-12-02 — Primatelji i privatnost

Individualna dodjela, grupa i odabrani podskup grupe pri aktivaciji zamrzavaju točan skup
`StudentId` primatelja. Aktivacija traži barem jednog primatelja. Za pojedinačnu dodjelu
vrijedi jedan odabrani učenik. Naknadni dolasci i odlasci u grupi čuvaju izvorni nazivnik.
Arhiviranje učenika ili grupe zadržava povijesnu dodjelu. Grupni filtar koristi spremljeni
grupni kontekst. Učenički filtar ograničava predaje, oznake i brojače na odabranog primatelja,
uključujući njegov grupni rad. Oznaka jasno razlikuje individualni i grupni opseg.

Server čita Teacher ID iz autentificirane sesije. Owner scope primjenjuje prije učitavanja
redaka, pretrage, opcija, brojača, statistike i rokova. SQL relacije štite dodjelu, učenika,
grupu i sat istog vlasnika. Pristup iz inicijalnog filtra učenika ili grupe ponovno se provjerava.
Nepostojeći i nedostupni ID imaju jednaki privacy-safe `404`. Privatni odgovori nose
`Cache-Control: no-store`. Popis sadrži samo nužne operativne podatke. Privatni odgovori,
slobodne bilješke, rubrike, kontakt podaci i skriveni rezultati ostaju izvan odgovora i agregata.
Imena učenika ostaju izvan logova, telemetrije i neovlaštenog cachea.

## SA-12-03 — Podrijetlo, verzije i promjene

`LessonClosure.HomeworkSuggestionText` iz 6.5 ostaje neobvezan privatni prijedlog prikazan
i na 7.2. Sam završetak, follow-up i povijesni GET daju nula dodjela, rokova i predaja.
U 12.2 učitelj izričito bira stvaranje dodjele ručno ili iz 6.5/7.2. Opcionalni
`SourceLessonSessionId` upućuje na stvarni autorizirani održani sat. Svi primatelji vezane
dodjele pripadaju njegovu povijesnom participant snapshotu. Za druge učenike učitelj stvara
samostalnu dodjelu. Tekst follow-upa ostaje tekst. Naknadni void ostavlja postojeću dodjelu
i njezinu vezu na izvor, uz vidljivu oznaku poništenog sata.

Sadržaj s verzioniranim materijalima ili zadacima mora vezati točne `MaterialVersion` i
`AssessableTaskVersion` reference. Izmjena sadržaja čuva verziju na kojoj je učenik radio
i izvorne odgovore. Promjena roka i revizija sadržaja zasebne su auditirane operacije.
Dupliciranje stvara drugi identitet uz očuvan original. Ta ponašanja ulaze u 12.2/12.3.

## SA-12-04 — Lifecycle i šest operativnih tabova

Dopušteni prijelazi su `Draft → Active → Closed`, `Active → Cancelled` i `Draft → Cancelled`.
U v1 su `Closed` i `Cancelled` terminalni. Nacrt je privatan, bez aktivnog roka, predaja i slanja.
Pri aktivaciji svaki primatelj dobiva vlastiti logički Submission. Predaju dokazuje stvarni
trenutak predaje aktualne verzije. Učiteljeva potvrda pregleda zasebna je činjenica.
Automatsko bodovanje samo po sebi ostavlja rad na čekanju za pregled. Vraćanje na doradu
ponovno otvara potrebu za predajom i skida potvrdu aktualne verzije. Izvorna verzija i pregled
ostaju u auditu. Zatvaranje i otkazivanje čuvaju predaje, Attempts, rezultate i Evidence.

Za isti autorizirani opseg neka je `N` broj primatelja, `P` broj aktualnih predaja,
`R` broj aktualnih predaja s potvrđenim pregledom, `W = P - R` i `M = N - P`.
Učenik bez predaje ostaje bez rezultata. Postotak napretka dostupan je samo uz stvaran nazivnik.
Redovi se preklapaju. Jedna dodjela na jednom tabu ulazi u brojanje samo jednom.

| Tab | Obvezujući predikat |
| --- | --- |
| Sve | Sve vlasnikove dodjele nakon primjene filtara, uključujući nacrte, zatvorene i otkazane. |
| Aktivne | `Active` bez obzira na rok. |
| Za pregled | `Active` ili `Closed` uz `W > 0`. |
| Pregledane | `Active` ili `Closed` uz `P > 0`, `W = 0` i `R = P`. Mogu postojati učenici bez predaje. |
| Kasne | `Active`, rok postoji, `nowUtc > DueAtUtc` i `M > 0`. |
| Nacrti | Isključivo `Draft`. |

`Cancelled` ostaje u „Sve” uz oznaku otkazivanja. `Closed` može čekati pregled prethodno
predanog rada. Zakašnjela predaja i rad koji još nedostaje zasebne su činjenice.
Za šest primatelja, dvije pregledane i jednu nepregledanu predaju nakon isteka roka aktivni
red pripada tabovima Aktivne, Za pregled i Kasne. Prikazuje 3/6 predano, 1 za pregled i 3 bez
predaje. Četvrta naknadna predaja daje 4/6, 2 bez predaje i oznaku predaje sa zakašnjenjem.

## SA-12-05 — Rokovi i operativni brojači

- Rok je opcionalan. Dodjela bez roka izostaje iz „Kasne” i nadolazećih rokova. Rok je
  autoritativan u UTC-u. V1 poslovna zona za unos i prikaz je `Europe/Zagreb`.
  Nepostojeći lokalni trenutak traži novi unos, dvosmisleni traži izričit odabir pomaka.
- Predaja do uključivo `DueAtUtc` je pravodobna. Kasnija predaja je dopuštena dok je dodjela
  `Active` i zasebno je označena. Buduća auditirana promjena roka čuva izvorni trenutak predaje.
- „Rokovi u sljedećih 168 sati” koriste točan prozor `[nowUtc, nowUtc + 168h)`. Razdoblje
  dodjele koristi `AssignedAtUtc` u intervalu od početka lokalnog prvog do početka dana nakon
  zadnjeg datuma. Svaka se granica zasebno pretvara u UTC. Zapisi bez datuma dodjele izostaju
  iz zadanog datumskog raspona. Ranije/sada važeće stanje računa se iz jedne vrijednosti sata servera.
- Brzi pregled u istom autoriziranom filtriranom opsegu razdvaja broj dodjela i broj pojedinačnih
  radova. Brojači obuhvaćaju sve stranice. Prosječno vrijeme predaje i operativna točnost čekaju
  pouzdani izvor i nazivnik. Prosječni rezultat grupe, uvidi i ljestvica tema čekaju odobrenu metodologiju.

## SA-12-06 — Pretraga, filtri i ulazi

Teacher otvara `/homework` iz glavne navigacije ili s unaprijed postavljenim filtrom učenika iz
2.2. Uklanjanje učeničkog filtra zadržava ostale kriterije. Pretraga je po naslovu. Filtri obuhvaćaju
izvornog primatelja ili spremljenu grupu, šest tabova, rok (bez roka, nadolazeći, prošao), razdoblje
dodjele i ručni izvor ili sat. Poredak je po najnovijoj dodjeli ili najbližem roku uz stabilnu ID
granicu. Server-side keyset je vezan uz filtre i poredak, zadano 25, najviše 50 zapisa.
Razred, tema i KC čekaju pouzdanu normaliziranu projekciju.

Odredišta „Nova domaća” i „Dupliciraj” pripadaju 12.2, a „Otvori detalj” pripada 12.3.
Akcije postaju dostupne s odgovarajućom provedbom i ovlastima. Canonical 8.1 vodi raspored izbornika,
pretrage, datuma, napretka i desnog panela. Primjenjuju se šest odobrenih naziva tabova,
stvarni brojači, zasebne oznake kasne predaje i zaostatka te akcije s dostupnim odredištem.

## SA-12-07 — Granice predaje, Evidencea i komunikacije

Teacher je jedini autentificirani akter u v1. Phase 12.3 može uz zaseban write contract
zabilježiti teacher-recorded primitak rada za konkretnog učenika uz stvarno vrijeme i izvor
(npr. bilježnica ili papir). Status predaje mijenja samo potvrđeni server-validirani zapis.
Svaka verzija ostaje sljediva. Ispravak rezultata zadržava izvorni odgovor. Odgođeni feedback
štiti i agregate. Digitalni Attempt traži vlastiti autorizirani kontekst domaće. Postojeći
`StudentAttempt` zahtijeva konkretan LessonSession, sudionika, aktivnost i usage segment.

Pregled, prijedlog, dodjela, pojedinačna predaja, ocjena pregleda ili odabir KC-a sami ne stvaraju
Evidence. Budući emitter zahtijeva zaseban odobren write contract za procjenjivi rezultat, kontekst
`Homework`, zaseban `SourceKind`, točnu verziju, leaf KC, server-side sljedivost i idempotenciju.
Neopažena pomoć ostaje `NotObserved`. Phase 12.1 čita operativne podatke. Podsjetnici traže pregled
relevantnih primatelja i učiteljevu potvrdu. Slanje, poruke, Student/Guardian pristup i privola
pripadaju zasebnim gateovima prema [Student sitemapu](source_specs/STUDENT_APPLICATION_SITEMAP.md) i ROADMAP-u 17.7.

## Scope i acceptance Phase 12.1

Odobreni opseg obuhvaća tri minimalne tablice, SQL invariante, indekse, EF migraciju, read modele,
Teacher GET API i pregled 8.1. Izrada, dupliciranje, uređivanje, aktivacija kroz javni API, upis
odgovora, ocjenjivanje, objava, generiranje Evidencea i komunikacija čekaju vlastite podfaze.

1. Ciljani backend i autorizacija provjeravaju Teacher identitet, vlasništvo, privacy-safe odgovore,
   ograničenja i sigurnu projekciju. Stvarni SQL pokriva miješanu grupu, podskup, promjenu članstva,
   arhivu, rok i DST, sve tabove, vidljivost, dosje, brojače i keyset. Prijedlog iz 10.5 daje nula
   dodjela. Čitanje čuva Attempts, Evidence i projekcije.
2. Provjeriti stvarni migration apply, idempotentnu skriptu, EF model drift, arhitekturu po zahvaćenim
   granicama i Release. Frontend pokriva filtre, tabove, učitavanje, praznu bazu, prazne rezultate,
   pogrešku, ponavljanje, paginaciju i povratni kontekst.
3. Usporediti 8.1 s izvornim PNG-om uz DS-001. Snimiti jedan desktop i jedan mobilni prikaz sa stvarnom
   prijavom i SQL podacima, bez horizontalnog prelijevanja, preklapanja s profilom i grešaka u browseru.
4. STRICT VALIDATION BUDGET vrijedi za odobreni opseg. Full regression i provjera Docker infrastrukture
   ili ovisnosti ovise o postojećim okidačima. `SEC-MAINT-001` ostaje zaseban produkcijski blocker.
