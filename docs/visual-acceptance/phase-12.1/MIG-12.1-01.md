# MIG-12.1-01 — idempotentna SQL skripta od prve migracije do Phase 12.1

**CLOSED / SA ACCEPTED — 2026-12-29.** Završni SA pregled prihvatio je SQL integraciju i potvrđeni opseg generatora.

[Integrirani diff za SA](MIG-12.1-01.patch) zamjenjuje raniji prijedlog sa širim uvjetima.
Uključuje cijeli generator i registraciju u tvornici pa je opseg vidljiv i u dokumentacijskom ZIP-u.

## Provjera opsega generatora

Usporedba izvora s patchom potvrdila je da se odluka donosi u `Generate` ovim uvjetom:

```csharp
if (Options.HasFlag(MigrationsSqlGenerationOptions.Idempotent)
    && (HistoricalTriggers.Contains(operation.Sql) || operation.Sql == TimelineBackfill))
```

- `GetHistoricalTriggers()` koristi `StartsWith` samo za izdvajanje definicija iz eksplicitno
  navedenih 14 povijesnih migracija. Pregled njihovih `Up` operacija potvrdio je **37 definicija
  i 37 različitih tekstova**. Skup koristi `StringComparer.Ordinal`.
- `HistoricalTriggers.Contains(operation.Sql)` uspoređuje cijeli SQL. Novi naziv, izmijenjeno
  tijelo istog triggera ili drugačiji razmaci ne prolaze po samom prefiksu.
- `operation.Sql == TimelineBackfill` odgovara jednom izvornom UPDATE-u iz
  `AddLessonStructureTimeline`, uključujući cijeli WHERE. Jednaki SET s različitim WHERE
  prolazi izvornom generatoru bez omatanja.
- Usporedba se temelji na tekstu. Identična kopija odobrene naredbe ima isti tretman čak
  i ako se ponovi u novoj migraciji. Ostale naredbe i generiranje bez Idempotent prosljeđuju
  se izvornom provideru.
- U ovoj provjeri izmijenjeni su samo dokumentacija i priloženi patch. SA je prihvatio
  prethodnu CLI i SQL provjeru za ovu implementaciju.

## Integrirana korekcija

[Design-time factory](../../../backend/src/Plus5.Infrastructure/Persistence/Plus5DbContextDesignTimeFactory.cs)
registrira [Plus5ScriptGenerator](../../../backend/src/Plus5.Infrastructure/Persistence/Plus5ScriptGenerator.cs)
samo za EF alate. Runtime MigrateAsync ostaje na izvornom SQL Server provideru.
Ovo je ograničena mjera kompatibilnosti za povijesni SQL u EF-ovim uvjetnim blokovima.

- Samo uz Idempotent generator uspoređuje puni tekst definicija iz Up operacija 14 točno
  određenih migracija. Tako prepoznaje svih 37 definicija, uključujući više verzija istog triggera.
- Iznimka za LessonPlanVersions zahtijeva točan tekst cijelog UPDATE-a iz AddLessonStructureTimeline,
  uključujući uvjet nad početnom vrijednošću UpdatedAtUtc. Druge UPDATE naredbe prolaze neizmijenjene.
- EXEC(N'…') zadržava SQL tijelo, navodnike, transakcijsko ponašanje i EF history guard.
  Nema izmjena starih migracija, trigger logike, Homework modela, Evidence ili Mastery pravila.

## Integracijski dokaz za SA

Uz postavljene design-time varijable iz tvornice izvršeno je iz korijena projekta:

```powershell
dotnet build Plus5Enterprise.sln -c Release --no-restore -m:1 -p:UseSharedCompilation=false
dotnet ef migrations script --idempotent --project backend/src/Plus5.Infrastructure --configuration Release --no-build --output .temp/mig121/full.sql --verbose
dotnet ef migrations has-pending-model-changes --project backend/src/Plus5.Infrastructure --configuration Release --no-build
git diff --check
```

Release PASS, 0 grešaka i 0 upozorenja. EF CLI 10.0.11 potvrdio je
`Using DbContext factory 'Plus5DbContextDesignTimeFactory'.` Generiranje je prošlo.
EF drift PASS, bez promjena od zadnje migracije. Git diff --check PASS.

SHA-256 izlazne CLI datoteke: `02A7667357935B4F7CC6C35BBA419239CD40549364CCFABACBD5E982E8AB83D0`.

SQL Server 2025 Developer 17.00.4075, izolirana instanca bez produkcijskih podataka.
Isti CLI izlaz pročitan je jednom i razdvojen na samostalnim GO granicama. Svaki je prolaz
izvršio sve batchove redom preko SqlCommand na istoj vezi. SQL sadržaj ostao je izvoran.

| Stvarni put | Rezultat | Migracije | Aktivni triggeri | Isključeni |
| --- | --- | ---: | ---: | ---: |
| CLI skripta, prazna baza | PASS | 33 | 47 | 0 |
| Ista skripta, ista baza | PASS | 33 | 47 | 0 |
| Izvorni MigrateAsync, zasebna prazna baza | PASS | 33 | 47 | 0 |

