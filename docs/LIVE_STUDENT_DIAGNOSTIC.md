# Phase 10.3 Live Student Diagnostic

**Status: FINAL LOCKED — SA odobreno 2026-11-29.** SA documentation gate prošao je 2026-11-29.
Phase 0–10.2 FINAL LOCKED
contracti ostaju mjerodavni za postojeća pravila.

Ulazni izvori su SA contract za Phase 10.3, `source_specs/6.3_Pregled_rada_ucenika.md`,
izvorni `6.3 Pregled rada pojedinog učenika.docx` i pripadajući canonical PNG te zaključani
`LESSON_SESSION_RUNTIME.md` i `UNIVERSAL_ACTIVITY_RUNTIME.md`.

## 1. Opseg i povijesni kontekst

Učitelj otvara read-only dijagnostiku za jednog `LessonSessionParticipant` unutar jednog
`LessonSession`. Zadani kontekst je aktivnost odabrana na Ploči. Opcija **Sve aktivnosti
ovog sata** uključuje ranije, pauzirane, djelomične, završene i preskočene aktivnosti.
Aktivnost bez pokušaja prikazuje **Nema predanih odgovora**. Odabrani učenik ostaje
eksplicitan i ne mijenja se kada se odabir učenika drugdje na Ploči promijeni.

Pregled grupira aktivnosti po redoslijedu izvođenja, zatim po kronološkom segmentu
korištenja materijala i točnom `AssessableTaskVersionId`. Zamjena materijala zadržava
prethodne segmente i njihove pokušaje. Različite verzije ostaju odvojene. Svaki zadatak
prikazuje naziv ili identifikator točne verzije, a svaki predani pokušaj prikazuje
`AttemptNumber`, vrijeme predaje, dopušteni odabrani odgovor i dostupnost feedbacka.
Unutar zadatka pokušaji se redaju prema `AttemptNumber`, uz stabilni ID kao tie-breaker.
Prikazuje se napredak po segmentu. Zadatak bez predaje nema rezultat.

TECH-10.3-01. Ovlaštena runtime referenca daje pristup točnoj povijesnoj verziji unutar
dijagnostike i nakon arhiviranja, zamjene ili gubitka prava na novu uporabu u katalogu.
Prikaz izlaže samo podatke potrebne za dijagnostiku.

Prikaz je dostupan u stanju `InProgress`. Nakon uvođenja završavanja i poništavanja sata
prema zasebnom contractu, `Completed` i `Voided` ostaju dostupni za povijesno čitanje.
`Voided` mora biti jasno označen kao poništen povijesni zapis koji nije aktualni dokaz.
Phase 10.3 ne uvodi finish ili void operacije.

## 2. Izvorni i efektivni odgovor

Izvorni predani odgovor i efektivni odgovor prikazuju se odvojeno. Za pojedini Attempt
efektivni rezultat dolazi iz zadnjeg primjenjivog `StudentAttemptCorrection` zapisa po
UTC vremenu, uz stabilni ID kao tie-breaker. Kad ispravak ne postoji, izvorni Attempt
ostaje efektivan. Cjelovita povijest ispravaka prikazuje se kronološki i uključuje
aktera, razlog, UTC timestamp te prethodni i novi odgovor ili rezultat prema pravilima
vidljivosti feedbacka. Lanac pripada samo izvornom Attemptu i njegovom sudioniku,
aktivnosti te exact verziji zadatka.

Operativna točnost koristi efektivni rezultat zadnjeg predanog pokušaja po zadatku.
Raniji pokušaji ostaju vidljivi. Projekcija ne prepisuje izvorne bodove, odgovor,
`IsCorrect`, `AttemptNumber` ni `TaskVersionId`. Dijagnostika ne dodjeljuje dodatne
pokušaje i ne mijenja granicu pokušaja. Dopuštenost ponovnog pokušaja ostaje pod
zaključanim pravilima Phase 10.2.

