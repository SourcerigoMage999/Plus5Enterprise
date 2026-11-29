# Phase 10.2 — Universal Activity Runtime and Attempt Capture

## Status

**FINAL LOCKED — SA odobreno 2026-11-29.** Canonical SA odluke odobrene 2026-11-19.

Phase 10.2 proširuje FINAL LOCKED `LessonSession` runtime izvođenjem aktivnosti i
strukturiranim `StudentAttempt` zapisima. Jedna PLUS 5 Ploča koristi zajednički runtime
shell i specijalizirane renderere. Originalni Ready plan i Phase 10.1 snapshot ostaju
nepromijenjeni.

## 1. V1 granica

Jedini procjenjivi interaktivni renderer u v1 je
`SINGLE_CHOICE_QUICK_CHECK`. Postojeći instructional sadržaj, Presentation prikaz i
Knowledge Block smiju se prikazati bez stvaranja Attempta. Ostali renderer tipovi iz source
vizuala ostaju buduće aditivno proširenje.

Phase 10.2 je Teacher-only. Teacher posreduje pri unosu odgovora i mora eksplicitno odabrati
točno jednog Studenta prije svakog submita. Student View je lokalni prikaz na Teacher uređaju;
ne uvodi Student račun, autentificirani Student kanal niti remote student session.

V1 je teacher-led: Teacher bira aktivnu aktivnost i trenutačni Task, dok svaki Student ima
odvojene Attempt zapise i izvedeni progress. Jedan submit nikada se ne kopira na više
Studenata. Self-paced ostaje buduća mogućnost, bez implementacije u 10.2.

## 2. Runtime participant snapshot

Svaki novi LessonSession atomski materializira participant snapshot:

- individualni plan — točno jedan `LessonSessionParticipant` za planiranog Studenta;
- grupni plan — po jedan participant za svakog aktivnog člana grupe u trenutku starta;
- snapshot čuva Student ID i ne duplicira mutable Student PII;
- naknadna promjena članstva ne dodaje, ne uklanja i ne prepisuje participant povijest;
- prazan grupni participant snapshot je dopušten, ali Attempt nije moguć dok nema valjanog
  session participanta.

Postojeći Phase 10.1 runtime zapisi dobivaju snapshot kroz migraciju. Za grupu se
koriste intervali članstva koji su vrijedili u trenutku izvornog starta.

Attempt smije ciljati samo Studenta iz participant snapshota istog owner-scoped
LessonSessiona. Teacher identitet nikada ne dolazi iz requesta.

## 3. Activity lifecycle

```text
Pending → InProgress
InProgress ↔ Paused
InProgress | Paused → Completed
InProgress | Paused → Partial
Pending | InProgress | Paused → Skipped
```

- najviše jedna aktivnost smije biti `InProgress` po LessonSessionu;
- `Completed` zahtijeva da server provjeri stvarni renderer progress; client ne određuje
  sam je li aktivnost potpuna;
- `Partial` i `Skipped` zahtijevaju bounded razlog od 1 do 500 znakova;
- terminalna stanja `Completed`, `Partial` i `Skipped` ne otvaraju se ponovno;
- svaki prijelaz, actor, OperationId, UTC vrijeme i old/new status zapisuju se u append-only
  audit;
- pause/resume ne brišu Attempts ni trenutnu Task poziciju;
- refresh i recovery vraćaju canonical latest state i ne stvaraju write.

Privremeni Knowledge Block može atomarno pauzirati trenutačnu aktivnost i pokrenuti novu
ad-hoc intervenciju. Po završetku intervencije prethodna aktivnost ostaje Paused i Teacher je
eksplicitno nastavlja; nema implicitnog statusnog prijelaza.

## 4. Ad-hoc intervencije

Teacher može dodati ad-hoc aktivnost bez izmjene LessonPlana. Ad-hoc zapis dobiva vlastiti
ID, `Origin = AdHoc`, contiguous redoslijed, bounded naziv/upute, vremenske oznake i audit.
Novi Knowledge Block odabir koristi trenutačnu Published verziju koja odgovara tipu
sudionika. Runtime čuva exact verziju i kad se katalog naknadno promijeni. Sama KB
klasifikacija nije KnowledgeComponent i ne stvara Attempt ili Evidence.

