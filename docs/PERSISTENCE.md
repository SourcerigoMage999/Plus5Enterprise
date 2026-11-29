# Database & persistence foundation

## Status

**LOCKED — implementirano i runtime provjereno 2026-08-25**

Ovaj dokument definira persistence contract Phase 1.2 prema ADR-0003 i obaveznim database, security i Docker standardima.

## Stack i granice

- SQL Server 2025 (17.x) za lokalni Compose, službeni Microsoft image pinnan digestom
- Entity Framework Core SQL Server + Design `10.0.11`
- `Plus5DbContext` u Infrastructure sloju
- EF Core migracije su jedini schema source of truth
- Phase 1.6 dodaje samo Teacher identity/session/token tablice; nema Student/Guardian/Admin accounta, role matrice ni feature business tablica
- DbContext je scoped; command timeout je 30 sekundi

## Početna migracija

`InitialPersistenceFoundation` je namjerno prazna business migracija. Ona zaključava migration assembly, EF provider/version i reproducibilan clean migration path, a u bazi stvara samo EF `__EFMigrationsHistory` infrastrukturu.

Nova schema promjena mora dobiti novu smislenu migraciju. API nikada ne poziva `Database.Migrate()` na startupu. Migration se izvršava kao odvojeni kontrolirani korak prije pokretanja verzije API-ja koja ovisi o shemi.

## Identiteti i ovlasti

Lokalni Compose koristi tri odvojena identiteta:

| Identitet | Namjena | Ovlasti |
|---|---|---|
| `sa` | inicijalno stvaranje baze i loginova | bootstrap samo; API ga ne koristi |
| `plus5_migrator` | EF Core schema migracije | `db_owner` lokalne Plus5 baze |
| `plus5_app` | API runtime | `db_datareader` + `db_datawriter`, bez schema-owner ovlasti |

Produkcijski deployment mora zasebno dostaviti migration i runtime credentials kroz secrets sloj. DB port ne smije biti javno izložen.

## Local Compose workflow

1. Kopirati `.env.example` u necommitani `.env`.
2. Postaviti tri različite snažne SQL lozinke. Zbog SQLCMD lokalnog init boundaryja ne koristiti `'` ni `;`.
3. Pokrenuti `docker compose up --build --wait`.
4. Compose čeka SQL health, idempotentno inicijalizira bazu/logine, izvršava jednokratnu EF migraciju te tek onda pokreće API i frontend.
5. `docker compose down` uklanja containere i mrežu, ali čuva named volume `plus5-sql-data`.

Brisanje volumea briše lokalnu bazu i nije normalan shutdown workflow.

## Host migration workflow

Za kontroliranu migraciju iz hosta:

```powershell
dotnet tool restore
$env:PLUS5_MIGRATION_CONNECTION_STRING = "<migration connection string>"
dotnet tool run dotnet-ef -- database update --project .\backend\src\Plus5.Infrastructure\Plus5.Infrastructure.csproj
Remove-Item Env:PLUS5_MIGRATION_CONNECTION_STRING
```

Lokalni container s nepouzdanim development certifikatom dodatno zahtijeva privremeni `PLUS5_MIGRATION_ALLOW_UNTRUSTED_CERTIFICATE=true`. Ta zastavica nije dopuštena za Staging/Production.

## Readiness

- `/health/live` provjerava samo proces i ne ovisi o SQL Serveru.
- `/health/ready` koristi EF Core DbContext probe i vraća healthy samo kada se može pristupiti bazi i nema pending migracija.
- Vanjski DB kvar ne smije uzrokovati liveness restart storm.

## Migration quality gate

Prije prihvaćanja svake schema promjene obavezno je:

- Release build + test
- `dotnet ef migrations has-pending-model-changes`
- pregled generiranog migration C# i idempotent SQL scripta
- clean SQL Server apply
- ponovljeni/idempotent apply
- upgrade provjera kada postoje prethodni podaci
- constraint/index/delete/concurrency/security review prema stvarnom modelu

Phase 1.2 clean apply, ponovljeni idempotent apply, named-volume restart, readiness i least-privilege provjere izvršene su na stvarnom SQL Server 2025 containeru.