## 3. Deferred feedback

Server prije serijalizacije primjenjuje Phase 10.2 politiku objave feedbacka na sve
objekte dijagnostike, uključujući sažetke i povijest ispravaka. Dok Deferred objava
nije commitana, odgovor smije sadržavati odabir učenika i povijest odabira za
ovlaštenog učitelja, vrijeme predaje, broj predanih pokušaja, broj zadataka s predajom,
broj dostupnih zadataka kad je opseg poznat te oznaku da zadatak nije pokušavan.
UI jasno označava **Povratna informacija čeka objavu — rezultati su skriveni**.

Dok feedback nije vidljiv, API ne izlaže `IsCorrect`, `EarnedPoints`,
`MaxPoints` gdje bi omogućio zaključivanje o točnosti, rješenje, objašnjenja,
točne brojače ili postotke, rang, oznake uspješnosti, signale poteškoće ni očekivani
broj preostalih pokušaja. UI nema boju, ikonu ni dostupnost akcije koja otkriva
ishod ili pravo na novi pokušaj. Ova pravila obuhvaćaju i eventualni budući izvoz.
Odgovor ne izlaže authoring answer key. Nakon objave dopušteni su efektivni rezultati
i operativna točnost iz točne verzije prema Phase 10.2.

## 4. Moguća poteškoća

Oznaka **Moguća poteškoća — provjeriti** pripada točnoj verziji zadatka i prikazuje se
tek kad je feedback vidljiv, postoje najmanje dva predana pokušaja i efektivni rezultat
zadnjeg predanog pokušaja je netočan. Pravilo obuhvaća i treći netočan pokušaj.
Ispravak koji zadnji efektivni rezultat učini točnim uklanja oznaku. Bez pokušaja,
bez bodovanja ili prije objave feedbacka oznaka se ne prikazuje.

Oznaka služi učitelju pri pregledu rada tijekom sata. Nema AI zaključivanja, kliničke
procjene, Mastery/Readiness izračuna ni upisa Evidencea. Knowledge Component oznake
prikazuju se samo iz postojećih exact-version veza. Phase 10.2 ne bilježi mjerljivo
vrijeme odgovaranja ni hintove u Teacher-mediated unosu. Prikaz označava takav podatak
kao **Nije zabilježeno** ili izostavlja odgovarajući panel.

## 5. Akcije na Ploči

Učitelj može osvježiti dijagnostiku, promijeniti učenika unutar autorizirane liste,
vratiti se na Ploču i odabrati povezanu aktivnost i zadatak. Knowledge Block picker
i Quick Check otvaraju se kroz postojeći Board flow i njegove Phase 10.2 naredbe.
Prikaz spremanja i rezultata slijedi stanje Ploče. Dijagnostika nema vlastite naredbe
za upis ili ispravak Attempta.

Unos bilješki, slanje pojedinačnog pitanja, spremanje follow-upa, hint logging,
mjerenje vremena odgovora i automatske preporuke čekaju zaseban contract za podatke
i ovlasti. UI ne prikazuje gumbe koji sugeriraju nedostupno spremanje.

## 6. API, autorizacija i konzistentno čitanje

Predviđeni read API je `GET /api/v1/lesson-sessions/{sessionId}/participants/{participantId}/diagnostic`
s opcionalnim `activityId`, `cursor` i `pageSize`. Server prvo provjerava autentificiranog
Teachera i vlasništvo sesije, zatim pripadnost sudionika istoj sesiji. `StudentId` iz
klijenta ne služi kao dokaz ovlasti. Neautentificiran i pogrešan tip principal-a
slijede zaključani Phase 1.6 auth contract. Nepostojeća ili tuđa sesija, sudionik,
aktivnost ili skriveni version resource vraćaju privacy-safe `404` nakon uspostave
Teacher konteksta. Payload sadrži podatke samo odabranog sudionika.

