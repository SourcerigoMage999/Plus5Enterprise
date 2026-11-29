# Phase 10.2 — Universal Activity Runtime and Attempt Capture

## Status

**FINAL LOCKED — SA odobreno 2026-11-29.**

Odobrenje se temelji na dostavljenoj dokumentaciji i prijavljenoj validaciji. Ne obuhvaća
neovisnu provjeru izvornog koda ni odobrenje produkcijskog deploymenta.

## Implementirano

- Teacher-led izvođenje na postojećoj Ploči, s odabirom aktivnosti, pauzom, nastavkom,
  završetkom te auditiranim razlozima za djelomično izvođenje i preskakanje.
- Ad-hoc aktivnosti i Knowledge Block intervencije. Pokretanje intervencije pauzira
  prethodnu aktivnost, čija pozicija ostaje dostupna pri nastavku.
- Promjena materijala zatvara prethodni segment i zapisuje točnu novu verziju. Prikaz
  nastavnog opisa i tekstualnog sadržaja prezentacije provjerava prava uporabe.
- Teacher bira jednog sudionika prije spremanja single-choice Quick Check odgovora.
  Server određuje redni broj i bodovanje iz exact TaskVersiona. SQL commit je izvor
  snimljenog rezultata i oporavka.
- Immediate i Deferred feedback, auditirani ispravci, lokalni Student View i odvojeni
  pokazatelji napretka i točnosti. V1 koristi gornju granicu od tri pokušaja iz SA odluke.
- Phase 10.2 čuva provenance za kasniju finalizaciju. Ready plan, Evidence i projekcije
  znanja ostaju netaknuti.

## Persistence i API

Migracija `20261129182024_AddUniversalActivityRuntime` dodaje participant snapshot,
povijest korištenja materijala, pokušaje, ispravke i activity audit. Postojeći runtime
zapisi dobivaju participant snapshot prema izvornom vremenu starta. Originalne Phase 10.1
migracije i Ready planovi nisu mijenjani.

Postojeći `GET /api/v1/lesson-sessions/{id}` dobiva runtime podatke. Pod istim Teacher
scopeom dodani su read endpointi za Knowledge Blockove i tekst nastavnog sadržaja te
tipizirani write endpointi za activity lifecycle, ad-hoc, material/task izbor, Attempt,
feedback i ispravak. Novi writeovi zahtijevaju CSRF, bounded input, OperationId i očekivanu
reviziju. SQL guardovi štite exact reference, redni broj, bodovanje i nepromjenjivost
izvornog Attempta.

## Validacija

| Provjera | Rezultat |
|---|---|
| Release build | PASS, 0 warninga i grešaka |
| Ciljani backend | 4/4, uključujući 3 stvarna SQL testa |
| SQL/EF | Migracije na testnim bazama i lokalni upgrade prošli. EF model nema drift. Generiran idempotentni script. |
| Architecture | 4/4 |
| Frontend | 5/5, lint i production build s typecheckom |
| Visual acceptance | Stvarni prikaz aktivne aktivnosti na desktopu i mobitelu. Bez document overflowa, preklapanja headera ili browser grešaka. |
| Full regression | N/A — targeted phase validation is sufficient. |
| Dependency audit | N/A — dependency graph unchanged. |
| Docker infrastructure validation | N/A — infrastructure unchanged. |

SQL testovi provjeravaju grupnu izolaciju, paralelne upise, retry istog OperationId-ja,
skrivanje odgođenog rezultata, recovery, pause/resume, promjenu materijala, ispravak izvornog
unosa i izostanak Evidence/Mastery upisa. Visual evidence pokriva stvarni lifecycle
aktivnosti. Interaktivni Quick Check provjeren je zasebno ciljanim SQL i frontend testovima.

### SEC-MAINT-001 — produkcijski deployment blokiran