Razgovorno pitanje ili free-text intervencija ne postaje procjenjivi Task. Attempt je dopušten
samo nad postojećim exact `AssessableTaskVersion` snapshotom koji ima valjan runtime renderer.

## 5. Material usage povijest

Stvarno korišteni materijal čuva se append-only kroz
`LessonSessionActivityMaterialUsage` segment:

```text
LessonSessionActivity
  → MaterialUsage 1: exact MaterialVersion A, StartedAtUtc, EndedAtUtc
  → MaterialUsage 2: exact MaterialVersion B, StartedAtUtc, EndedAtUtc?
```

- najviše jedan otvoreni segment po aktivnosti;
- promjena materijala završava stari i dodaje novi segment u istoj transakciji;
- stari segment i njegovi Attempts nikada se ne prepisuju;
- novi materijal mora biti owner/Use-dostupan, Active/current, nearhiviran i imati Clean
  datoteku;
- Attempt referencira usage segment i exact TaskVersion iz istog MaterialVersiona;
- Phase 10.2 ne mijenja Ready plan attachment graph.

## 6. StudentAttempt

`StudentAttempt` je immutable submitted rezultat točno jednog session Studenta nad točno
jednim runtime Taskom:

```text
Id
LessonSessionId
LessonSessionActivityId
LessonSessionParticipantId
StudentId
MaterialUsageId
AssessableTaskVersionId
AttemptNumber
SelectedOptionKey
IsCorrect
EarnedPoints
MaxPoints
ResponseTimeMilliseconds?
ResponseTimeSource?
SubmittedAtUtc
OperationId
RequestHash
```

V1 prihvaća samo canonical option key `A`–`H` koji postoji u immutable
`SINGLE_CHOICE_QUICK_CHECK` authoring snapshotu. Browser ne šalje `IsCorrect`, bodove,
AttemptNumber ni expected answer; server ih izračunava iz exact TaskVersiona.

- AttemptNumber generira server od 1 po `(Activity, Student, TaskVersion)`;
- dopuštena su najviše tri pokušaja;
- točan odgovor zatvara daljnje pokušaje za taj Student/Task;
- paralelni requestovi ne smiju dobiti isti broj niti prijeći limit;
- duplicate OperationId s istim canonical fingerprintom vraća prethodni rezultat;
- isti OperationId s drugim payloadom vraća konflikt;
- committed Attempt je immutable i ne briše se;
- ResponseTime je nullable; Teacher-mediated unos u v1 ne tvrdi da je vrijeme izmjereno i
  zato ga ne postavlja;
- hint metadata se ne sprema jer postojeći v1 Task contract nema hint authoring model.

Ispravak Attempta ne mijenja izvorni zapis. `StudentAttemptCorrection` je zaseban append-only
zapis s actorom, razlogom, UTC vremenom i punim ispravljenim option/result snapshotom.

## 7. Feedback i progress

Activity pri prvom startu dobiva `Immediate` ili `Deferred` feedback mode; default je
`Immediate`. Mode se ne mijenja nakon prvog Attempta.

- Immediate vraća točnost i canonical Task feedback nakon commita;
- Deferred skriva točnost/feedback u responseu dok Teacher eksplicitno ne objavi feedback;
- objava je auditirani, idempotentni runtime command i ne mijenja Attempt rezultat;
- feedback dolazi samo iz versioned Task snapshot/payload pravila; AI ga ne generira;
- napredak je broj Taskova s barem jednim submitted Attemptom prema broju eligible Taskova
  trenutačne verzije materijala. Raniji Attempti ostaju vidljivi u povijesti;
- operativna accuracy računa se iz efektivnog zadnjeg rezultata po Tasku, ali nikada se ne
  naziva Mastery ili Readiness.

## 8. Evidence granica

Phase 10.2 ne stvara `EvidenceEvent`, MasteryEstimate ni ReadinessEstimate. Attempt je samo
strukturirani runtime rezultat. Dovoljna provenance polja čuvaju exact Student, session,
activity, material usage i TaskVersion kako bi Phase 10.5 mogao deterministički i
idempotentno finalizirati samo prihvatljive rezultate kroz postojeći Evidence service.

Teacher-assessed Evidence, rubric scoring, Evidence correction/invalidation i lesson closure
ostaju Phase 10.5/11. Nema javnog generic Evidence endpointa.