## Phase 4.6 materialization schema

Migracija `AddScheduleMaterializationReplenishment` dodaje dvije ograničene tablice bez seeda
ili backfilla:

- `ScheduleMaterializationIssues` — durable per-series/per-date/per-type evidence s restriktivnim
  FK-om, CHECK constraintima za tip/brojač/vremenski slijed, unique issue identitetom i
  filtered indeksom za neriješene issuee
- `ScheduleMaterializationLeases` — globalni SQL-backed expiring lease za multi-instance
  `Plus5.Api` worker; ne sadrži business payload.

Filtered work-queue indeks na aktivnim open-ended `RecurringSessionSeries` podupire bounded
scan po `CreatedAtUtc, Id`. Postojeći `UX_Sessions_Series_Occurrence` ostaje zadnja DB zaštita
idempotentnosti. Detaljni operational contract je u `RECURRENCE_MATERIALIZATION.md`.

## Phase 1.6 identity schema

Migracija `AddTeacherAuthenticationFoundation` dodaje:

- `UserAccounts` — immutable ID, canonical/normalized unique e-mail, framework password hash, ograničeni `AccountStatus`, security stamp i UTC audit vremena
- `AuthenticatedSessions` — server-side opoziva session identity, konačan expiry i security-stamp snapshot
- `AccountTokens` — purpose, expiry, consumption i samo SHA-256 representation CSPRNG verification/reset tokena; raw secret nije spremljen
- `DataProtectionKeys` — framework-managed shared ASP.NET Core Data Protection key ring za cookie encryption/signing preko restarta i više API instanci; key XML se izvan Developmenta štiti deployment certifikatom

Obje child tablice imaju restriktivni FK prema `UserAccounts`. Indeksi pokrivaju normalized e-mail lookup, token hash lookup, najviše jedan nepotrošen token po account/purpose kombinaciji te account/purpose/expiry i account/session expiry queryje. Check constrainti ograničavaju statuse i token purpose vrijednosti. Migracija ne stvara roleove ni tablice za Student, Guardian ili Administrator account.

## Phase 2.1 core teaching reference schema

Phase 2.1 dodaje četiri odvojena 3NF korijena:

- `Programs` — Teacher-owned pedagoška ponuda; restriktivni FK na `UserAccounts` i case-insensitive jedinstveni normalizirani naziv unutar Teacher scopea
- `SchoolGrades` — globalni code/name/sort referentni katalog bez seed pretpostavki
- `ProficiencyLevels` — globalni framework/code/name/sort katalog; CEFR nije hardkodiran kao jedini okvir
- `Curricula` — globalni code/name/version korijen s jedinstvenom code/version kombinacijom

Program nema SchoolGrade, ProficiencyLevel ni Curriculum FK. Phase 2.1 nije uvodio
Student/Group/Material veze, CurriculumOutcome hijerarhiju, seed podatke ni feature API.
Detaljni foundation contract je u `CORE_TEACHING_FOUNDATION.md`.

## Phase 5.1 curriculum outcome hierarchy schema

Migracija `AddCurriculumOutcomeHierarchy` dodaje globalnu `CurriculumOutcomes` adjacency-list
tablicu bez seeda ili backfilla. Composite same-Curriculum parent FK, restriktivni deleteovi,
CHECK constrainti, filtrirani official-code unique indeks i hierarchy trigger štite version
ownership, provenance, self/cycle zabrane te lineage samo između različitih verzija iste
`Curriculum.Code` obitelji. Query indeks
`CurriculumId + ParentOutcomeId + SortOrder + Id` podržava determinističan traversal bez
hardkodirane dubine. Nema Knowledge/Evidence mapiranja ni public write surfacea. Detalji su u
`CURRICULUM_HIERARCHY.md`.

## Phase 5.2 knowledge component schema

