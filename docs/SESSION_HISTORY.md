# PLUS 5 — Phase 11 Povijest sati

**Status: FINAL LOCKED — SA odobreno 2026-12-19.**

Ovo je prihvaćeni v1 contract za 11.1 (7.1 Povijest sati) i 11.2
(7.2 Detalj održanog sata). [ADR-0038](DECISION_LOG.md#adr-0038--read-only-session-history-and-historical-provenance)
bilježi prihvaćene odluke. Phase 11.1 je `FINAL LOCKED` uz SA odobrenje 2026-12-14.
Phase 11.2 je `FINAL LOCKED` uz SA odobrenje 2026-12-19 prema [ROADMAP-u](ROADMAP.md).

## Izvori i autoritet

Uspoređeni su [7.1 Markdown](source_specs/7.1_Povijest_sati.md), [7.2 Markdown](source_specs/7.2_Detalj_odrzanog_sata.md),
[Teacher sitemap](source_specs/MASTER_SITEMAP_TEACHER.md), oba izvorna DOCX-a (`7.1 Povijest sati.docx`,
`7.2 Detalji održanog sata.docx`) i sva tri PNG-a iz `Za programera - novo/UČITELJ/7.0 Povijest sati učenika/`.
Izvorni dokumenti i PNG-ovi pokazuju puni product cilj. Odobreni v1 opseg primjenjuje zaključane contracte.

- [Phase 10.1](LESSON_SESSION_RUNTIME.md) određuje identitet sata, exact Ready verziju i kalendarski kontekst.
- [Phase 10.2](UNIVERSAL_ACTIVITY_RUNTIME.md) određuje participant snapshot, runtime, usage, Attempts i ispravke.
- [Phase 10.3](LIVE_STUDENT_DIAGNOSTIC.md) određuje granice individualnog prikaza i Deferred redakciju.
- [Phase 10.4](LIVE_LESSON_SUMMARY.md) određuje usporedbu plana i izvedbe, trajanja, točnost i grupne agregate.
- [Phase 10.5](LESSON_CLOSURE.md) određuje završetak, void, audit, manifest i dopuštene završne bilješke.
- [Evidence](EVIDENCE_EVENT.md) i [Mastery/Readiness](MASTERY_READINESS.md) određuju lineage i granicu projekcija.

## 11.1 — Povijest sati (7.1)

Jedan red predstavlja jedan owner-scoped `LessonSession` s commitanim zapisom završetka.
Prikazuje `Completed` i jasno označene `Voided` retke, uz filter statusa. `InProgress`,
Ready planovi bez izvođenja i samostalni kalendarski `Held` nisu izvori povijesnog retka. Poništavanje
zadržava originalni datum završetka, položaj po vremenu održavanja i vezu na detalj. `Voided` red
prikazuje audit status, a točnost mu se izostavlja iz operativnog popisa i zbirnih pokazatelja.

Početni kontekst je globalna povijest vlasnika ili isti ekran filtriran na učenika/grupu.
Grupni se sat pojavljuje u povijesti učenika samo ako je učenik bio u izvornom `LessonSessionParticipant`
snapshotu. Red i dalje predstavlja grupni sat, a točnost u učeničkom kontekstu odnosi se na tog sudionika
i ima jasnu oznaku opsega. Grupni i globalni kontekst koriste točnost cijelog pojedinog sata. Sudionici
bez pokušaja ostaju vidljivi u povijesti kroz snapshot, uz nedostupnu točnost.

Red sažeto prikazuje datum i vrijeme održavanja, povijesni naslov, učenika ili grupu, poznati program/razred
i temu, trajanje, spremljeni `GoalOutcome`, status sata, dopuštenu operativnu točnost i ulaz u detalj.
Phase 11.1 koristila je postojeći 10.5 zapis završetka. Phase 11.2 usmjerava red na povijesni detalj.
Kad zaseban naslov izvođenja izostaje, prikazuje se spremljeni cilj exact Ready verzije s oznakom
„Cilj plana”. Program, razred i tema prikazuju se kad postoje čitljive povijesne reference.
Program i razred iz exact verzija korištenih materijala označavaju podatke materijala. Ako prikazno
ime učenika/grupe dolazi iz današnjeg ovlaštenog zapisa, ono je trenutna oznaka za povijesni ID. Ne
kopira se novi PII snapshot i ne izmišlja se tadašnji program, razred, prikazno ime ili dominantna tema.
Zakazani interval iz snapshota i izmjereno proteklo vrijeme predstavljaju zasebne podatke.

**SA-11-02.** V1 pretražuje naslov, ovlašteno ime sudionika/grupe i nazive iz stvarnih
povijesnih tema/KC-a ili korištenih materijala. Filtri su razdoblje, učenik ili grupa, individualni/grupni
sat, spremljeni program/razred ako je dostupan, exact tema/KC, korišteni materijal, status cilja
i status sata. Prisutnost učiteljeve završne bilješke o poteškoćama, prijedloga zadaće i follow-up teksta
može se filtrirati kao prisutnost zapisa, bez čitanja njegova sadržaja iz popisa. Bilješka o poteškoćama
zaseban je unos učitelja, podložan postojećoj zaštiti privatnosti. Pretraga bilješki,
neriješeni follow-up, dodijeljena zadaća i sortiranje po točnosti ostaju za zasebno odobrenje.
Kronološki redoslijed koristi `(StartedAtUtc, LessonSessionId)` s najnovijim ili najstarijim prvo.
Filter razdoblja koristi UTC granice odobrene zone prikaza, s uključivim početkom i isključivim krajem.
Desni „Brzi pregled” prikazuje broj valjanih sati, raspodjelu sva četiri ishoda cilja i prosječno
proteklo trajanje u jasno označenom razdoblju od sedam dana, u istom autoriziranom filtriranom kontekstu.
Broj svih podudarnih redaka, ako se prikazuje, mora uključiti sve dostupne stranice, dok zbirne metrike
izostavljaju poništene sate. Prosječna točnost kroz sate, rang najčešćih tema i izvedeni uvidi čekaju
odobrenu metodologiju. Lista zadržava stanja učitavanja, pogreške s ponavljanjem, prazne povijesti i
praznog rezultata nakon filtra.

**TECH-11-01 — Povijesne vremenske zone.** UTC timestampovi su autoritativni za pohranu i sortiranje.
Za prikaz zakazanog intervala koristi se spremljeni `ScheduledTimeZoneId`, gdje je primjenjiv.
Datumski filter, globalni prikaz održavanja i nezakazani sati koriste odobrenu zonu Teacher konteksta.
Dok formalna Teacher timezone postavka nije dostupna, v1 koristi eksplicitnu `Europe/Zagreb`.
Browser zona ne utječe na granice ni prikaz. Svaka lokalna granica datuma pretvara se zasebno u UTC
za interval `[početak, kraj)`. Ciljani testovi pokrivaju oba DST prijelaza.

## 11.2 — Detalj održanog sata (7.2)

- Zaglavlje prikazuje exact kontekst, spremljeni cilj i `GoalOutcome`, vrstu sata, stvarne vremenske
  oznake i status. `Voided` istodobno prikazuje izvorni završetak te vrijeme i razlog poništavanja uz
  audit i Evidence invalidaciju. Povezani kalendarski termin zadržava `Held`. Predloženi audit prikaz
  može prikazati originalne rezultate uz jasnu oznaku poništenog zapisa i istu Deferred zaštitu.
- „Planirano vs. izvedeno” koristi exact Ready plan. Izvorni poredak, runtime poredak i stvarni startovi
  ostaju zasebni. `Completed`, `Partial` i `Skipped` čuvaju spremljenu semantiku i postojeće razloge.
  `Prebačeno` s mockupa nema runtime status. Ad-hoc i razlozi prikazuju se gdje su zapisani. Izmjereno
  aktivno trajanje prikazuje se samo iz potpunih audit intervala, inače `NotAvailable`. Proteklo vrijeme
  završava u `CompletedAtUtc` i za poništeni sat, odvojeno od vremena poništavanja.
- Planirani attachmenti i svaki stvarni append-only usage segment prikazuju se odvojeno. Povratak
  A → B → A zadržava tri segmenta. Attempt zadržava exact TaskVersion i stvarni usage segment. Neaktualna,
  arhivirana ili više nedostupna verzija ostaje povijesna referenca. Koristi se ovlaštena sigurna
  povijesna metadata ili `HistoricalResourceUnavailable`, bez preusmjeravanja na aktualnu verziju
  ili davanja novih prava na datoteku.
- Grupni detalj dijeli zajednički tijek sata. Odabrani sudionik mora pripadati izvornom snapshotu.
  Paginirani prikaz koristi Phase 10.3 za izvorni odgovor, efektivni odgovor i povijest ispravaka
  odabranog sudionika unutar istog sata. Ni sidro s liste ni `StudentId` iz URL-a ne daje ovlast.
- Manifest iz Phase 10.5 pokazuje što je uključeno ili izostavljeno u closureu. Evidence prikaz
  prati root i dopuštene append-only ispravke/invalidacije iz tog sata te jasno razlikuje odluku
  pri završetku od trenutačne valjanosti lanca. Prikazuje se stvarni Evidence/KC trag čitljiv
  uz pripadajuću vidljivost. Izostavljeni pokušaj ostaje Attempt. Zaseban Teacher-assessment model,
  prije/nakon Mastery snapshotovi i trend čekaju zaseban contract. Prije i nakon sata označeni su
  kao „Nije dostupno”. Budući point-in-time contract obuhvatit će verziju algoritma, trenutak mjerenja
  i semantiku naknadnih Correction/Invalidation događaja.
- Završna bilješka, opažene poteškoće, tekstualni prijedlog zadaće i follow-up prikazuju se kao
  spremljeni zapisi. Prijedlog zadaće nema status dodjele, rok ili predaju. Follow-up tekst nema
  operativne statuse ili upravljanje. Ne uvode se izmjene zapisa, dijeljenje, PDF, nova Evidence
  mutacija, rekonstrukcija Masteryja, ručni unos starog sata ni novi write-side lifecycle.

## Navigacija i tehnički prijedlog

Frontend rute su `/history` (11.1) i `/history/:lessonSessionId` (11.2). Tipizirani read API koristi
`GET /api/v1/lesson-sessions/history` i `GET /api/v1/lesson-sessions/history/options` za 11.1, a
`GET /api/v1/lesson-sessions/{lessonSessionId}/history` pripada 11.2. Opcije filtara čitaju ovlaštene
povijesne reference Teachera, pri pretrazi ograničene na 25 rezultata, uz učitavanje odabrane reference.
Globalni ulaz vodi kroz Ploču, a filtrirani kroz 2.2. Iz 6.5 otvara se isti exact 7.2
tek nakon potvrđenog commita. Povratak i prethodni/sljedeći koriste isti autorizirani kontekst,
filtre i poredak. Direktni link bez konteksta otvara globalni kontekst, a nedostupan susjed nema
aktivnu akciju. Parametre validira server. Postojeće 2.2/2.5 i 5.1 rute koriste se samo za pouzdano
identificiran i dopušten cilj. Predloženi 5.1 ulaz je navigacija bez automatskog prijenosa bilješki,
rezultata ili plana. Buduće veze prema 8.x, 10.x i financijama trebaju čuvati isti `LessonSessionId`
i relevantni kontekst, uz zasebne contracte i ovlasti odredišta. Phase 11 ne mijenja dosjeov
zaključani izračun posljednjeg kalendarskog `Held` termina.

Server prvo primjenjuje postojeću Teacher autentifikaciju i vlasništvo, zatim session/participant scope
na pretragu, filtre, brojanje, susjede i detalj. Nepostojeći, tuđi i neprikazivi detalji vraćaju isti
privacy-safe `404`. Privatni odgovori nose `Cache-Control: no-store`. Sirovi odgovori, ispravci i privatni
tekst ne ulaze u listu, URL, logove, telemetriju ili trajnu browser pohranu. Svaki odgovor čita konzistentan
DB presjek, primjenjuje postojeću server-side Deferred redakciju prije serijalizacije i koristi isti
Phase 10.4 izračun operativne točnosti, uključujući posljednji efektivni ishod po punom observation ključu.
Skriveni ishodi ne izlaze kroz agregate, naziv statusa, izvedeni signal, filter, rangiranje ili rezultat
susjeda. Nema imputacije nule za nedostatak Attempta. GET čita postojeće zapise bez promjene revizije,
Attempts, Evidencea, projekcija ili lifecyclea.

Povijesni detalj čita osnovnu projekciju, susjede, audit i manifest u istom SQL presjeku. Podprikaz
pokušaja koristi postojeći 10.3 autorizirani read API za jednog odabranog sudionika. Svaki dublji
prikaz povijesti materijala i Evidencea ostaje ograničen stranicama i exact referencama istog sata.
Dok je Deferred skriven, manifest čuva odluku o izostavljanju uz generičku oznaku i izostavlja
slobodni razlog izostavljanja iz povijesnog odgovora.

Granice su 25 redaka zadano i najviše 50, s keysetom vezanim uz normalizirani filter i poredak.
Promjena filtera pokreće prvu stranicu. Duboki detalji koriste postojeće ograničene projekcije 10.3–10.5
i paginaciju, uključujući manifest, Attempts i odabir grupnih sudionika. Plan baze polazi od postojećih
tablica i indeksa, bez kopije sata po učeniku. Potreba za izmjenom sheme mora se zasebno dokazati.

## Vizualni izvori i acceptance nakon odobrenja

| Izvorni PNG | SHA-256 | Vizualni kriteriji |
| --- | --- | --- |
| `7.1 Povijest sati.png` | `245c3a37907d7774ba1fca0f0fd3155b68a1b304963d81b4909e0384149ecb88` | Datum i kontekst istaknuti u retku, pretraga i filtri iznad kronologije, sekundarni desni pregled. |
| `7.2 Detalji održanog sata - individualno.png` | `7709a9a63eb1ca1fda1e66213ad15aea91bd919b2e83e4ff087d82684b9b8c04` | Povijesni status i cilj u zaglavlju, dominantna usporedba plana i izvedbe, individualni rezultat, Evidence, bilješka i navigacija. |
| `7.2 Detalji održanog sata - grupa.png` | `9a7eb50d7cd75b4195f18a6bedbbf3b2d16114f8b326ad5e44a70c9a80903a37` | Jedan zajednički tijek sata, popis stvarnih sudionika i odvojeni individualni pregled. |

[DS-001](DESIGN_SYSTEM_ALIGNMENT.md) vodi shell, raspored i prostor ispod globalnog profila. Za svaku
implementiranu podfazu minimalni dokaz je jedna desktop snimka 1536×1024 i jedna mobile snimka 390×844
iz stvarne Teacher prijave i API-ja, bez globalnog overflowa, preklapanja s profilom i browser grešaka.
Za 11.2 par snimki može pokriti grupni i individualni prikaz. Usporedba dokumentira razlike poput
odgođenih edit/share/PDF akcija, prije/nakon Mastery tablice, upravljanja zadaćom/follow-upom i
naprednih uvida. Dokazi nastaju tek nakon implementacije prema STRICT VALIDATION BUDGET-u.

### Ciljani acceptance kriteriji

1. **11.1.** Owner-scoped popis obuhvaća stvarne `Completed` i označene `Voided` zapise, a izostavlja
   aktivne i calendar-only zapise. Grupni sat prati izvorni participant snapshot nakon promjene članstva.
   Pretraga, filtri, keyset sa zajedničkim vremenom starta i povratni kontekst daju očekivane retke.
2. **11.2.** Stvarni SQL fixture s kasnije objavljenim planom, usage A → B → A, starim TaskVersionom,
   ispravkom, sudionikom bez predaje i poništavanjem potvrđuje exact reference, odvojena trajanja,
   originalni zapis završetka, `Held` i valjani audit/Evidence lineage. Čitanje ne mijenja stanje.
3. **Obje.** Ciljani backend auth/projection testovi i stvarni SQL provjeravaju cross-owner i
   cross-participant izolaciju, neobjavljeni Deferred u pojedinačnim i miješanim grupnim opsezima,
   audit redakciju i izostanak izvedenog curenja. Frontend testovi pokrivaju filter/povratak,
   status sata, audit, Deferred i empty/error stanja te navigaciju unutar istog konteksta.
4. **Gateovi.** Ciljani Release/backend/SQL/frontend i vizualni dokaz. Architecture po doticaju
   granica i EF provjere po zahvatu sheme. Full regression, dependency audit i Docker prema svojim
   okidačima. `SEC-MAINT-001` ostaje zaseban produkcijski blocker.