## 9. API granica

Typed Teacher-only, owner-scoped, CSRF-protected writeovi koriste OperationId i expected
LessonSession revision:

- start/pause/resume/complete/partial/skip aktivnosti;
- dodavanje ad-hoc aktivnosti ili Knowledge Block intervencije;
- otvaranje/promjena exact material usage segmenta;
- izbor trenutačnog Taska;
- submit single-choice Attempta;
- objava deferred feedbacka;
- append-only correction Attempta.

Read model vraća participant listu, aktivnu aktivnost, trenutni Task, student-specific
progress/accuracy, Attempts, feedback visibility, material usage history i canonical
revision. Nema generic JSON patcha.

`GET /api/v1/lesson-sessions/{id}/knowledge-blocks` vraća dostupne intervencije.
`GET /api/v1/lesson-sessions/{id}/activities/{activityId}/instruction?slide=1` čita
nastavni opis i dostupan tekst/tablice iz točne verzije trenutačnog materijala uz ponovnu
provjeru prava uporabe. V1 prikaz teksta ne izlaže točne odgovore iz authoringa, ključeve
privatnog storagea ni poveznice na binarne objekte.

Missing/foreign session, activity, participant, material i Task imaju privacy-preserving
`404`. Stale revision i idempotency mismatch vraćaju stabilni `409`; nevaljani lifecycle ili
attempt policy vraća `422`.

## 10. SQL integritet i konkurentnost

Baza štiti najmanje:

- same-session participant/activity/material usage/attempt veze;
- unique participant Student po LessonSessionu;
- najviše jednu InProgress aktivnost po LessonSessionu;
- lifecycle/timestamp/reason shape;
- najviše jedan otvoreni material usage segment po aktivnosti;
- exact TaskVersion i MaterialVersion podudaranje;
- unique AttemptNumber po Activity/Student/TaskVersion;
- unique OperationId i immutable Attempt payload;
- najviše tri pokušaja i zabranu pokušaja nakon točnog rezultata;
- append-only correction i audit povijest.

Attempt submit koristi serializable transakciju ili ekvivalentan SQL application lock za
absent-row race. Operation, Attempt, revision update i audit commitaju se atomski.

## 11. UI granica

`/board/sessions/:lessonSessionId` zadržava Phase 10.1 shell:

- lijevo: timeline i activity lifecycle kontrole;
- sredina: active activity, exact material, student instructions, Task renderer i feedback.
  U postojećoj prezentaciji čita se tekst i tablični sadržaj slajda, a audio, video i ostali
  binarni resursi nemaju zaseban player u v1;
- desno: participant selection i student-specific progress;
- Teacher mora jasno vidjeti za kojeg Studenta sprema odgovor;
- budući Student remote channel, self-paced sync, live diagnostic detail, summary i finish
  ostaju disabled/deferred.

## 12. Namjerno odgođeno

- svi renderer tipovi osim `SINGLE_CHOICE_QUICK_CHECK`;
- Student/Guardian račun, remote Student View i self-paced transport;
- speaking/writing rubrike i teacher-assessed Evidence;
- AI scoring/feedback;
- Evidence emission, Mastery/Readiness recalculation i lesson closure;
- Phase 10.3 individual diagnostic detail i Phase 10.4/10.5 summary/finish.

## 13. Acceptance

- paralelni submit za istog Studenta/Task dodjeljuje jedinstven AttemptNumber i poštuje limit;
- retry nakon izgubljenog HTTP odgovora ne duplicira Attempt;
- cross-Teacher i cross-Student ID zamjena ne može zaobići ownership/participant scope;
- recovery vraća aktivnu/paused aktivnost, Task poziciju, Attempts i feedback stanje;
- pause/resume čuva sve prethodne Attempts;
- material replacement čuva exact append-only version history;
- group teacher-led submit upisuje samo eksplicitno odabranog Studenta;
- niti jedan 10.2 workflow ne stvara EvidenceEvent ili Mastery/Readiness side effect;
- targeted backend, stvarni SQL concurrency/integrity, architecture, frontend i minimalni
  desktop/mobile visual gate prolaze;
- full regression i dependency audit su N/A kada njihove granice nisu promijenjene.