Migracija `AddKnowledgeComponentModel` dodaje `KnowledgeModels`, `KnowledgeAreas`,
`KnowledgeComponents` i čisti M:N `CurriculumOutcomeKnowledgeComponents`. Model/Area/parent
composite FK-ovi, restriktivni deleteovi, status/sort/self CHECK constrainti i SQL triggeri
štite Draft–Published–Retired lifecycle, immutable objavljenu strukturu, tree cycle zabranu te
same-family/different-version lineage. Junction lifecycle trigger dopušta CurriculumOutcome
mapping INSERT/UPDATE/DELETE samo dok je pripadajući `KnowledgeModel` Draft te odbija mutaciju
Published/Retired mappinga. Tree i mapping indeksi podržavaju deterministične read projekcije
i leaf query bez spremanja izvedenog `EvidenceEligible` polja. Nema seeda, produkcijskog
kataloga, Evidencea ni API write surfacea. Detalji su u
`KNOWLEDGE_COMPONENT_MODEL.md`.

## Phase 5.3 evidence event schema

Migracija `AddEvidenceEventModel` dodaje `EvidenceEvents` i čisti M:N
`EvidenceEventKnowledgeComponents` bez seeda ili backfilla. Restriktivni Student/Knowledge FK-ovi,
composite source-chain alternate key, filtered unique root/successor indeksi i CHECK constrainti
štite Student-specific provenance, jedan root po source rezultatu, lifecycle shape, bounded kodove
i UTC vremena. Composite self-FK zahtijeva isti Student/source identitet u cijelom chainu.

SQL triggeri zabranjuju event UPDATE/DELETE, mapping UPDATE/DELETE, fork/cycle, successor nakon
Invalidationa te Invalidation, Draft ili parent Knowledge target. Observation/Correction target
kardinalnost i atomski zapis eventa s mappingom provodi interni server-controlled emission service
u Serializable transakciji; nema javnog generic Evidence write surfacea. Nema scorea, masteryja,
readinessa ni production emitera. Detalji su u `EVIDENCE_EVENT.md`.

## Phase 5.4 evidence metadata schema

Migracija `AddEvidenceMetadata` aditivno proširuje `EvidenceEvents` nullable persistence kolonama
`Difficulty`, `EvidenceType`, `AssistanceLevel` i `EvidenceContext`, bez seeda, defaulta ili
backfilla. Conditional lifecycle CHECK zahtijeva sva četiri polja za Observation/Correction i sva
četiri `NULL` za Invalidation. Dodatni CHECK constrainti ograničavaju Difficulty na `1..5` i
string vrijednosti na zaključane bounded canonical kataloge. Postojeći append-only trigger štiti
i metadata kolone od in-place UPDATE-a. Correction sprema potpuni zamjenski snapshot, dok stari
event ostaje nepromijenjen. Detalji su u `EVIDENCE_METADATA.md`.

## Phase 5.5 mastery/readiness projection schema

Migracija `AddMasteryReadinessV1` proširuje `EvidenceEvents` nullable
`PerformanceScore decimal(9,8)` kolonom. Conditional lifecycle CHECK zahtijeva score `0..1` na
Observation/Correction eventu i `NULL` na Invalidationu; postojeći append-only trigger odbija
svaki naknadni UPDATE.

Migracija dodaje rebuildable derived projekcije `MasteryEstimates`,
`KnowledgeAreaReadinessEstimates` i `CurriculumOutcomeReadinessEstimates`. Svaka koristi
composite Student/target PK, restriktivne FK-ove, normalizirani nullable score,
canonical confidence/readiness string codeove, distinct evidence count, effective weight, UTC
calculation timestamp i `AlgorithmVersion`. CHECK constrainti štite score/range, canonical
codeove, nenegativne brojače/weight, UTC i konzistentan NoData oblik. Migracija nema seed ni
backfill; autoritativni izvor ostaje Evidence history. Detalji su u `MASTERY_READINESS.md`.

## Phase 2.2 Student profile schema

Phase 2.2 dodaje dva 3NF modela bez feature endpointa:

- `Students` — Teacher-owned profil osobe bez accounta, s obaveznim SchoolGradeom, opcionalnim paired Program/DeliveryMode podacima, tri operativna statusa i arhivskim UTC vremenom
- `Guardians` — opcionalni Student-owned kontakti bez accounta, uz filtered unique zaštitu najviše jednog primarnog kontakta po Studentu