Standardni Docker restore prijavio je postojeće NU1902/NU1903 advisories za transitive
`System.Security.Cryptography.Pkcs` i `System.Security.Cryptography.Xml`. Lockfileovi su
ostali isti. Lokalni browser evidence koristio je prethodno izgrađene Release artefakte
iz ciljanog SDK runnera. Standardni Docker restore/build nije prošao. SA je prihvatio
feature i zaključao business contract. Novi produkcijski deployment čeka zaseban
security maintenance iz `OPEN_QUESTIONS.md`.

## Odluke i granice

ADR-0034 opisuje Teacher-mediated unos, exact reference i odvojenu Evidence granicu.
Phase 10.2 ne uvodi remote Student račune ni self-paced način rada, dodatne procjenjive
renderere, zaseban player za binarne Presentation resurse, generirani feedback ili
teacher-assessed Evidence.

Sljedeća faza je 10.3. Prije implementacije SA mora zaključati individualne dijagnostičke
prikaze, efektivne ispravke, vidljivost Deferred feedbacka i zaštitu podataka učenika.
Closure i Evidence finalization ostaju Phase 10.5.

## Promijenjene i dodane datoteke

- API: `backend/src/Plus5.Api/LessonSessions/LessonSessionEndpoints.cs`.
- Application: `backend/src/Plus5.Application/LessonSessions/ActivityRuntimeContracts.cs`,
  `backend/src/Plus5.Application/LessonSessions/LessonSessionContracts.cs`.
- Domain: `backend/src/Plus5.Domain/LessonSessions/ActivityRuntimeEntities.cs`,
  `backend/src/Plus5.Domain/LessonSessions/LessonSessionActivity.cs`,
  `backend/src/Plus5.Domain/LessonSessions/LessonSessionOperation.cs`.
- Runtime persistence: `backend/src/Plus5.Infrastructure/LessonSessions/EfActivityRuntimeService.cs`,
  `backend/src/Plus5.Infrastructure/LessonSessions/EfLessonSessionService.cs`.
- EF konfiguracija: `backend/src/Plus5.Infrastructure/Persistence/ActivityRuntimePersistenceConfigurations.cs`,
  `backend/src/Plus5.Infrastructure/Persistence/LessonSessionPersistenceConfigurations.cs`,
  `backend/src/Plus5.Infrastructure/Persistence/PersistenceServiceCollectionExtensions.cs`,
  `backend/src/Plus5.Infrastructure/Persistence/Plus5DbContext.cs`.
- Migracija: `backend/src/Plus5.Infrastructure/Persistence/Migrations/20261129182024_AddUniversalActivityRuntime.cs`,
  `backend/src/Plus5.Infrastructure/Persistence/Migrations/20261129182024_AddUniversalActivityRuntime.Designer.cs`,
  `backend/src/Plus5.Infrastructure/Persistence/Migrations/Plus5DbContextModelSnapshot.cs`.
- Frontend: `frontend/src/board/ActivityRuntime.tsx`, `frontend/src/board/ActivityRuntime.css`,
  `frontend/src/board/TeacherBoardPage.tsx`, `frontend/src/board/boardApi.ts`.
- Testovi: `backend/tests/Plus5.Api.Tests/LessonSessions/LessonSessionRuntimeTests.cs`,
  `frontend/tests/TeacherBoardPage.test.tsx`, `frontend/tests/visual/phase102.mjs`.
- Contracti i summary: `docs/UNIVERSAL_ACTIVITY_RUNTIME.md`, `docs/DECISION_LOG.md`,
  `docs/OPEN_QUESTIONS.md`, `docs/PERSISTENCE.md`, `docs/ROADMAP.md`,
  `docs/summaries/PHASE_10.2_UNIVERSAL_ACTIVITY_RUNTIME_SUMMARY.md`.
- Dokazi: `docs/visual-acceptance/phase-10.2/README.md`,
  `docs/visual-acceptance/phase-10.2/canonical.png`,
  `docs/visual-acceptance/phase-10.2/activity-runtime-desktop-1536x1024.png`,
  `docs/visual-acceptance/phase-10.2/activity-runtime-mobile-390x844.png`,
  `docs/visual-acceptance/phase-10.2/measurements.json`.
