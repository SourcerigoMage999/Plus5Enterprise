# Phase 10.5 — Lesson Closure, Evidence Finalization & Follow-up

## Status

**FINAL LOCKED — SA odobreno 2026-12-14.** Odobrenje se temelji na dostavljenoj
dokumentaciji i prijavljenim rezultatima. Evidence transaction gate je zatvoren.

ADR-0037 i [LESSON_CLOSURE.md](../LESSON_CLOSURE.md) vode poslovne odluke i odobreni
tehnički gate. Preduvjet caller-owned Evidence transakcije dokumentiran je u
[rezimeu tehničkog gatea](PHASE_10.5_EVIDENCE_TRANSACTION_GATE_SUMMARY.md).

## Implementirano

- Učitelj prije završetka vidi exact Ready plan, redoslijed i statuse aktivnosti,
  kandidatske pokušaje i Deferred oznake. Otvorene aktivnosti razrješavaju se
  postojećim naredbama na Ploči. Potvrda uključuje status cilja, Evidence odabire
  i opcionalne učiteljske bilješke, prijedlog domaće zadaće i follow-up.
- Završetak atomski sprema immutable closure zapis, manifest svih kandidata,
  odabrani Evidence, Mastery/Readiness recalculation, audit, operation ledger i
  povezani kalendarski prijelaz u `Held`. Nezakazani sat nema novi kalendarski redak.
- Kandidat je zadnji Attempt po sudioniku, aktivnosti, usage segmentu i exact
  TaskVersionu. Rezultat koristi posljednji ispravak tog Attempta. Neobjavljeni
  Deferred rezultat redigiran je na serveru. Evidence je opt-in uz opaženu pomoć,
  valjanu metadata i leaf targete. Učitelj može odjednom potvrditi izostavljanje
  svih preostalih kandidata. Preview i zapis imaju stranice od 25 zapisa.
- Poništavanje traži razlog i dvije potvrde. U istoj transakciji invalidira samo
  još efektivne Evidence lance tog sata, ažurira projekcije i čuva izvorni završetak
  te kalendarski `Held`. Replay vraća originalni receipt i nakon kasnijeg poništavanja.
- Minimalni owner-scoped zapis završetka dostupan je s Ploče i sažetka. Phase 11
  preuzima popis i puni povijesni prikaz. Phase 12 preuzima stvarnu dodjelu zadaće.

## API, sigurnost i persistence

- `GET …/closure-preview` i `GET …/closure-record` koriste `Cache-Control: no-store`.
- `POST …/complete` i `POST …/void` koriste Teacher cookie-auth, CSRF, ownership,
  omeđen tipizirani payload, `ExpectedRevision` i `OperationId`. Nepripadajući
  Attempt ID vraća isti `404` kao nepovezani ili nepostojeći resurs.
- Migracija `20261213220022_AddLessonClosure` dodaje append-only closure i Evidence
  manifest te proširuje lifecycle i operation guardove. Postojeći Attempti i Ready
  planovi ostaju na izvornim verzijama. Downgrade s postojećim closure zapisima
  traži odobreni data migration.
- SQL Server `Serializable` transakcija dijeli postojeće operation, session i calendar
  lockove. Evidence i preračun projekcija koriste isti `DbContext` i caller-owned
  transakciju. Zahtjev ne nosi raw odgovor, score ili proizvoljni target.

## Validacija

| Provjera | Rezultat |
|---|---|
| Release build | PASS, 0 warninga i 0 grešaka |
| Ciljani backend, auth i stvarni SQL Server | PASS 10/10 bez skipova. Pokriveni su atomic rollback nakon Evidencea i kalendarskog upisa, concurrent finish/replay, stale revision, Deferred redakcija i auditirani void. |
| Architecture | PASS 4/4 |
| Frontend | PASS 7/7, lint, typecheck i production build. Vite javlja upozorenje o veličini chunka. |
| EF migracija i drift | PASS. Svježe SQL baze i nadogradnja aktivnog testnog sata iz prethodne migracije prošle su. EF model nema drift. |
| Idempotentna migracijska skripta | PASS, ponovljena Phase 10.5 skripta sačuvala je migracijski zapis, završeni i poništeni sat, ledger i oba Evidence događaja. |
| Visual acceptance | PASS. Stvarni login i SQL-backed API, dvije snimke, HTTP 200 za preview, završetak i poništavanje. Nema document overflowa, browser grešaka ili preklapanja zaglavlja. |
| Full regression | N/A, ciljana validacija je dovoljna |
| Dependency audit i Docker infrastruktura | N/A, dependency graph i Docker ugovori ostaju nepromijenjeni |