Svi FK-ovi su restriktivni. Composite Student/Program FK uključuje `TeacherAccountId` i zato na razini baze odbija povezivanje Studenta s Programom drugog Teachera. Nema Group/GroupMembership, fotografije, messaginga, bilješki, knowledge/readiness polja, seeda ni backfilla. Detaljni contract je u `STUDENT_FOUNDATION.md`.

## Phase 2.3 Group schema

Phase 2.3 dodaje dva normalizirana modela bez feature endpointa:

- `Groups` — Teacher-owned grupa s obaveznim same-Teacher Programom, globalnim SchoolGradeom, pozitivnim kapacitetom, operativnim statusom, arhivskim vremenom i SQL Server `rowversion` concurrency tokenom
- `GroupMemberships` — vremenski zapis članstva Studenta u grupi s početkom i opcionalnim završetkom

Composite FK-ovi s mirrored `TeacherAccountId` fizički odbijaju cross-Teacher Program, Group i Student veze. Filtered unique indeks nad aktivnim članstvom dopušta najviše jednu grupu po Studentu, a CHECK constrainti štite kapacitet, statuse, arhiviranje i valjan vremenski interval. Brojanje članova naspram kapaciteta ostaje transakcijska poslovna invarijanta: budući use case mora zaključati/izmijeniti `Group` u istoj transakciji kako bi `rowversion` detektirao konkurentne upise. Nema rasporeda, termina, lokacije, materijala, ciljeva, bilješki, seeda ni backfilla. Detaljni contract je u `GROUP_FOUNDATION.md`.

## Phase 2.4 Schedule/session schema

Phase 2.4 dodaje tri Teacher-owned modela bez feature endpointa:

- `Locations` — ponovno upotrebljiva lokacija s jedinstvenim normaliziranim nazivom unutar Teacher scopea i arhiviranjem koje čuva povijesne veze
- `RecurringSessionSeries` — verzionirano tjedno pravilo za redoviti Group raspored ili individualnu Student recurrence, s lokalnim wall-clock vremenom, vremenskom zonom i vezom na prethodnu seriju
- `Sessions` — konkretan UTC termin s točno jednim Group/Student kontekstom, eksplicitnim statusom, opcionalnim series occurrence identitetom i oznakom iznimke

Composite FK-ovi fizički odbijaju Group, Student, Location ili Series drugog Teachera. CHECK constrainti štite context XOR, enum vrijednosti, vremenske intervale, cancellation audit, upareni series occurrence i zabranu istodobne fizičke/online lokacije. `rowversion` štiti izmjene Sessiona i Seriesa, a filtered unique `(RecurringSessionSeriesId, SeriesOccurrenceDate)` indeks čini materijalizaciju idempotentnom. Teacher-first indeksi podržavaju kalendar i buduće serializable overlap provjere. Migracija nema seed, backfill ni automatsko generiranje Session redaka. Detaljni contract je u `SCHEDULING_FOUNDATION.md`.

## Phase 6.1 material foundation schema

Migracija `AddMaterialStorageFoundation` dodaje `Materials`, `MaterialVersions`,
`MaterialFiles` i `MaterialShares` bez seeda, backfilla ili binary kolone. SQL čuva samo
owner/version/file-location/checksum/lifecycle metadata; content ostaje u private object storageu.

Composite owner/version FK-ovi, restrictive deleteovi, unique version/current-object/share
indeksi, filtered one-active-version indeks, format/size/status CHECK constrainti i SQL triggeri
štite ownership, current/active/clean konzistentnost, immutable Active/Superseded snapshot/file,
dozvoljene file prijelaze i self-share zabranu. Aktiviranje Clean verzije sinkronizira
`Material.CurrentVersionId`, a superseding ga uklanja prije replacement activationa.
`Materials.RowVersion` je optimistic-concurrency granica mutable aggregate roota. Detalji su u
`MATERIAL_FOUNDATION.md`.

## Phase 6.2 material metadata mapping schema

