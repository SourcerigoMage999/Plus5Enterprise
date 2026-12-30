# Phase 12.2 — Izrada i uređivanje domaće zadaće (8.2)

**FINAL LOCKED — SA odobreno 2026-12-30** · SA je 2026-12-29 odobrio implementaciju G1–G7 prema [ugovoru](../HOMEWORK_ASSIGNMENT_EDITING.md) i ADR-0040. SA je prihvatio dokumentirane rezultate, SQL nadogradnju i vizualne dokaze. Pregled ZIP-a obuhvatio je dokumentaciju i prijavljene rezultate bez neovisnog izvršavanja koda.

## Isporuka i odluke

Učitelj iz pregleda 8.1 otvara novu zadaću, uređuje privatni nacrt, duplicira spremljeni sadržaj ili mijenja rok aktivne zadaće. Iz završetka i povijesti sata može izričito preuzeti prijedlog u upute. Veza sa satom ograničava izbor na povijesne sudionike. Poništenje blokira novu dodjelu s tim izvorom i čuva već aktiviranu zadaću.

Podržani su rad izvan mreže samo s uputama, vlastite verzije materijala i vezani zadaci s pripadajućim komponentama znanja. Editor prikazuje grupu ili jednog učenika, izbor dijela grupe, pregled sadržaja, rok po Europe/Zagreb i povijest promjena. Nakon dodjele pregled 8.1 dohvaća stanje iz baze.

## API i sigurnost

Pod `/api/v1/homework/editor` dostupni su GET `/{id}` i POST `/options`, `/preview`, `/commands`. Teacher iz sesije, provjera vlasništva, privatni 404, no-store i CSRF na POST. Projekcija zadatka izostavlja ključ odgovora. Kopija dobiva novi identitet bez primatelja, roka i izvora.

- TECH-12.2-01. Data Protection štiti potvrdu tijekom 10 minuta. Sažetak veže učitelja, operaciju, kontekst, reviziju, nacrt, učenike, članstvo i sadržaj. Pri upisu se ponavljaju autorizacija i provjera stanja.
- TECH-12.2-02. Serializable transakcija i SQL zaključavanje operacije štite ponavljanje. Provjera potvrđene operacije prethodi provjeri revizije. Nacrt, odabir, aktivacija, N praznih identiteta predaje i zapis operacije dijele commit.
- TECH-12.2-03. Aktivna zadaća zaključava sadržaj. Izmjena roka zahtijeva razlog i bilježi stari i novi rok, vrijeme, učitelja i reviziju. Postojeće predaje zadržavaju povijesnu pravodobnost.

## SQL i migracija

`AddHomeworkAuthoring` proširuje HomeworkAssignments ciljem, uputama i planiranim rokom. HomeworkContentItems, HomeworkDeadlineChanges i HomeworkOperations čuvaju redoslijed i verzije, audit roka i potvrde naredbi. Četiri nova triggera štite sadržaj, verzije, povijest rokova i operacije. Postojeći generator MIG-12.1-01 i povijesne migracije ostaju zaključani.

- EF CLI, idempotentna skripta na praznom SQL Serveru i replay na istoj bazi prošli. Oba puta 34 migracije, 51 aktivan trigger, 0 isključenih. EF drift PASS.
- Nadogradnja zasebne baze 12.1 s postojećom aktivnom zadaćom i pregledanom predajom prošla je s 33 na 34 migracije i sa 47 na 51 trigger. Naslov, revizija 2 i vremena dodjele, primitka i pregleda ostali su jednaki. Za pripremu retka korišten je SQL iz sheme 12.1 jer novi EF model zahtijeva stupce iz 12.2.
- Stvarni SQL testovi koriste i migraciju prazne baze putem EF-a. Ubrizgana greška na zadnjem upisu vratila je izravnu aktivaciju bez zaostalog nacrta. Paralelno ponavljanje daje istu potvrdu, a dvije naredbe na istoj reviziji daju jedan uspjeh i jedan konflikt.

## Ciljana validacija

