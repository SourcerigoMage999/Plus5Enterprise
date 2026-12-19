# Phase 11.2 — Povijesni detalj održanog sata (7.2)

**FINAL LOCKED — SA odobreno 2026-12-19.** SA je prihvatio dokumentaciju, vizualne
dokaze i prijavljene rezultate provjera.
Phase 11.1 je FINAL LOCKED uz SA odobrenje od 2026-12-14.

## Isporuka i odluke

- `/history/:lessonSessionId` prikazuje održani ili poništeni sat iz istog zapisa.
  Ulaz iz Povijesti prenosi filtre i redoslijed. Susjedni sati koriste isti autorizirani
  upit. Potvrđeni završetak sata otvara njegov povijesni detalj.
- Usporedba koristi točnu Ready verziju, planirani i runtime redoslijed, redoslijed stvarnih startova,
  spremljene razloge za Partial i Skipped, ad-hoc aktivnosti i izmjereno aktivno trajanje gdje je dokazivo.
  Povijest aktivnosti prikazuje planirane materijale i svaki stvarni segment A → B → A s vezanim verzijama zadataka.
- Grupni prikaz koristi izvorni participant snapshot. Zasebni autorizirani pregled prikazuje izvorne i
  efektivne Attempts i ispravke odabranog sudionika uz Phase 10.3 Deferred redakciju.
- Closure manifest prikazuje odluku pri završetku i današnju valjanost Evidence lanca. Povijest lanca čuva
  točne Observation, Correction, Invalidation i Knowledge Component reference. Skriveni Deferred kandidat
  prikazuje generički status izostavljanja. Slobodni razlog ostaje redigiran na serveru.
- Void audit čuva izvorni završetak, vrijeme i razlog poništavanja, invalidacije i kalendarski status
  `Held`. Bilješka, opažene poteškoće, prijedlog domaće zadaće i sljedeći korak čitaju se iz spremljenog zapisa.

## Tehničke granice

- `GET /api/v1/lesson-sessions/{lessonSessionId}/history` koristi Teacher policy, provjeru vlasništva,
  ograničene stranice, privacy-safe `404`, `Cache-Control: no-store` i konzistentni SQL presjek.
  Učitavanje sudionikovih Attempts koristi postojeći 10.3 Diagnostic API s njegovom paginacijom.
- Postojeće 10.4 projekcije vode trajanje i operativnu točnost. Audit i Evidence dolaze iz commitanih
  zapisa i exact izvora. Čitanje ostavlja Lessons, Attempts, Evidence i Mastery bez upisa.
- Shema i migracije nisu mijenjane. Povijesni Mastery prije i nakon sata označen je kao nedostupan
  prema ADR-0038. Zadaća i follow-up prikazuju postojeće tekstualne zapise. Booking, dodjela, izmjene
  i izvoz pripadaju zasebnim contractima.

## Validacija

| Gate | Rezultat |
| --- | --- |
| .NET Release | PASS, 0 grešaka i upozorenja |
| Ciljani backend, autorizacija i SQL | PASS 7/7, uključujući stvarni SQL Server za povijest grupe, verzije, Deferred, susjede, Evidence ispravak i void te regresije 10.3 i 10.4 |
| Architecture | PASS 4/4 |
| Frontend | PASS 15/15 u ciljanim datotekama. Lint, typecheck i production build prošli su |
| Visual acceptance | PASS, stvarni Edge i API, HTTP 200 na desktopu i mobitelu. [Dokaz](../visual-acceptance/phase-11.2/README.md) |
| EF migracija, full regression, dependency audit i Docker infrastruktura | N/A u ovom opsegu prema STRICT VALIDATION BUDGET-u |

Viteova postojeća preporuka o veličini bundlea ostaje neblokirajući maintenance nalaz.
`SEC-MAINT-001` ostaje zaseban blocker za novi produkcijski deployment. Phase 12.1 Homework
overview ima otvoren dokumentacijski gate u ROADMAP-u.

## Promijenjene i dodane datoteke

- API i Application — `backend/src/Plus5.Api/LessonSessions/LessonHistoryEndpoint.cs`,
  `backend/src/Plus5.Api/LessonSessions/LessonSessionEndpoints.cs`,
  `backend/src/Plus5.Application/LessonSessions/LessonHistoryDetailContracts.cs`.
- Infrastructure — `backend/src/Plus5.Infrastructure/LessonSessions/EfLessonHistoryQuery.cs`,
  `backend/src/Plus5.Infrastructure/LessonSessions/EfLessonHistoryQuery.Detail.cs`,
  `backend/src/Plus5.Infrastructure/LessonSessions/EfLessonHistoryQuery.Evidence.cs`,
  `backend/src/Plus5.Infrastructure/LessonSessions/EfLiveLessonSummaryQuery.cs`,
  `backend/src/Plus5.Infrastructure/Persistence/PersistenceServiceCollectionExtensions.cs`.
- Backend testovi — `backend/tests/Plus5.Api.Tests/LessonSessions/LessonHistoryApiTests.cs`,
  `backend/tests/Plus5.Api.Tests/LessonSessions/LessonHistoryDetailSqlTests.cs`.
- Frontend rute i postojeći prikazi — `frontend/src/app/AppRoutes.tsx`, `frontend/src/app/navigation.ts`,
  `frontend/src/board/LessonClosurePage.tsx`, `frontend/src/board/LiveLessonSummaryPage.tsx`,
  `frontend/src/board/StudentDiagnosticPage.tsx`.
- Povijest — `frontend/src/history/HistoricalAttemptPanel.tsx`, `frontend/src/history/LessonHistoryDetailPage.css`,
  `frontend/src/history/LessonHistoryDetailPage.tsx`, `frontend/src/history/LessonHistoryEvidencePanel.tsx`,
  `frontend/src/history/LessonHistoryPage.tsx`, `frontend/src/history/historyDate.ts`,
  `frontend/src/history/historyNavigation.ts`, `frontend/src/history/lessonHistoryDetailApi.ts`,
  `frontend/src/history/useHistoryRead.ts`.
- Frontend testovi — `frontend/tests/LessonClosurePage.test.tsx`, `frontend/tests/LessonHistoryDetailPage.test.tsx`,
  `frontend/tests/LessonHistoryPage.test.tsx`, `frontend/tests/visual/phase112.mjs`.
- Dokumentacija — `docs/DECISION_LOG.md`, `docs/OPEN_QUESTIONS.md`, `docs/ROADMAP.md`,
  `docs/SESSION_HISTORY.md`, `docs/summaries/PHASE_11.1_LESSON_HISTORY_LIST_SUMMARY.md`,
  `docs/summaries/PHASE_11.2_LESSON_HISTORY_DETAIL_SUMMARY.md`.
- Vizualni dokaz — `docs/visual-acceptance/phase-11.2/README.md`,
  `docs/visual-acceptance/phase-11.2/canonical-group.png`, `docs/visual-acceptance/phase-11.2/canonical-individual.png`,
  `docs/visual-acceptance/phase-11.2/lesson-detail-desktop-1536x1024.png`,
  `docs/visual-acceptance/phase-11.2/lesson-detail-mobile-390x844.png`, `docs/visual-acceptance/phase-11.2/measurements.json`.