Migracija `AddMaterialMetadataMapping` aditivno proširuje `MaterialVersions` nullable
`ProgramId`, `SchoolGradeId`, `ProficiencyLevelId` i `LearningGoal` kolonama te dodaje
`MaterialVersionTags`, `MaterialVersionCurriculumOutcomes` i
`MaterialVersionKnowledgeComponents`. Nema seeda ni backfilla; postojeći 6.1 retci ostaju
valjani s praznim metapodacima.

Composite same-Teacher Program FK, restrictive deleteovi, composite junction PK-ovi, lookup
indeksi i SQL triggeri štite owner scope, duplikate, canonical tag vrijednosti i immutable
Active/Superseded snapshot. Knowledge mapping prema Draft modelu odbija se, dok exact
Published/Retired reference ostaje stabilna za povijest. Detalji su u
`MATERIAL_METADATA_MAPPING.md`.

## Phase 6.5 assessable task metadata schema

Migracija `AddAssessableTaskMetadata` dodaje `AssessableTasks`, `AssessableTaskVersions` i
`AssessableTaskVersionKnowledgeComponents` bez seeda ili backfilla. Existing Material retci
ostaju nepromijenjeni i valjani; Task metadata je opcionalan na razini Materiala.

Composite FK-ovi fizički jamče da Task i TaskVersion pripadaju istom Materialu i točnoj
MaterialVersion. Unique i CHECK constrainti štite verzije, redoslijed, Difficulty, EvidenceType,
pozitivan score i answer/criterion shape. SQL triggeri dopuštaju TaskVersion i mapping mutacije
samo na Draft MaterialVersionu, prihvaćaju isključivo Published/Retired leaf Knowledge
targete te blokiraju aktivaciju ako procjenjivi Task nema barem jedan target. Active i
Superseded snapshotovi ostaju immutable. Detalji su u `ASSESSABLE_TASK_METADATA.md`.

## Phase 7.2 presentation document and slide schema

Migracija `AddPresentationSlideDocumentModel` dodaje `PresentationDocuments` i
`PresentationSlides` bez seeda ili backfilla. Dokument je opcionalni version-bound aggregate
točno jedne `PRESENTATION` MaterialVersion; slide ima stabilni GUID, isti MaterialVersionId i
contiguous `SortOrder`.

Restrictive FK-ovi i unique `(MaterialVersionId, SortOrder)` indeks štite ownership grafa i
redoslijed. CHECK constrainti štite schema version, logical `1600×900` canvas i nenegativan
sort. SQL Server `rowversion` na dokumentu je concurrency authority za slide writeove.
Triggeri s errorima `51241` i `51242` dopuštaju mutacije samo nad Draft PRESENTATION
snapshotom; Active/Superseded graph ostaje immutable. Detalji su u
`PRESENTATION_SLIDE_CRUD.md`.

## Phase 7.3 presentation element and asset schema

Migracija `AddPresentationCoreElements` dodaje `PresentationElements` i `PresentationAssets`
bez seeda ili backfilla. Element ima stabilni GUID, isti `MaterialVersionId` kao document i
slide, zatvoreni type code (`TEXT`, `IMAGE`, `SHAPE`, `TABLE`), `SchemaVersion = 1`, bounded
JSON payload, logical-canvas geometry i contiguous z-index. IMAGE jedini smije/ mora imati
same-version `PresentationAssetId`.

Asset čuva private object-storage reference, SHA-256 i validirani PNG/JPEG/WebP metadata;
klijent nikad ne bira niti dobiva storage key. Composite restrictive FK-ovi jamče isti
MaterialVersion kroz document/slide/element/asset graph. Unique indeks štiti z-index, a CHECK
constrainti type/schema/geometry/payload byte limit i Clean image shape.

SQL trigger `TR_PresentationAssets_ProtectSnapshot` (`51243`) i
`TR_PresentationElements_ProtectSnapshot` (`51244`) dopuštaju INSERT/UPDATE/DELETE samo nad
Draft PRESENTATION snapshotom. Active/Superseded sadržaj ostaje immutable. Material Draft
restore klonira elemente i fizički kopira Clean assete u novu version boundary. Detalji su u
`PRESENTATION_CORE_ELEMENTS.md`.

## Phase 7.4 teaching elements and media asset kinds

