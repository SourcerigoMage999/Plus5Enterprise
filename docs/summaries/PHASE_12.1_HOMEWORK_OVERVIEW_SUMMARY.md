# Phase 12.1 — Pregled domaćih zadaća (8.1)

**FINAL LOCKED — SA odobreno 2026-12-29.** SA je prihvatio funkcionalnost, arhitekturu,
vizualne dokaze i SQL integraciju. Završnim pregledom potvrdio je podudarnost priloženog patcha
s opsegom generatora i zatvorio MIG-12.1-01. Vrijede SA-12-01–07 i ADR-0039.

## Cilj i isporuka

Učitelj iz navigacije ili dosjea učenika otvara [pregled](../HOMEWORK_OVERVIEW.md).
Jedna dodjela daje jedan red. Individualni filtar ograničava nazivnike i statuse unutar grupe.
Sačuvani primatelji određuju povijesni opseg. Rok i pregled rada zasebne su činjenice.
Prijedlog iz završetka sata ostaje tekst. Novi račun s praznom bazom nema dodjela.

## Domain i SQL

Migracija AddHomeworkOverview uvodi HomeworkAssignments, HomeworkAssignmentRecipients i
HomeworkSubmissions. Kompozitne veze čuvaju vlasništvo, a aktivacija zaključava skup primatelja.
Jedan identitet po paru dodjela–učenik može postojati bez predaje. Za predaju treba stvarno vrijeme
primitka, a potvrda pregleda ima zaseban trenutak. Nema backfilla ni produkcijskog punjenja.

## API i sigurnost

- GET /api/v1/homework i GET /api/v1/homework/options. Teacher policy, vlasnik iz sesije,
  no-store, 400 za nevaljan zahtjev i jednaki 404 za tuđi i nepostojeći kontekst.
- Stranica od 25 do najviše 50 stavki uz podesivu manju veličinu. Opcije su ograničene na 25.
  Keyset uključuje ključ sortiranja i ID, uz provjeru vlasnika i filtera. Čitanje stranice i ukupnih
  brojača koristi jednu serializable transakciju i jedan trenutak servera.
- SQL prije agregiranja primjenjuje učiteljev opseg. DTO izostavlja odgovore, bilješke, kontakte,
  ocjene i privatni feedback. Bez javnih mutacija ili promjene Evidence i Mastery projekcija.

## Frontend

Ruta /homework podržava šest redova, pretragu po naslovu, izvorne učenike i grupe, rok, razdoblje
dodjele u Europe/Zagreb, izvor, sortiranje i navigaciju po stranicama. Uklanjanje učeničkog filtra
zadržava druge kriterije. Prikaz razlikuje učitavanje, grešku s ponavljanjem, prazan račun i praznu
pretragu. [Usporedba 8.1 i snimke](../visual-acceptance/phase-12.1/README.md).

## Ciljana validacija

| Provjera | Ishod |
| --- | --- |
| Release build | PASS, 0 grešaka i upozorenja |
| Backend HomeworkOverview | PASS 3/3 uključujući API, domenu i stvarni SQL Server |
| SQL | Miješana grupa, podskup, arhiva i izlazak iz grupe, šest tabova, osobni opseg, rok, Zagreb DST, vlasništvo, ograničenja i keyset |
| Migracije | PASS od prazne baze preko MigrateAsync. Nadogradnja s AddLessonClosure idempotentnom skriptom 12.1 dvaput na istoj bazi. EF HasPendingModelChanges() = false |
| Arhitektura | PASS 4/4 DependencyRulesTests |
| Frontend | PASS 5/5 HomeworkPage i LessonHistoryPage. Ciljani lint, typecheck i produkcijski build prošli |
| Browser | PASS desktop i mobile, stvarni login, HTTP 200, bez overflowa, grešaka ili preklapanja |
| Full regression | N/A — targeted phase validation is sufficient. |
| Docker infrastructure validation | N/A — infrastructure unchanged. |
| Dependency audit | N/A, nepromijenjene projektne ovisnosti |

## MIG-12.1-01 — CLOSED / SA ACCEPTED

[SQL nalazi i dokazi](../visual-acceptance/phase-12.1/MIG-12.1-01.md) · [Integrirani diff za SA](../visual-acceptance/phase-12.1/MIG-12.1-01.patch)

Izvorna greška SQL 156 u AddEvidenceEventModel i SQL 207 u AddLessonStructureTimeline
riješene su u design-time generatoru za idempotentne skripte. Opseg je ograničen na puni SQL
37 povijesnih definicija triggera i jedan točno određen UpdatedAtUtc backfill.
Izvorne migracije i runtime put ostaju očuvani.

Release build prošao je s 0 upozorenja i 0 grešaka. Stvarni dotnet ef migrations script --idempotent
preko registrirane tvornice prošao je na praznoj bazi i ponovljen na istoj bazi. Oba prolaza
završila su s 33 migracije, 47 aktivnih i 0 isključenih triggera. Povijest je identična referentnom
MigrateAsync, a nakon normalizacije formatiranja podudara se 47/47 definicija. EF drift i
git diff --check prošli su. SA je prihvatio postojeće funkcionalne i vizualne dokaze.