Oba CLI prolaza imaju iste uređene parove MigrationId i ProductVersion te identične sirove
definicije triggera. Posljednji redak je 20261226140235_AddHomeworkOverview, EF 10.0.11.
Povijest referentne baze odgovara objema izvedbama. Usporedba svih definicija po imenu preko
sys.triggers i sys.sql_modules dala je **47/47** nakon ujednačavanja završetaka redaka,
uklanjanja četiri razmaka vanjske EF uvlake nakon LF u CLI izlazu i završnih LF.
Usporedba obuhvaća spremljene definicije. Prethodno prihvaćeni poslovni testovi ostaju važeći.

**SA odluka 2026-12-29:** MIG-12.1-01 je zatvoren. Phase 12.1 je FINAL LOCKED. Za 12.2 odobrena je samo dokumentacijska priprema. SEC-MAINT-001 ostaje zasebna prepreka produkcijskom deploymentu.

---

## Reprodukcija na SQL Serveru 2025 Developer

Izolirani SQL Server, prazna baza, stvarni Plus5DbContext, EF SQL Server 10.0.11.
IMigrator.GenerateScript od početka do zadnje migracije s opcijom Idempotent. Svaki GO
razdvaja SQL batch. Izvršavanje redom preko SqlCommand na istoj vezi, uz postojeće EF
transakcije i provjere __EFMigrationsHistory. Zaustavljanje na prvom neuspjelom batchu.
Pozicije u batchu broje od 1. Brojevi redaka u C# datotekama su stabilnije reference za pregled.

### 1. Izvorna skripta — FAIL

Migracija **20260924130925_AddEvidenceEventModel**. Batch 15. SQL Server **156**, severity 15,
state 1, `Incorrect syntax near the keyword 'TRIGGER'.` Migracija 12.1
`20261226140235_AddHomeworkOverview` dolazi kasnije i već koristi zasebne EXEC naredbe.

| Redak u batchu | AddEvidenceEventModel.cs | Prijavljena naredba |
| --- | --- | --- |
| 91 | 109 | CREATE TRIGGER [TR_EvidenceEvents_ValidateAppendOnly] |
| 147 | 162 | CREATE TRIGGER [TR_EvidenceEvents_BlockDelete] |
| 164 | 176 | CREATE TRIGGER [TR_EvidenceEventKnowledgeComponents_ValidateTargets] |

EF oko SqlOperation dodaje uvjet. Prva naredba pada u ovom kontekstu (izvadak):

```sql
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924130925_AddEvidenceEventModel'
)
BEGIN
    CREATE TRIGGER [TR_EvidenceEvents_ValidateAppendOnly]
    ON [EvidenceEvents]
    AFTER INSERT, UPDATE
```

SQL Server zahtijeva zaseban batch za definiciju triggera. Uvjet ne odgađa parsiranje.
Isti problem postoji i kod CREATE OR ALTER TRIGGER. Samo prebacivanje na drugu vrstu
DDL-a ili dodavanje GO unutar IF bloka ne čuva ispravnu strukturu skripte.

### 2. Samo omatanje triggera — drugi nalaz istog deployment puta

U novoj praznoj bazi generator je izolirao 37 izravnih trigger naredbi. Izvršavanje je prošlo
prvi kvar i zaustavilo se u **20261031204323_AddLessonStructureTimeline**, batch 27,
redak 186, SQL **207**, severity 16, state 1, `Invalid column name 'UpdatedAtUtc'.`
Stupac se dodaje ranije u istom batchu. SQL Server veže referencu prije izvršenja ALTER TABLE.
Naredba iz AddLessonStructureTimeline.cs, redak 207:

```sql
UPDATE [LessonPlanVersions]
SET [UpdatedAtUtc] = [CreatedAtUtc]
WHERE [UpdatedAtUtc] = '0001-01-01T00:00:00+00:00';
```

### 3. Najmanji provjereni zahvat

Tijekom provjere ranijeg prototipa u privremenom EF kontekstu zamijenjen je samo IMigrationsSqlGenerator. Za idempotentne skripte generator predaje SQL Serveru pojedinačni
`EXEC(N'…')` za 37 izravnih definicija triggera i navedeni UPDATE. Jednostruki navodnici
unutar statičkog migracijskog SQL-a udvostručuju se. Tekst naredbe ostaje isti.
Običan runtime, uključujući MigrateAsync, ostaje na izvornom provideru.
EF zadržava povijesni IF, transakcije, SuppressTransaction i redoslijed.
Nema ručnog dodavanja redaka u povijest, preskakanja migracija ili isključivanja zaštita.

| Isti SQL tekst na istoj izoliranoj bazi | Rezultat | Povijest | Triggeri | Isključeno |
| --- | --- | ---: | ---: | ---: |
| Prvo izvršenje na praznoj bazi | PASS | 33 | 47 | 0 |
| Drugo izvršenje na već migriranoj bazi | PASS | 33 | 47 | 0 |

Definicije su identične između prvog i drugog prolaza. Zasebna kontrolna baza nastala je
originalnim MigrateAsync. SQL usporedba sys.triggers i sys.sql_modules prema nazivu dala je
47/47 podudaranja nakon uklanjanja vanjske uvlake IF bloka (četiri razmaka nakon LF) i
završnog LF iz referentne definicije kada postoji. Uspoređeni su SHA2_256 otisci tako
normaliziranih tekstova. Sirove definicije razlikuju se u formatiranju. Usporedba povijesti
migracija s referentnom bazom dala je nula dodatnih redaka.