Migracija `AddPresentationTeachingElements` proširuje zatvoreni element type code s `RULE`,
`EXAMPLE`, `VOCABULARY`, `QUESTION`, `VIDEO` i `AUDIO` te dodaje obavezni
`PresentationAsset.AssetKindCode`. Postojeći asseti deterministički se backfillaju kao
`IMAGE`. CHECK constraint veže IMAGE uz PNG/JPEG/WebP do 10 MiB, VIDEO uz MP4 do 250 MiB i
AUDIO uz MP3 do 25 MiB.

IMAGE/VIDEO/AUDIO element mora imati asset, a svi strukturirani tekstualni tipovi ne smiju.
Composite FK zadržava istu MaterialVersion granicu. Prošireni
`TR_PresentationElements_ProtectSnapshot` uz Draft immutability vraća SQL `51245` kada asset
nije Clean, nije pronađen u istoj verziji ili mu `AssetKindCode` ne odgovara element typeu.
Detalji su u `PRESENTATION_TEACHING_ELEMENTS.md`.

## Phase 7.5 interactive Quick Check

Migracija `AddPresentationQuickChecks` dodaje optional version-bound
`PresentationElement.AssessableTaskVersionId` i bounded
`AssessableTaskVersion.AuthoringPayloadJson`. Composite FK zahtijeva isti
`MaterialVersionId`, filtered unique index dopušta najviše jedan element po TaskVersionu, a
CHECK constraint zahtijeva TaskVersion vezu isključivo za `QUICK_CHECK` element.

`SINGLE_CHOICE_QUICK_CHECK` authoring payload ima schema version 1 i točno 2–8 redoslijednih
`A`–`H` opcija. SQL trigger `51246` ponovno provjerava shape, tekstove, correct answer,
Difficulty postojeće tablice, `MaxPoints = 1` i absence evaluation criteriona. SQL `51247`
štiti podudaranje `QUICK_CHECK` elementa sa same-version
`SINGLE_CHOICE_QUICK_CHECK` TaskVersionom. Draft-only `51231/51244` snapshot zaštita i Phase
6.5 activation mapping invariant ostaju authority. Detalji su u
`PRESENTATION_QUICK_CHECK.md`.

## Phase 7.6 presentation knowledge mapping

Phase 7.6 nema novu migraciju ni tablicu. Quick Check authoring ponovno koristi postojeći
`AssessableTaskVersionKnowledgeComponents` junction iz Phase 6.5. Composite PK/FK, Draft-only
snapshot trigger, Published/Retired leaf integrity i activation minimum-target invariant ostaju
SQL authority.

Aplikacijski candidate query za nove izbore dodatno ograničava katalog na
`Published + Active + leaf`, dok postojeći Retired/Deprecated exact target ostaje čitljiv i
uklonjiv radi povijesne/recovery semantike. Create/update Quick Checka i mapping set izvršavaju
se u istoj transakciji pod PresentationDocument rowversionom. Detalji su u
`PRESENTATION_KNOWLEDGE_MAPPING.md`.

## Phase 9.4 Lesson Builder goal selection schema

Migracija `AddLessonGoalSelection` dodaje `LessonPlans`, `LessonPlanVersions` i
`LessonPlanVersionKnowledgeComponents` bez seeda ili backfilla. Root ima točno jedan
owner-scoped Student/Group participant, optional same-context Session, lifecycle i nullable
current Ready version. Version ima pozitivan redni broj, Draft/Ready/Superseded status,
bounded goal i SQL `rowversion`; root također koristi `rowversion`.

Composite owner FK-ovi, restrictive deleteovi, participant/lifecycle CHECK constrainti te
unique version i filtered status indeksi štite aggregate granice. SQL triggeri `51301–51305`
štite Session kontekst, current-ready podudaranje, immutable Ready/Superseded snapshote i
Draft + Published/Active KC mapping. Phase 9.4 create upisuje root, Draft v1 i KC veze u jednoj
serializable transakciji. Detalji su u `LESSON_BUILDER_GOAL_SELECTION.md`.

## Phase 9.5 Knowledge Block catalog and lesson timeline schema