| Provjera | Rezultat |
| --- | --- |
| Backend Release | PASS, 0 grešaka i upozorenja |
| HomeworkEditor i HomeworkOverview | 6/6, uključujući stvarni SQL Server i API ovlasti |
| Primatelji i verzije | Dva od tri člana, 0/2, promjena članstva, bivši član, arhivirani učenik, povijesni skup, poništenje prije i nakon dodjele, nedostupna verzija i očuvana referenca. Oba proširena SQL scenarija prošla su 2/2 unutar navedenih šest. |
| Arhitektura | 4/4 |
| Frontend 8.1 i 8.2 | 5/5, uključujući DST, potvrdu i ponavljanje nakon gubitka odgovora |
| Typecheck, ciljani lint i produkcijski build | PASS. Vite upozorava na veličinu paketa. |
| [Vizualna provjera](../visual-acceptance/phase-12.2/README.md) | Desktop i mobilni prikaz PASS, 2 dodjele kroz stvarni API, bez prelijevanja i grešaka |

- Full regression: N/A — targeted phase validation is sufficient.
- Docker infrastructure validation: N/A — infrastructure unchanged.
Dependency audit: N/A — dependency graph i lockovi ostali su isti.

## Granice i sljedeći korak

SA je zaključio fazu na temelju dostavljenih dokaza. Rezultati se odnose na navedene scenarije. SEC-MAINT-001 i GDPR production readiness ostaju zasebni produkcijski blockeri.

Otvoren je zaseban dokumentacijski gate 12.3 za primitak rada, verzioniranje predaje, pregled, ocjenjivanje i lifecycle. Polazište su postojeći identiteti predaja, zamrznute verzije i povijest roka. Slanje obavijesti, Student/Guardian pristup, Evidence i Mastery ostaju izvan 12.2.

## Promijenjene i dodane datoteke

- `backend/src/Plus5.Api/HomeworkEndpoints.cs`
- `backend/src/Plus5.Application/Homework/HomeworkEditor.cs`
- `backend/src/Plus5.Domain/Homework/HomeworkAssignment.cs`
- `backend/src/Plus5.Domain/Homework/HomeworkAuthoring.cs`
- `backend/src/Plus5.Infrastructure/Homework/EfHomeworkEditor.cs`
- `backend/src/Plus5.Infrastructure/Homework/HomeworkCatalog.cs`
- `backend/src/Plus5.Infrastructure/Persistence/HomeworkAuthoringConfigurations.cs`
- `backend/src/Plus5.Infrastructure/Persistence/HomeworkConfigurations.cs`
- `backend/src/Plus5.Infrastructure/Persistence/Migrations/20261229150636_AddHomeworkAuthoring.cs`
- `backend/src/Plus5.Infrastructure/Persistence/Migrations/20261229150636_AddHomeworkAuthoring.Designer.cs`
- `backend/src/Plus5.Infrastructure/Persistence/Migrations/Plus5DbContextModelSnapshot.cs`
- `backend/src/Plus5.Infrastructure/Persistence/PersistenceServiceCollectionExtensions.cs`
- `backend/tests/Plus5.Api.Tests/LessonSessions/HomeworkEditorTests.cs`
- `backend/tests/Plus5.Api.Tests/LessonSessions/HomeworkOverviewApiTests.cs`
- `docs/DECISION_LOG.md`
- `docs/HOMEWORK_ASSIGNMENT_EDITING.md`
- `docs/OPEN_QUESTIONS.md`
- `docs/ROADMAP.md`
- `docs/visual-acceptance/phase-12.2/canonical.png`
- `docs/visual-acceptance/phase-12.2/homework-desktop-1536x1024.png`
- `docs/visual-acceptance/phase-12.2/homework-mobile-390x844.png`
- `docs/visual-acceptance/phase-12.2/measurements.json`
- `frontend/src/app/AppRoutes.tsx`
- `frontend/src/board/LessonClosurePage.tsx`
- `frontend/src/history/LessonHistoryDetailPage.tsx`
- `frontend/src/homework/AuthoringFields.tsx`
- `frontend/src/homework/editorApi.ts`
- `frontend/src/homework/HomeworkEditor.css`
- `frontend/src/homework/HomeworkEditorPage.tsx`
- `frontend/src/homework/HomeworkPage.tsx`
- `frontend/tests/HomeworkEditorPage.test.tsx`
- `frontend/tests/visual/phase122.mjs`
- `docs/summaries/PHASE_12.2_HOMEWORK_ASSIGNMENT_EDITING_SUMMARY.md`
- `docs/visual-acceptance/phase-12.2/README.md`