`Cache-Control: no-store` vrijedi za dijagnostički odgovor. Sirovi odgovori ne ulaze
u logove, telemetriju, error traceove, URL-ove ili browser persistence. Pohrana i
retention ostaju pod postojećim Attempt i audit pravilima.

Povijest se paginira keysetom `(SubmittedAtUtc, AttemptId)`. Zadani broj je 25
pokušaja, najviše 100. Osvježenje vraća canonical reviziju i vrijeme čitanja te
ostavlja `LessonSession.Revision` nepromijenjenim. Upit ograničava projekciju i drži
ispravke i stanje objave feedbacka u konzistentnom DB snapshotu, bez N+1 upita ili
neograničenog učitavanja. Polazi se od postojećih tablica i indeksa. Migracija je
dopuštena samo ako ciljana provjera dokaže potrebu za indeksom ili promjenom upita
koja zahtijeva izmjenu sheme.

TECH-10.3-02. Početna stranica bilježi gornju granicu postojećih Attempt upisa prema
commitanoj reviziji. Nastavak enumerira istu skupinu Attempts u istom keyset redoslijedu.
Novi Attempti ulaze pri osvježenju od prve stranice. Svaki read ponovno uzima trenutačno
commitane ispravke i odluku o Deferred vidljivosti.

## 7. Kriteriji prihvaćanja

1. Zadani pregled prikazuje odabranu aktivnost. Prikaz svih aktivnosti uključuje i one
   bez pokušaja, sa stabilnim grupiranjem i redoslijedom.
2. Zamjena materijala čuva točne segmente, TaskVersione i pripadnost svakog Attempta.
3. Izvorni odgovor i zadnji efektivni ispravak prikazani su ispravno, s punom odobrenom
   poviješću, bez izmjene izvornog zapisa.
4. API i UI prije Deferred objave ne otkrivaju ishod izravno ni preko sažetaka,
   indikatora ili prava na retry. Nakon objave dopušteni rezultat vidi ovlašteni učitelj.
5. Signal se prikazuje prema §4 i nestaje kad se zadnji efektivni odgovor ispravi na točan.
6. Izostanak hintova i mjerljivog vremena prikazan je pošteno. KC prikaz koristi samo
   postojeće exact-version veze.
7. Testovi pokrivaju auth granicu, privacy-safe `404` i odsutnost drugih učenikovih
   odgovora i PII-ja u rezultatu, kao i pravila cachea i logiranja.
8. Povijesno čitanje spremno je za `Completed` i `Voided` bez novih closure naredbi.
9. Read ostavlja zapise, reviziju, Evidence i Mastery nepromijenjenima.
10. Ciljani backend projection/auth testovi, jedan stvarni SQL mixed-version/correction
    test, fokusirani frontend testovi i desktop/mobile visual acceptance prolaze prema
    STRICT VALIDATION BUDGET-u. Puni regression i dependency audit slijede propisane
    okidače. `SEC-MAINT-001` ostaje zaseban deployment gate.

## 8. Provjera izvornog ekrana 6.3

Izvorni DOCX i canonical PNG pregledani su za dokumentacijski gate. Potvrđuju pregled
jednog učenika u kontekstu aktivnog sata i aktivnosti, prikaz pojedinačnih pokušaja,
povratak na Ploču bez prekida sata te pedagoški signal koji ne određuje dugoročno znanje.
Snimka i Word pokazuju i širi proizvodni smjer: točan odgovor i objašnjenje, vrijeme,
hintove, bilješke, prethodne sate, ciljane intervencije i follow-up. U 10.3 primjenjuje se
odobrena v1 granica iz §3–§5. Podaci iz ranijih sati i budući writeovi ostaju u svojim
fazama. Dodatni obvezni zahtjev koji bi tražio promjenu zaključanih 10.1/10.2 pravila
nije utvrđen. SA dokumentacijski review odobrio je contract uz TECH-10.3-01 i TECH-10.3-02.