SA je 2026-12-29 prihvatio ograničenje transformacije na 37 različitih definicija triggera iz 14 imenovanih migracija i jedan potpuni backfill s WHERE uvjetom. Priloženi patch prikazuje integrirani kod. Prihvaćeni testni i vizualni dokazi ostaju važeći.

## Self-review, otvorene granice i sljedeća faza

Provjereni su opseg, read-only izolacija, autorizacija, shema, ciljani testovi i dokumentacija.
SEC-MAINT-001 ostaje zaseban produkcijski blocker. Vite prijavljuje upozorenje o veličini bundlea.
Izrada, dupliciranje, izmjene, životni ciklus kroz API, zaprimanje radova, ocjenjivanje,
Student pristup, podsjetnici i Evidence emission ostaju izvan 12.1. SA je otvorio samo dokumentacijski gate 12.2. Implementacija zahtijeva zasebno odobrenje.

## Promijenjene i dodane datoteke

| Datoteka | Promjena | Svrha |
| --- | --- | --- |
| `backend/src/Plus5.Api/HomeworkEndpoints.cs` | dodano | Model, persistence i Teacher GET |
| `backend/src/Plus5.Api/Program.cs` | izmjena | Model, persistence i Teacher GET |
| `backend/src/Plus5.Application/Homework/HomeworkOverview.cs` | dodano | Model, persistence i Teacher GET |
| `backend/src/Plus5.Domain/Homework/HomeworkAssignment.cs` | dodano | Model, persistence i Teacher GET |
| `backend/src/Plus5.Infrastructure/Homework/EfHomeworkOverviewQuery.cs` | dodano | Model, persistence i Teacher GET |
| `backend/src/Plus5.Infrastructure/Persistence/HomeworkConfigurations.cs` | dodano | Model, persistence i Teacher GET |
| `backend/src/Plus5.Infrastructure/Persistence/Migrations/20261226140235_AddHomeworkOverview.cs` | dodano | SQL i EF model |
| `backend/src/Plus5.Infrastructure/Persistence/Migrations/20261226140235_AddHomeworkOverview.Designer.cs` | dodano | SQL i EF model |
| `backend/src/Plus5.Infrastructure/Persistence/Migrations/Plus5DbContextModelSnapshot.cs` | izmjena | SQL i EF model |
| `backend/src/Plus5.Infrastructure/Persistence/PersistenceServiceCollectionExtensions.cs` | izmjena | Model, persistence i Teacher GET |
| `backend/tests/Plus5.Api.Tests/LessonSessions/HomeworkOverviewApiTests.cs` | dodano | Ciljana provjera |
| `backend/tests/Plus5.Api.Tests/LessonSessions/HomeworkOverviewSqlTests.cs` | dodano | Ciljana provjera |
| `docs/DECISION_LOG.md` | izmjena | Contract i SA sljedivost |
| `docs/HOMEWORK_OVERVIEW.md` | dodano | Contract i SA sljedivost |
| `docs/OPEN_QUESTIONS.md` | izmjena | Contract i SA sljedivost |
| `docs/ROADMAP.md` | izmjena | Contract i SA sljedivost |
| `docs/summaries/PHASE_12.1_HOMEWORK_OVERVIEW_SUMMARY.md` | dodano | Contract i SA sljedivost |
| `docs/visual-acceptance/phase-12.1/canonical.png` | dodano | Dokaz 8.1 |
| `docs/visual-acceptance/phase-12.1/homework-desktop-1536x1024.png` | dodano | Dokaz 8.1 |
| `docs/visual-acceptance/phase-12.1/homework-mobile-390x844.png` | dodano | Dokaz 8.1 |
| `docs/visual-acceptance/phase-12.1/measurements.json` | dodano | Dokaz 8.1 |
| `docs/visual-acceptance/phase-12.1/README.md` | dodano | Dokaz 8.1 |
| `frontend/src/app/AppRoutes.tsx` | izmjena | Teacher pregled, filtri i navigacija |
| `frontend/src/app/AppShell.tsx` | izmjena | Teacher pregled, filtri i navigacija |
| `frontend/src/history/HistoryOptionPicker.tsx` | izmjena | Teacher pregled, filtri i navigacija |
| `frontend/src/homework/homeworkApi.ts` | dodano | Teacher pregled, filtri i navigacija |
| `frontend/src/homework/HomeworkPage.css` | dodano | Teacher pregled, filtri i navigacija |
| `frontend/src/homework/HomeworkPage.tsx` | dodano | Teacher pregled, filtri i navigacija |
| `frontend/src/students/StudentDossierPage.tsx` | izmjena | Teacher pregled, filtri i navigacija |
| `frontend/tests/HomeworkPage.test.tsx` | dodano | Ciljana provjera |
| `frontend/tests/visual/phase121.mjs` | dodano | Dokaz 8.1 |
| `docs/visual-acceptance/phase-12.1/MIG-12.1-01.md` | dodano | SQL dijagnostika i usporedba |
| `docs/visual-acceptance/phase-12.1/MIG-12.1-01.patch` | dodano | Integrirani generator i design-time registracija |
| `backend/src/Plus5.Infrastructure/Persistence/Plus5DbContextDesignTimeFactory.cs` | izmjena | Registracija samo za EF alate |
| `backend/src/Plus5.Infrastructure/Persistence/Plus5ScriptGenerator.cs` | dodano | Ograničena kompatibilnost idempotentne skripte |
