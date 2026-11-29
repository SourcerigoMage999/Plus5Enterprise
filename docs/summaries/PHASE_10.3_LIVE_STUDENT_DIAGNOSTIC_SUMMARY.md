# Phase 10.3 — Live Student Diagnostic

## Status

**FINAL LOCKED — SA odobreno 2026-11-29.**

SA je prihvatio dostavljene dokaze, kompatibilnost contracta i ispunjen STRICT VALIDATION
BUDGET. Administrativno zaključavanje ne zahtijeva novu izvršnu validaciju.

SA je odobrio canonical contract i implementaciju 2026-11-29. Odluke su zapisane u
`LIVE_STUDENT_DIAGNOSTIC.md` i ADR-0035, uključujući TECH-10.3-01 i TECH-10.3-02.

## Implementirano

- Teacher može s Ploče otvoriti dijagnostiku odabranog sudionika za odabranu aktivnost
  ili sve aktivnosti istog sata. Na raspolaganju su osvježenje, navigacija između
  sudionika, povratak na Ploču i povezivanje s postojećim Board akcijama.
- Povijest čuva exact `MaterialVersion` i `AssessableTaskVersion`, uključujući
  materijal arhiviran nakon uporabe. Prikaz razdvaja izvorni i efektivni odgovor,
  prikazuje lanac ispravaka i koristi postojeće exact-version Knowledge veze.
- Prije objave Deferred feedbacka projekcija izostavlja ishod, bodove i izvedene
  indikatore. Nakon objave oznaka moguće poteškoće zahtijeva najmanje dva pokušaja i
  netočan zadnji efektivni rezultat. Ispravak tog rezultata ažurira oznaku.
- API `GET /api/v1/lesson-sessions/{lessonSessionId}/participants/{participantId}/diagnostic`
  zahtijeva Teacher pristup i vlasništvo nad satom i sudionikom. Odgovor koristi
  `Cache-Control: no-store` i ograničen keyset cursor vezan uz korisnika i opseg.
  Nastavak paginacije zadržava granicu Attempt upisa s prve stranice i pri svakom čitanju
  uzima trenutačno commitane ispravke i stanje objave.
- Projekcija koristi postojeću shemu i transakcijski runtime lock. Dijagnostika nema
  vlastite upise, migraciju, Evidence finalization ni Mastery/Readiness izračun.

## Validacija

| Provjera | Rezultat |
|---|---|
| Release build | PASS, 0 warninga i grešaka |
| Ciljani backend | 2/2, uključujući API autorizaciju i jedan stvarni SQL test |
| SQL Server | PASS, postojeće migracije primijenjene na izoliranoj bazi. Provjereni mixed-version, ispravci, Deferred objava i stabilan nastavak nakon novih upisa. |
| Architecture | 4/4 |
| Frontend | 5/5. Lint, typecheck i production build PASS. Vite prijavljuje upozorenje o veličini chunka. |
| Visual acceptance | PASS. Stvarni login, diagnostic HTTP 200, ispravak iz SQL-a i povratak na Ploču na 1536 × 1024 i 390 × 844. Bez horizontalnog overflowa, preklapanja akcija i profila, browser grešaka ili poslovnih upisa iz browsera. |
| Full regression | N/A — targeted phase validation is sufficient. |
| Dependency audit | N/A — dependency graph unchanged. |
| Docker infrastructure validation | N/A — infrastructure unchanged. |

Ciljani Release build koristio je prethodno obnovljene pakete. `SEC-MAINT-001` ostaje
zaseban blocker za novi produkcijski deployment prema `OPEN_QUESTIONS.md`.

## Promijenjene i dodane datoteke

- API: `backend/src/Plus5.Api/LessonSessions/LessonSessionEndpoints.cs`,
  `backend/src/Plus5.Api/LessonSessions/StudentDiagnosticEndpoint.cs`.
- Application: `backend/src/Plus5.Application/LessonSessions/StudentDiagnosticContracts.cs`.
- Infrastructure: `backend/src/Plus5.Infrastructure/LessonSessions/EfStudentDiagnosticQuery.cs`,
  `backend/src/Plus5.Infrastructure/Persistence/PersistenceServiceCollectionExtensions.cs`.
- Backend testovi: `backend/tests/Plus5.Api.Tests/LessonSessions/LessonSessionRuntimeTests.cs`,
  `backend/tests/Plus5.Api.Tests/LessonSessions/StudentDiagnosticApiTests.cs`,
  `backend/tests/Plus5.Api.Tests/LessonSessions/StudentDiagnosticSqlTests.cs`.
- Frontend: `frontend/src/app/AppRoutes.tsx`, `frontend/src/board/ActivityRuntime.tsx`,
  `frontend/src/board/TeacherBoardPage.tsx`, `frontend/src/board/StudentDiagnosticPage.tsx`,
  `frontend/src/board/StudentDiagnosticPage.css`, `frontend/src/board/studentDiagnosticApi.ts`.
- Frontend provjere: `frontend/tests/StudentDiagnosticPage.test.tsx`,
  `frontend/tests/visual/phase103.mjs`.
- Dokumentacija: `docs/LIVE_STUDENT_DIAGNOSTIC.md`, `docs/DECISION_LOG.md`,
  `docs/OPEN_QUESTIONS.md`, `docs/ROADMAP.md`, `docs/summaries/PHASE_10.3_LIVE_STUDENT_DIAGNOSTIC_SUMMARY.md`.
- Vizualni dokazi: `docs/visual-acceptance/phase-10.3/README.md`,
  `docs/visual-acceptance/phase-10.3/canonical.png`,
  `docs/visual-acceptance/phase-10.3/student-diagnostic-desktop-1536x1024.png`,
  `docs/visual-acceptance/phase-10.3/student-diagnostic-mobile-390x844.png`,
  `docs/visual-acceptance/phase-10.3/measurements.json`.
