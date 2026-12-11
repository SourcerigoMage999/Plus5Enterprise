# Phase 10.4 — Live Lesson Summary and Plan-vs-Executed

## Status

**FINAL LOCKED — SA odobreno 2026-12-11.**

SA je odobrio implementaciju 2026-12-11. Contract i pet odluka zabilježeni su u
[LIVE_LESSON_SUMMARY.md](../LIVE_LESSON_SUMMARY.md) i ADR-0036.

## Implementirano

- Sažetak sata s Ploče prikazuje cilj exact Ready plana, tada planirane aktivnosti,
  trenutačni runtime redoslijed i redoslijed stvarnih startova. `Partial` i `Skipped`
  imaju zasebne statusne brojače. Samo `Completed` ulazi u punu dovršenost.
- SQL presjek razdvaja elapsed vrijeme, aktivno trajanje iz audit intervala, planirano
  trajanje i preostalo planirano opterećenje. Nepotpuni audit daje nedostupnu mjeru.
- Operativna točnost koristi posljednji efektivni rezultat po sudioniku, aktivnosti,
  usage segmentu i exact Task verziji. Neobjavljeni Deferred feedback skriva točnost
  cijelog obuhvaćenog opsega prije serijalizacije. Grupni zbir koristi izvorni participant
  snapshot i odvojeno prikazuje sudionike bez predaje.
- Detalj aktivnosti prikazuje planirane attachmente, stvarne exact-version usage segmente,
  povijesne Task verzije i audit prijelaze. Zamjene i povratak na raniju verziju ostaju
  zasebni zapisi. Poveznice vode na postojeću Ploču i individualnu dijagnostiku 10.3.

## API, sigurnost i persistence

`GET /api/v1/lesson-sessions/{lessonSessionId}/live-summary` koristi postojeću Teacher
politiku i owner scope. `activityId` i `participantId` mogu suziti opseg. `activityPage`,
`participantPage` i `historyPage` ograničavaju svaku vraćenu kolekciju na 25 redaka.
Endpoint vraća privacy-safe `404`, `Cache-Control: no-store` i `503` kad privremeno
ne može dobiti konzistentan presjek. SQL čitanje koristi serializable transakciju i
shared lock na postojećem resursu za mutacije istog sata.

Read-only projekcija koristi postojeće tablice i audit. Phase 10.4 nema promjene
sheme, migracije, backfilla ni novih write operacija. Izvan faze su završetak sata,
Evidence finalization, Mastery/Readiness, Attendance, bilješke, follow-up, AI preporuke
i predviđanje završetka sata.

## Validacija

| Provjera | Rezultat |
|---|---|
| Release build | PASS, 0 warninga i grešaka |
| Ciljani backend | 2/2, uključujući Teacher/API granicu i stvarni SQL Server test |
| SQL Server | PASS. Exact Ready baseline nakon novije Ready verzije, runtime redoslijed, pauza/nastavak, `Partial`, grupni snapshot, miješani Deferred, efektivni ispravak i usage A→B→A. |
| Architecture | 4/4 |
| Frontend | 5/5, lint, typecheck i production build PASS. Vite prijavljuje upozorenje o veličini chunka. |
| Visual acceptance | PASS. Stvarni login i SQL-backed API, dvije snimke, provjera povijesti materijala i povratka na Ploču. Bez horizontalnog overflowa, preklapanja akcija s profilom, browser grešaka ili poslovnih upisa iz browsera. |
| EF drift/migration | N/A, shema nepromijenjena |
| Full regression | N/A — targeted phase validation is sufficient. |
| Dependency audit | N/A — dependency graph unchanged. |
| Docker infrastructure validation | N/A — infrastructure unchanged. |

`SEC-MAINT-001` ostaje zaseban blocker za novi produkcijski deployment. Lokalna
validacija koristila je Release artefakte ciljanog SDK runnera i izolirane SQL baze.

## Promijenjene i dodane datoteke

- API: `backend/src/Plus5.Api/LessonSessions/LessonSessionEndpoints.cs`,
  `backend/src/Plus5.Api/LessonSessions/LiveLessonSummaryEndpoint.cs`.
- Application: `backend/src/Plus5.Application/LessonSessions/LiveLessonSummaryContracts.cs`.
- Infrastructure: `backend/src/Plus5.Infrastructure/LessonSessions/EfLiveLessonSummaryQuery.cs`,
  `backend/src/Plus5.Infrastructure/LessonSessions/EfLiveLessonSummaryQuery.History.cs`,
  `backend/src/Plus5.Infrastructure/Persistence/PersistenceServiceCollectionExtensions.cs`.
- Backend testovi: `backend/tests/Plus5.Api.Tests/LessonSessions/LiveLessonSummaryApiTests.cs`,
  `backend/tests/Plus5.Api.Tests/LessonSessions/LiveLessonSummarySqlTests.cs`.
- Frontend: `frontend/src/app/AppRoutes.tsx`, `frontend/src/board/TeacherBoardPage.tsx`,
  `frontend/src/board/LiveLessonSummaryPage.tsx`, `frontend/src/board/LiveLessonSummaryPage.css`,
  `frontend/src/board/liveLessonSummaryApi.ts`.
- Frontend provjere: `frontend/tests/LiveLessonSummaryPage.test.tsx`,
  `frontend/tests/visual/phase104.mjs`.
- Dokumentacija: `docs/LIVE_LESSON_SUMMARY.md`, `docs/DECISION_LOG.md`, `docs/OPEN_QUESTIONS.md`,
  `docs/ROADMAP.md`, `docs/summaries/PHASE_10.4_LIVE_LESSON_SUMMARY.md`.
- Vizualni dokazi: `docs/visual-acceptance/phase-10.4/README.md`,
  `docs/visual-acceptance/phase-10.4/canonical.png`,
  `docs/visual-acceptance/phase-10.4/live-summary-desktop-1536x1024.png`,
  `docs/visual-acceptance/phase-10.4/live-summary-mobile-390x844.png`,
  `docs/visual-acceptance/phase-10.4/measurements.json`.

## Sljedeća faza

Phase 10.5 zahtijeva zaseban SA contract za završetak i poništavanje sata, Evidence
finalization i follow-up. Otvoren je dokumentacijski gate za Phase 10.5.
