# Phase 11.1 — Povijest sati (7.1)

**FINAL LOCKED — SA odobreno 2026-12-14.** SA je prihvatio implementaciju na temelju
dokumentacije, vizualnih dokaza i prijavljene validacije. ADR-0038 i TECH-11-01 su zadovoljeni.

## Implementirano

- `/history` iz Ploče i Digitalnog dosjea. Popis prikazuje jedan red po stvarno
  završenom `LessonSession` zapisu, razlikuje `Completed` i `Voided` te čuva izvorni
  datum, točan Ready kontekst i izvorni group participant snapshot.
- Server-side pretraga, filtri, povijesne opcije, kronološki keyset (25 zadano, 50 najviše)
  i Brzi pregled zadnjih sedam lokalnih dana u istom autoriziranom filtriranom opsegu.
  Poništeni sati ostaju dostupni za pregled i ne ulaze u operativne agregate.
- Datum koristi granice `Europe/Zagreb` uz zasebni spremljeni zone ID za prikaz zakazanog
  intervala. UTC ostaje redoslijed. Proteklo vrijeme razlikuje se od zakazanog intervala.
- Server ponovno koristi Phase 10.4 agregaciju operativne točnosti i izostavlja skriveni
  Deferred rezultat prije serijalizacije. Učenički filter grupnog sata koristi točnost
  odabranog sudionika. Brzi pregled koristi spremljene ishode cilja, broj održanih sati i
  prosječno proteklo trajanje. Povijesni naslov koristi označeni spremljeni cilj plana.
- Postojeći 10.5 record zadržava povratak na iste filtre, pretragu i stranicu. Shell
  koristi Ploču kao navigacijski kontekst, uz odvojeni prostor za akcije ispod profila.

## API, sigurnost i persistence

- `GET /api/v1/lesson-sessions/history` i `GET /api/v1/lesson-sessions/history/options`.
  Teacher identitet dolazi iz sesije. Filtri i povijesne opcije primjenjuju vlasništvo,
  a datumski kriteriji koriste poluotvoreni UTC interval. Odgovori imaju `Cache-Control: no-store`.
- Stranica, točnost i zbirni podaci potječu iz konzistentnog SQL presjeka. Keyset veže
  posljednji start i ID uz normalizirani filter i poredak. Neprikazivi učenički ili grupni
  kontekst koristi privacy-safe `404`. Bilješke, odgovori i ispravci izostavljeni su iz popisa.
- Query koristi postojeće tablice i verzionirane reference. Phase 10.4 i 11.1 dijele izvorni
  izračun efektivne točnosti i redakcije. Ostali zaključani contracti ostaju mjerodavni.
  Shema i migracije nisu mijenjane. Povijesni GET ne mijenja runtime, Evidence ili Mastery.

## Validacija

| Gate | Rezultat |
| --- | --- |
| Release build | PASS, 0 upozorenja i 0 grešaka |
| Phase 11.1 ciljani backend | PASS 4/4, autorizacija i `no-store`, dvije DST granice te jedan stvarni SQL test |
| Phase 10.4 zahvaćena točnost | PASS 2/2, postojeći API i stvarni SQL s ispravkom i Deferred objavom |
| SQL | PASS, stvarni SQL Server potvrdio filtre, keyset kod jednakog starta, exact Ready verziju, participant snapshot, neobjavljeni Deferred i odvajanje `Voided` od agregata |
| Architecture | PASS 4/4 |
| Ciljani frontend | PASS 11/11, povijest, povratni kontekst, closure, dosje i shell. Lint, typecheck i production build PASS |
| Visual acceptance | PASS, 1536×1024 i 390×844, oba GET-a HTTP 200 bez overflowa, browser grešaka ili preklapanja s profilom. [Dokaz](../visual-acceptance/phase-11.1/README.md) |
| Migracija / full regression / dependency audit / Docker infrastruktura | N/A prema STRICT VALIDATION BUDGET-u. Relevantna shema, dependency graph i Docker ugovori ostaju nepromijenjeni |

Vite prijavljuje postojeću preporuku o veličini bundlea. `SEC-MAINT-001` ostaje zaseban
blocker za novi produkcijski deployment. Stvarni browser dokaz koristi izoliranu demo bazu
sa sintetičkim podacima i redovnim Teacher workflowom.

## Granica i sljedeća podfaza

11.2 ima odobrenje za implementaciju. Odobreni opseg obuhvaća zaseban detalj 7.2, exact Ready
usporedbu s izvedbom, Attempts i ispravke, Evidence lineage i void audit. Povijesni Mastery,
izvoz, dijeljenje i write workflowi ostaju u zasebnim contractima.

## Promijenjene i dodane datoteke

- API i Application: `backend/src/Plus5.Api/LessonSessions/LessonHistoryEndpoint.cs`,
  `backend/src/Plus5.Api/LessonSessions/LessonSessionEndpoints.cs`,
  `backend/src/Plus5.Application/LessonSessions/LessonHistoryContracts.cs`.
- Infrastructure: `backend/src/Plus5.Infrastructure/LessonSessions/EfLessonHistoryQuery.cs`,
  `backend/src/Plus5.Infrastructure/LessonSessions/EfLessonHistoryQuery.Filtering.cs`,
  `backend/src/Plus5.Infrastructure/LessonSessions/EfLessonHistoryQuery.Options.cs`,
  `backend/src/Plus5.Infrastructure/LessonSessions/EfLiveLessonSummaryQuery.cs`,
  `backend/src/Plus5.Infrastructure/LessonSessions/LessonHistoryScope.cs`,
  `backend/src/Plus5.Infrastructure/LessonSessions/LessonOperationalAccuracy.cs`,
  `backend/src/Plus5.Infrastructure/Persistence/PersistenceServiceCollectionExtensions.cs`.
- Backend testovi: `backend/tests/Plus5.Api.Tests/LessonSessions/LessonHistoryApiTests.cs`,
  `backend/tests/Plus5.Api.Tests/LessonSessions/LessonHistorySqlTests.cs`.
- Frontend: `frontend/src/app/AppRoutes.tsx`, `frontend/src/app/AppShell.tsx`,
  `frontend/src/app/navigation.ts`, `frontend/src/board/BoardLandingPage.tsx`,
  `frontend/src/board/LessonClosurePage.tsx`, `frontend/src/students/StudentDossierPage.tsx`,
  `frontend/src/history/HistoryOptionPicker.tsx`, `frontend/src/history/LessonHistoryPage.css`,
  `frontend/src/history/LessonHistoryPage.tsx`, `frontend/src/history/historyNavigation.ts`,
  `frontend/src/history/lessonHistoryApi.ts`, `frontend/src/history/useHistoryRead.ts`.
- Frontend test i browser runner: `frontend/tests/LessonHistoryPage.test.tsx`, `frontend/tests/visual/phase111.mjs`.
- Dokumentacija: `docs/DECISION_LOG.md`, `docs/OPEN_QUESTIONS.md`, `docs/ROADMAP.md`,
  `docs/SESSION_HISTORY.md`, `docs/summaries/PHASE_11.1_LESSON_HISTORY_LIST_SUMMARY.md`.
- Vizualni dokaz: `docs/visual-acceptance/phase-11.1/README.md`, `docs/visual-acceptance/phase-11.1/canonical.png`,
  `docs/visual-acceptance/phase-11.1/lesson-history-desktop-1536x1024.png`,
  `docs/visual-acceptance/phase-11.1/lesson-history-mobile-390x844.png`, `docs/visual-acceptance/phase-11.1/measurements.json`.