Migracija `AddLessonStructureTimeline` dodaje `TargetDurationMinutes` i `UpdatedAtUtc` na
`LessonPlanVersion`, System `KnowledgeBlocks`/`KnowledgeBlockVersions`, `LessonActivities` i
`LessonActivityKnowledgeComponents`. Existing plan target backfilla se na 60, a UpdatedAt na
CreatedAt. KB roots 001–025 i v1 snapshoti dolaze isključivo kroz migraciju; 001–005 su
Published/current, 006–025 Draft.

Exact optional KB version FK, unique plan/sort indeks, bounded duration/purpose CHECK-ovi i
SQL triggeri `51310–51312` štite immutable Published KB snapshot, Draft-only activity graph,
current Published KB reference i KC-subset pravilo. Apply pet aktivnosti, njihove KC mappinge
i parent authoring rowversion mijenja u jednoj serializable transakciji. Detalji su u
`LESSON_BUILDER_TIMELINE_BALANCE.md`.

## Phase 9.6 exact MaterialVersion attachments

Migracija `AddLessonMaterialAttachments` dodaje composite junction
`LessonActivityMaterialVersions(LessonActivityId, MaterialVersionId)` s restrictive FK-ovima
i indeksom po MaterialVersionu. Junction nema mutable metadata niti stabilni Material FK;
referenca je exact version snapshot.

SQL trigger `TR_LessonActivityMaterialVersions_Validate` odbija mutation izvan Draft plana
greškom `51320`. Za novi attachment zahtijeva current Active MaterialVersion, Active i
nearhivirani Material, najmanje jednu Clean datoteku te owner ili Shared+Use pristup Teachera
koji posjeduje plan; kršenje vraća `51321`. Detach historical verzije ostaje dopušten na
Draftu, dok Ready/Superseded graph ostaje immutable. Detalji su u
`LESSON_PLAN_EDITOR_MATERIAL_ATTACHMENTS.md`.

## Phase 10.1 Lesson Session runtime

Migracija `AddLessonSessionRuntime` dodaje `LessonSessions`, materializirane
`LessonSessionActivities`, exact MaterialVersion/AssessableTaskVersion junctione,
`LessonSessionOperations` i append-only `LessonSessionAuditEvents`. Runtime je vezan uz exact
Ready `LessonPlanVersion`, Teacher ownera i Student XOR Group participant; optional
`CalendarSessionId` čuva nepromjenjivi schedule snapshot.

Composite owner FK-ovi, restrictive deleteovi, lifecycle/participant CHECK constrainti i
filtered unique indeksi štite non-voided calendar occurrence te aktivni unscheduled
Teacher/plan/participant kontekst. SQL triggeri štite terminalni runtime snapshot, exact
reference junctione, immutable operation ledger i append-only audit. Start u jednoj
serializable transakciji materializira Pending aktivnosti i exact reference te scheduled
`Session` prebacuje u `InProgress`. Revision i DB-backed operation fingerprint daju
optimistic concurrency i idempotentni committed-save. Detalji su u
`LESSON_SESSION_RUNTIME.md`.

## Phase 10.2 Universal Activity Runtime

`20261129182024_AddUniversalActivityRuntime` dodaje participant snapshot, exact segmente
korištenja materijala, submitted Attempts, auditirane ispravke i Activity audit. Za postojeće
sesije participant snapshot rekonstruira se prema kalendarskom trenutku starta i povijesnom
intervalu članstva. Migracija inicijalizira prethodne Pending aktivnosti za Immediate feedback.

Composite FK-ovi povezuju Attempt sa sudionikom istog sata, runtime aktivnošću, exact
segmentom i exact TaskVersionom. Filtered unique indeksi štite jednu aktivnu aktivnost i jedan
otvoreni segment po aktivnosti. Unique redni broj, SQL trigger i transakcijske aplikacijske
brave čuvaju Attempt numbering, Retry i bodovanje. Rezultat, korekcije i audit čuvaju se
append-only. Segment se može jednom zatvoriti bez prepisivanja prethodnog sadržaja. Command,
ledger, audit i nova revizija spremaju se u istoj SQL transakciji.