`SEC-MAINT-001` ostaje zaseban blocker za novi produkcijski deployment.

## Promijenjene i dodane datoteke

- API i Application: `backend/src/Plus5.Api/LessonSessions/LessonClosureEndpoint.cs`,
  `backend/src/Plus5.Api/LessonSessions/LessonSessionEndpoints.cs`,
  `backend/src/Plus5.Application/LessonSessions/LessonClosureContracts.cs`.
- Domain: `backend/src/Plus5.Domain/LessonSessions/LessonClosure.cs`,
  `backend/src/Plus5.Domain/LessonSessions/LessonSession.cs`,
  `backend/src/Plus5.Domain/LessonSessions/LessonSessionOperation.cs`.
- Infrastructure: `backend/src/Plus5.Infrastructure/Evidence/EfEvidenceEmissionService.cs`,
  `backend/src/Plus5.Infrastructure/LessonSessions/EfLessonClosureService.cs`,
  `backend/src/Plus5.Infrastructure/LessonSessions/EfLessonClosureService.Read.cs`,
  `backend/src/Plus5.Infrastructure/LessonSessions/EfLiveLessonSummaryQuery.cs`.
- Persistence: `backend/src/Plus5.Infrastructure/Persistence/LessonClosurePersistenceConfigurations.cs`,
  `backend/src/Plus5.Infrastructure/Persistence/LessonSessionPersistenceConfigurations.cs`,
  `backend/src/Plus5.Infrastructure/Persistence/PersistenceServiceCollectionExtensions.cs`,
  `backend/src/Plus5.Infrastructure/Persistence/Plus5DbContext.cs`,
  `backend/src/Plus5.Infrastructure/Persistence/Migrations/20261213220022_AddLessonClosure.cs`,
  `backend/src/Plus5.Infrastructure/Persistence/Migrations/20261213220022_AddLessonClosure.Designer.cs`,
  `backend/src/Plus5.Infrastructure/Persistence/Migrations/Plus5DbContextModelSnapshot.cs`.
- Backend testovi: `backend/tests/Plus5.Api.Tests/Evidence/EvidenceCallerTransactionSqlTests.cs`,
  `backend/tests/Plus5.Api.Tests/Evidence/EvidenceEventSqlTests.cs`,
  `backend/tests/Plus5.Api.Tests/LessonSessions/LessonClosureApiTests.cs`,
  `backend/tests/Plus5.Api.Tests/LessonSessions/LessonClosureSqlTests.cs`.
- Frontend: `frontend/src/app/AppRoutes.tsx`, `frontend/src/board/LessonClosurePage.tsx`,
  `frontend/src/board/LessonClosurePage.css`, `frontend/src/board/lessonClosureApi.ts`,
  `frontend/src/board/LiveLessonSummaryPage.tsx`, `frontend/src/board/TeacherBoardPage.tsx`.
- Frontend testovi: `frontend/tests/LessonClosurePage.test.tsx`,
  `frontend/tests/TeacherBoardPage.test.tsx`, `frontend/tests/visual/phase105.mjs`.
- Dokumentacija: `docs/ROADMAP.md`, `docs/OPEN_QUESTIONS.md`, `docs/DECISION_LOG.md`,
  `docs/LESSON_CLOSURE.md`, `docs/summaries/PHASE_10.5_EVIDENCE_TRANSACTION_GATE_SUMMARY.md`,
  `docs/summaries/PHASE_10.5_LESSON_CLOSURE_SUMMARY.md`.
- Vizualni dokazi: `docs/visual-acceptance/phase-10.5/README.md`,
  `docs/visual-acceptance/phase-10.5/canonical.png`,
  `docs/visual-acceptance/phase-10.5/lesson-closure-desktop-1536x1024.png`,
  `docs/visual-acceptance/phase-10.5/lesson-closure-mobile-390x844.png`,
  `docs/visual-acceptance/phase-10.5/measurements.json`.
