# Phase 10.5 — Evidence transaction gate

## Status

**TECH-10.5-01–03 — PASSED, SA prihvatio prijavljene dokaze i odobrio punu implementaciju.**

SA je 2026-12-13 prihvatio dokumentaciju i odobrio TECH-10.5-01–03 iz
[LESSON_CLOSURE.md](../LESSON_CLOSURE.md) i ADR-0037.

## Implementirano

- Standalone Observation i Invalidation zadržavaju vlastitu `Serializable`
  transakciju i postojeće rezultate validacije. Oba načina poziva koriste iste
  interne operacije. Standalone Correction zadržava postojeći put.
- Caller-owned ulazi zahtijevaju izričito predanu aktivnu `Serializable`
  transakciju istog scoped `Plus5DbContext`a. Evidence, targeti i postojeći
  Mastery/Readiness recalculation sudjeluju u toj transakciji. Orkestrator
  potvrđuje cijeli uspješan zahtjev ili vraća i odbacuje cijelu jedinicu rada.
- Postojeće ownership, append-only, root/source dedupe i successor provjere
  jednako vrijede u oba načina. Zaključani `readiness-v1` koristi iste izračune.
- SQL test koristi stvarni LessonSession, reviziju i `LessonSessionOperation`
  ledger s testnim reorder zahtjevom kao oznakom vanjske operacije. Isti
  OperationId i fingerprint vraćaju izvorni Evidence ID i reviziju, a različit
  payload, zastarjela revizija i ponovljeni izvor imaju zasebne ishode.

## Validacija

| Provjera | Rezultat |
|---|---|
| Release build | PASS, 0 warninga i 0 grešaka |
| Stvarni SQL Server | PASS, 10/10 bez skipova. Dva caller-owned testa i osam relevantnih zaključanih provjera. |
| Architecture | PASS, 4/4 |
| Dopuna SQL testa za više zapisa istog učenika u jednoj transakciji | PASS, ponovljen samo dopunjeni test |

SQL provjera pokriva commit Evidencea i projekcija s revizijom i ledgerom,
namjerni rollback nakon što su svi zapisani, invalidaciju točnog korigiranog
prethodnika, retry bez dodatne invalidacije, konkurentni replay i ponovno
korištenje istog izvora. Provjerena je i zaštita od pogrešnog konteksta ili
niže izolacije. Retry je izvršen s istim identitetom nakon rollbacka i nakon
commita. Utrka testira pozive koji dijele isti LessonSession lock.

Tehnički preduvjet koristi postojeću shemu. Frontend, browser, EF drift, full
regression, dependency audit i Docker infrastrukturne provjere su N/A prema
odobrenom tehničkom opsegu. SQL testovi koristili su izolirane baze i primijenili
postojeće migracije za testne podatke.

## Promijenjene i dodane datoteke

- `backend/src/Plus5.Infrastructure/Evidence/EfEvidenceEmissionService.cs`
- `backend/src/Plus5.Infrastructure/Persistence/PersistenceServiceCollectionExtensions.cs`
- `backend/tests/Plus5.Api.Tests/Evidence/EvidenceCallerTransactionSqlTests.cs`
- `backend/tests/Plus5.Api.Tests/Evidence/EvidenceEventSqlTests.cs`
- `docs/LESSON_CLOSURE.md`
- `docs/DECISION_LOG.md`
- `docs/OPEN_QUESTIONS.md`
- `docs/ROADMAP.md`
- `docs/summaries/PHASE_10.5_EVIDENCE_TRANSACTION_GATE_SUMMARY.md`

## Preostali gate i rizici

Dokaz se odnosi na Evidence i projekcije u vanjskoj transakciji te stvarni
ledger u testnom calleru. Produkcijski closure/void, kalendarski prijelaz i
njihovi zaključavanja, replay i rollback testovi pripadaju punoj Phase 10.5
nakon SA odobrenja. `SEC-MAINT-001` ostaje zaseban produkcijski blocker.
