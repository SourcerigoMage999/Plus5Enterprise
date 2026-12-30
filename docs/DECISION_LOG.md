# DECISION_LOG

### ADR-0040 — Homework Assignment Creation and Editing

- **Status:** Accepted — Phase 12.2, G1–G7. SA je 2026-12-29 prihvatio dokumentaciju i odobrio implementaciju.
- **Razlog:** učitelj mora moći zadati i običnu offline vježbu, odabrati podskup grupe i mijenjati rok uz očuvanje izvornog sadržaja i povijesti rada.
- **Odluka:** [Kanonski ugovor 8.2](HOMEWORK_ASSIGNMENT_EDITING.md) aditivno proširuje zaključani agregat iz [ADR-0039](#adr-0039--homework-overview-and-operational-queues). G1 definira privatne nacrte i kopiju s novim ID-om. G2–G3 vežu aktivaciju uz potvrđeni pregled, fiksne primatelje i jedan logički identitet predaje po učeniku unutar jedne transakcije, uključujući izravnu dodjelu.
- **Sadržaj i izvor:** G4 dopušta offline upute, vlastite verzionirane materijale ili autorizirane kopije i postojeće procjenjive zadatke sa zaključanim vezama. Pravo uporabe u Lesson tijeku ne daje Homework pravo. G5 čuva povijesni skup održanog sata i traži izričito kopiranje prijedloga.
- **Izmjene i zaštita:** G6 zaključava sadržaj i primatelje aktivacijom. Samo rok aktivne dodjele ostaje promjenjiv uz razlog i povijest. G7 zahtijeva provjeru vlasništva i pri ponavljanju, OperationId, ExpectedRevision, SQL jedinstvenost i najmanje 90 dana čuvanja potvrda operacija.
- **Posljedice:** očuvati sve retke 12.1 i praznu bazu. Bez promjene MIG-12.1-01, paralelnog agregata ili poslovnih učinaka predaje, bodovanja, Evidencea i slanja. [G1–G7](OPEN_QUESTIONS.md#phase-122--homework-assignment-creation--editing) su riješene odluke. Faza 12.3 ostaje zasebna.

### ADR-0039 — Homework overview and operational queues
- **Status:** Accepted — Phase 12.1, SA-12-01–07.
- **Razlog:** tekst iz završetka sata nema identitet dodjele, fiksne primatelje ni potvrđene predaje. Operativni redovi zahtijevaju stvarne owner-scoped podatke i nakon promjene članstva.
- **Odluka:** uvesti minimalnu migraciju za HomeworkAssignment, HomeworkAssignmentRecipient i jedan HomeworkSubmission identitet po dodjeli i učeniku. [Contract](HOMEWORK_OVERVIEW.md) definira lifecycle, predikate, UTC granice i privatnost.
- **Posljedice:** 12.1 čita samo autorizirane zapise. Bez produkcijskog seeda. Izrada i promjena sadržaja čekaju 12.2, evidentiranje i povijest predaja 12.3. Evidence i slanje zahtijevaju zasebna odobrenja.

### ADR-0038 — Read-only session history and historical provenance
- **Datum:** 2026-12-14
- **Status:** Accepted — SA-11-01–05 odobreni. SA je 2026-12-14 zaključao 11.1 i odobrio implementaciju 11.2.
- **Kontekst:** 7.1 i 7.2 trebaju prikaz stvarnih LessonSessiona iz Phase 10, uključujući
  poništene zapise, sa stabilnom navigacijom unutar učiteljskog konteksta.
- **Odluka:** Owner-scoped read modeli nad postojećim zapisima i exact-version referencama,
  uz participant snapshot, server-side Deferred redakciju i zasebno označen void audit.
  Usporedba plana i izvedbe te operativna točnost slijede Phase 10.3–10.5. Povijesna
  Mastery rekonstrukcija, upisi i budući lifecyclei zadržavaju zasebne contracte.
- **TECH-11-01:** Zakazani interval koristi spremljeni `ScheduledTimeZoneId` gdje je primjenjiv.
  Datumske granice, globalna povijest i nezakazani sati koriste odobrenu Teacher zonu uz eksplicitnu
  v1 zonu `Europe/Zagreb` do formalne postavke. UTC je autoritativan. Testirati DST granice.
- [Canonical contract](SESSION_HISTORY.md) i
  [prihvaćene SA odluke](OPEN_QUESTIONS.md#phase-11--povijest-sati-sa-documentation-gate).

### ADR-0037 — Atomic lesson closure, explicit Evidence and audited void
- **Datum:** 2026-12-13
- **Status:** Accepted — SA dokumentacijski review i tehnički gate prihvaćeni. Puna implementacija odobrena.
- **SA-10.5-01:** Vlasnik sata potvrđuje završetak i `GoalOutcome`. Otvorene aktivnosti
  razrješavaju se postojećim Phase 10.2 naredbama prije završetka.
- **SA-10.5-02:** Closure, odabrani Evidence, audit i idempotency ledger dijele jednu
  `Serializable` transakciju. Povezani kalendarski Session prelazi u `Held` u istoj
  transakciji. Retry istog zahtjeva vraća originalni commitani rezultat.
- **SA-10.5-03:** Teacher eksplicitno uključuje prihvatljiv zadnji efektivni Quick Check
  Attempt uz dokazivo porijeklo, metadata i leaf target. Kandidati s neobjavljenim
  Deferred feedbackom ostaju neprihvatljivi, uz postojeću redakciju.
- **SA-10.5-04:** Zaseban auditirani void završenog sata atomski invalidira samo njegove
  još efektivne Evidence lance. Kalendarski Session zadržava `Held`. Phase 11
  preuzima povijesne read modele i prikaz.
- **SA-10.5-05:** Završne bilješke, tekstualni prijedlog domaće zadaće i follow-up
  spremaju se uz closure radi povijesnog prikaza 7.2. Dodjela zadaće pripada Phase 12.
- **Tehnički gate:** SA odluke TECH-10.5-01–03 uvode eksplicitno transakcijsko
  vlasništvo. Standalone Evidence zadržava vlastitu transakciju. Closure ili void
  poziva iste Evidence operacije u transakciji čiji je jedini vlasnik orkestracija,
  uz isti Mastery/Readiness recalculation i postojeći idempotency contract.
  Detalji i acceptance kriteriji su u [LESSON_CLOSURE.md](LESSON_CLOSURE.md).

### ADR-0036 — Read-only Live Lesson Summary and plan-vs-executed metrics
- **Datum:** 2026-12-11
- **Status:** Accepted — Phase 10.4 documentation gate passed 2026-12-11.
- **SA-10.4-01:** Usporedba polazi od exact Ready `LessonPlanVersionId` zapisanog pri startu.
  Izvorni plan, trenutačni runtime redoslijed i kronologija starta prikazuju se odvojeno.
  Proteklo vrijeme i preostalo planirano opterećenje imaju zasebne mjere. Aktivno trajanje
  dostupno je samo iz potpunih audit intervala.
- **SA-10.4-02:** `Partial` i `Skipped` imaju zasebne kategorije. U punu dovršenost ulazi
  samo `Completed`.
- **SA-10.4-03:** Operativna točnost koristi posljednji efektivni rezultat po sudioniku,
  aktivnosti, segmentu materijala i exact Task verziji. Neobjavljeni Deferred feedback
  skriva cijeli pokazatelj točnosti u obuhvaćenom opsegu, uključujući agregate.
- **SA-10.4-04:** Grupni zbir računa se iz prihvatljivih opažanja izvornog participant
  snapshota. Sudionici bez predaje prikazuju se zasebno uz nedostupnu točnost.
- **SA-10.4-05:** Exact planirani attachmenti uspoređuju se s append-only usage segmentima.
  Zamjene, povratak na raniju verziju i povijesna nedostupnost zadržavaju zasebne zapise.
- **Granica:** Teacher-only, owner-scoped read model ostavlja runtime reviziju i izvorne
  zapise netaknutima. Evidence, Mastery i završetak sata ostaju u zasebnim contractima.
  Detalji i acceptance kriteriji su u [LIVE_LESSON_SUMMARY.md](LIVE_LESSON_SUMMARY.md).

### ADR-0035 — Read-only Live Student Diagnostic scoped to one participant
- **Datum:** 2026-11-29
- **Status:** Accepted — Phase 10.3 documentation gate passed 2026-11-29.
- **Opseg:** Odabrana aktivnost ili sve aktivnosti istog sata. Exact segmenti materijala i
  verzije zadatka čuvaju odvojenu povijest. Izvorni i efektivni odgovor te odobrena povijest
  ispravaka dostupni su samo ovlaštenom učitelju.
- **Vidljivost:** Deferred zaklanja rezultat i izvedene pokazatelje na serveru do objave.
  Moguća poteškoća traži najmanje dvije predaje i zadnji efektivni netočan rezultat uz
  vidljiv feedback. Signal ne pokreće Evidence, Mastery ni automatsku intervenciju.
- **Pristup:** Postojeći Teacher auth, vlasništvo sesije, članstvo sudionika i ograničena
  projekcija s keyset paginacijom. Povijesno čitanje slijedi kasniji closure contract.
  Detalji i usporedba s izvornim ekranom su u `LIVE_STUDENT_DIAGNOSTIC.md`.

### ADR-0034 — Teacher-mediated Universal Activity Runtime and immutable Attempts
- **Datum:** 2026-11-19
- **Status:** Accepted — Phase 10.2 canonical contract.
- **Kontekst:** PLUS 5 Ploča mora izvoditi različite aktivnosti u jednom shellu, čuvati
  stvarni individualni rad bez izmjene Ready plana i ne smije poistovjetiti Attempt,
  accuracy, Evidence i Mastery.
- **V1 renderer i identitet:** jedini procjenjivi renderer je
  `SINGLE_CHOICE_QUICK_CHECK`. Teacher posreduje pri unosu i eksplicitno bira jednog
  session Studenta; nema Student accounta ni remote kanala. Teacher-led runtime zadržava
  odvojeni progress po Studentu.
- **Attempt:** submitted zapis je immutable, veže exact activity/material usage/TaskVersion,
  dobiva server AttemptNumber, najviše tri pokušaja i zabranu nakon točnog odgovora.
  OperationId/fingerprint, revision i SQL concurrency štite retry i paralelni submit.
- **Activity i provenance:** kontrolirani lifecycle dopušta najviše jednu InProgress
  aktivnost. Ad-hoc intervencije i material replacement appendaju runtime/audit povijest;
  ne mijenjaju LessonPlan.
- **Evidence granica:** Phase 10.2 ne emitira EvidenceEvent niti mijenja Mastery/Readiness.
  Closure, teacher-assessed Evidence i finalizacija ostaju Phase 10.5/11. Detalji:
  `UNIVERSAL_ACTIVITY_RUNTIME.md`.

### ADR-0033 — Durable version-anchored LessonSession runtime and committed-save semantics
- **Datum:** 2026-11-15
- **Status:** Accepted — Phase 10.1 canonical contract.
- **Kontekst:** Screen 6.1 treba pokrenuti i oporaviti stvarni sat bez mutacije immutable
  LessonPlanVersiona, bez dupliciranih startova i bez lažnog `Saved` stanja.
- **Version anchoring:** svaki LessonSession referencira exact Ready LessonPlanVersion i
  materializira vlastite runtime aktivnosti te exact Material/Task reference. Plan ostaje
  nepromijenjen; jedan Ready snapshot može imati više zasebnih izvođenja.
- **Concurrency:** više aktivnih sati dopušteno je samo za različite calendar occurrencee ili
  različite unscheduled kontekste. Unique SQL granice, serializable start i idempotency ledger
  sprječavaju duplikate.
- **Calendar granica:** povezani Scheduled Session atomarno prelazi u InProgress. Kasnija
  promjena kalendara ne briše niti završava runtime; closure/reconciliation pripada Phase 10.5.
- **Save authority:** `Saved` nastaje samo nakon DB commita. OperationId + fingerprint,
  monotoni Revision i rowversion štite retry, stale write i recovery. External cache nije
  correctness authority.
- **Granice:** Phase 10.1 nema Complete/Void, Attempt, Evidence, Mastery, attendance ili
  billing write. Detalji: `LESSON_SESSION_RUNTIME.md`.

### ADR-0032 — Rowversion-safe Lesson Activity editing and bounded AI regeneration
- **Datum:** 2026-11-07
- **Status:** Accepted — Phase 9.8 FINAL LOCKED.
- **Kontekst:** Screen 5.5 treba uređivati jednu Draft aktivnost, ali canonical source ne
  zaključava concurrency, duplicate/delete/reorder atomiku ni granicu između manualnog
  authoringa i Phase 9.2 AI suggestiona.
- **Manualni authority:** owner-scoped Draft aktivnost dobiva bounded detail polja,
  `WorkMode`, Board flags i privatne Notes. Update, KC subset, duplicate, delete i reorder
  zahtijevaju CSRF i aktualni parent rowversion; duplicate duboko kopira exact KB/KC/
  MaterialVersion reference, a delete/reorder čuvaju contiguous redoslijed.
- **AI granica:** suggestion smije predložiti samo Name, PurposeDescription, Description,
  TeacherInstructions, StudentInstructions i WorkMode. Trajanje, Purpose enum, KB/KC,
  materijali/taskovi, redoslijed, parent, Board flags i Notes ostaju nepromjenjivi. Notes i
  identiteti nisu provider context. Pending traje 24 sata; Accept/Edit/Reject/Regenerate su
  eksplicitni i stale accept/edit vraća `409`.
- **Cost/privacy:** AI je defaultno isključen; manualni workflow nema provider poziv ni
  trošak. Nema PLUS 5 AI billing/credits/in-app naplate. Opcionalni deployment koristi
  zaključani EU Responses endpoint/model, `store=false`, serverski ključ, 10/10 min i
  50/dan/Teacher.
- **Persistence:** `LessonActivityAiSuggestion` čuva bounded lifecycle/audit, briše content
  nakon resolve/expiry i SQL triggerom 51340 štiti owner-scoped Draft target. Detalji:
  `LESSON_ACTIVITY_DETAIL_EDITING_AI.md`.

### ADR-0031 — Deterministic no-cost Lesson structure baseline and balance read model
- **Datum:** 2026-11-01
- **Status:** Accepted — Phase 9.5 IMPLEMENTED / REVIEW READY.
- **Kontekst:** Screen 5.2 treba koristan početni timeline kada je Lesson Builder AI
  defaultno isključen, bez lažnog AI autoriteta, dodatne naplate ili izmišljene readiness
  matematike.
- **Odluka:** server-owned `SYSTEM_BASELINE_V1` daje preview bez writea i bez provider poziva.
  Eksplicitni Teacher Apply atomarno stvara pet aktivnosti s exact Published
  KB-001/002/004/005 referencama; unclassified `CheckForUnderstanding` ne koristi Draft KB-006
  i nije AssessableTask/Attempt/Evidence. Goal/KC/optional Session duration jedini su inputi.
- **Vrijeme i balans:** `LessonPlanVersion.TargetDurationMinutes` je snapshot 5–480; default je
  60 ili exact Session duration. 60-min baseline je 5/10/15/20/10, a drugi targeti koriste
  weights 1/2/3/4/2 i deterministic largest remainder. Balance ima šest nebrojčanih
  `Satisfied/Warning/NotEvaluated` područja; nema overall scorea ni predikcije.
- **Materijali i cost:** Phase 9.5 vraća samo owner/Use + Active/current + Clean + exact-KC
  overlap candidate count. Ne attach-a materijal i MaterialRelevance ostaje NotEvaluated.
  AI je u UI-ju disabled; nema PLUS 5 AI billing/credits/in-app naplate.
- **Granice:** optimistic rowversion, CSRF, Teacher ownership, Draft-only i SQL snapshot
  zaštita ostaju authority. Material attachment, KB picker, editor/regeneration, Ready,
  Session runtime i Evidence ostaju kasnije faze. Detalji: `LESSON_BUILDER_TIMELINE_BALANCE.md`.

### ADR-0030 — Versioned System Knowledge Block catalog with typed applicability
- **Datum:** 2026-10-30
- **Status:** Accepted — Phase 9.3 FINAL LOCKED.
- **Kontekst:** canonical source potvrđuje roster KB-001–KB-025, ali samo KB-001–KB-005 ima
  approved maturity, dok ostali dokumenti ostaju draft i ne definiraju versioning,
  deterministic eligibility, composition ni production deployment.
- **Katalog:** svih 25 codeova su immutable System-owned stable roots. Version statusi su
  Draft/Published/Retired, root Active/Retired, a Published/Retired snapshot je immutable.
  KB-001–KB-005 početno su Published v1; KB-006–KB-025 Draft v1, ne-selectable i nisu AI
  candidates. Promjena Published sadržaja stvara novu verziju; historical reference ostaje.
- **Activity granica:** LessonActivity i ActivityTemplateVersion referenciraju optional exact
  KnowledgeBlockVersion. V1 dopušta najviše jedan primary KB po aktivnosti, no-KB aktivnost je
  valjana, a KB nikad ne auto-mapira KnowledgeComponent niti emitira Evidence.
- **Applicability:** typed server rules odvajaju Required hard eligibility od Recommended
  warninga i koriste `Satisfied/NotSatisfied/Unknown`. Min/Optimal/Max duration je guidance;
  canonical LessonActivity duration ostaje Teacherov i ne auto-revertira se. AI smije samo
  rankirati/objasniti current Published/Active/hard-eligible candidates.
- **Sequence/composition/privacy:** typed predecessor/successor metadata ne radi silent
  reorder. KB-024/025 mogu biti Composite; activity nesting je acyclic i najviše parent→child,
  a child duration sum ne smije prijeći parent pri Ready potvrdi. Phase 9.2 privacy ima
  prednost nad legacy notes/PII/raw-Evidence/motivation/Student-memory pravilima.
- **Deployment:** 25 rootova i initial v1 snapshoti dolaze kroz migration/explicit catalog
  deployment, nikad API startup upsert. Obični Teacher/Lesson Builder API ne mutira System
  katalog. Detalji: `KNOWLEDGE_BLOCK_CATALOG.md`.

### ADR-0029 — Privacy-minimized default-disabled Lesson Builder AI suggestions
- **Datum:** 2026-10-30
- **Status:** Accepted — Phase 9.2 FINAL LOCKED.
- **Kontekst:** Lesson Builder treba Student/Group-aware prijedloge, ali Phase 7.9 Presentation
  AI namjerno ne zaključava PII, learning-context, fairness, feedback-learning, moderation,
  retention ni audit granice planiranja sata.
- **Provider i cost:** application ovisi o `ILessonBuilderAiAssistant`; v1 adapter je OpenAI
  Responses API, model `gpt-6.1-sol`, EU endpoint i `store=false`. Integracija je defaultno
  isključena, poziva se samo eksplicitnom Teacher akcijom, nema PLUS 5 AI billing/in-app
  naplate, tools/web/file/computer pristupa, provider memoryja ni binaryja.
- **Privacy:** dedicated server context builder uklanja Student/Guardian PII, sensitive data,
  Teacher free-form notes i raw Evidence/history. Dopušteni su bounded canonical readiness,
  relevantni 30-day Evidence summary, najviše pet relevantnih lesson summaryja, structured
  homework, AI-shareable interest i neutralni instructional-support tagovi. Individualni
  request ne uključuje druge Studente; group request koristi ephemeral pseudonime i ne smije
  optimizirati samo prosjek ili otkriti cross-student podatke.
- **Authority i lifecycle:** strict versioned schema stvara 24-satni Pending suggestion uz
  structured explainability/provenance i moderation. Accept/Edit/Reject su eksplicitni;
  regenerate stvara novi Replaced lifecycle zapis, a undo je normalna rowversion-safe Draft
  mutation. AI ne direct-writa LessonPlan, ne pokreće LessonSession i ne stvara Attempt,
  Evidence ili Mastery/Readiness promjenu.
- **Learning i operations:** `UseMyAiFeedback=false` je default. Opt-in/resettable lokalni
  profil pamti samo Teacher-style preference, nikad Student-specific memory; nema provider
  fine-tuninga/training feedbacka. Limit je 10 requestova/10 min i 50/dan/Teacher, payload
  najviše 64 KiB, timeout 30 s i najviše jedan transient network/5xx retry. Manualni workflow
  uvijek ostaje dostupan. Detalji: `LESSON_BUILDER_AI.md`.

### ADR-0028 — Versioned Lesson Plan and snapshot-based activity planning
- **Datum:** 2026-10-30
- **Status:** Accepted — Phase 9.1 FINAL LOCKED.
- **Kontekst:** Lesson Builder source zaključava planiranje prije runtimea, ali nije definirao
  formalni lifecycle, verzioniranje, ownership, concurrency ni odnos templatea, aktivnosti,
  Knowledge Blocka, materijala i procjenjivih taskova.
- **Odluka:** `LessonPlan` je stabilni Teacher-owned root s `Active/Archived` lifecycleom,
  `Student XOR Group` participantom, opcionalnim same-context Sessionom i current Ready
  referencom. Sadržaj je versioned `Draft/Ready/Superseded`; samo Draft je mutable, confirm je
  atomski, a edit/restore uvijek stvaraju novi Draft. Root i version imaju odvojeni optimistic
  concurrency authority.
- **Aktivnosti:** `ActivityTemplateVersion` se instancira kao neovisni `LessonActivity`
  snapshot. Teacher template je privatan, System template globalan; Published/Retired verzije
  su immutable. Aktivnost ima contiguous order, trajanje 1–480, eksplicitni instructional KC
  mapping te exact MaterialVersion i AssessableTaskVersion reference. TaskVersion mora
  pripadati materijalu attached istoj aktivnosti.
- **Knowledge/Evidence granica:** Knowledge Block je opcionalna versioned pedagoška
  klasifikacija i nije KnowledgeComponent, template ni aktivnost; ne mapira KC automatski.
  Planirani Quick Check nije Attempt ni EvidenceEvent, a Ready plan ne stvara ni pokreće
  LessonSession.
- **Granice:** Phase 9.1 je dokumentacijski contract bez domain/EF/schema/API/UI
  implementacije. AI privacy/explainability/audit ostaje Phase 9.2, versioned KB katalog Phase
  9.3, a persistence i workflow 9.4–9.9. Detalji: `LESSON_BUILDER_DOMAIN.md`.

### ADR-0027 — Default-disabled bounded Presentation AI suggestions
- **Datum:** 2026-10-25
- **Status:** Accepted — Phase 7.9 IMPLEMENTED / REVIEW READY.
- **Kontekst:** canonical Presentation source dopušta AI pomoć za draft, tekstualne elemente,
  Quick Check i Knowledge mapping, ali ne zaključava provider, privacy, trošak, confirmation,
  retention ni failure granicu. Korisnik izričito ne želi dodatnu obaveznu naplatu niti
  naplatu kroz PLUS 5.
- **Odluka:** application koristi provider-neutralni `IPresentationAiAssistant`; v1 adapter je
  OpenAI Responses API, model `gpt-6.1-sol`, EU endpoint, `store=false`, bez tools/web/file
  pristupa i bez automatskog fallback modela. Integracija je defaultno isključena, ne radi
  vanjske pozive niti stvara trošak dok je deployment owner izričito ne uključi vlastitim
  serverskim ključem. PLUS 5 nema AI billing, credits ni in-app kupnju.
- **Privacy:** server šalje samo bounded version-bound Material/Presentation tekst i, za
  mapping, najviše 100 eligible leaf kandidata. Student/Guardian/Attempt/Evidence/
  mastery/readiness, binary asseti, credentials i storage podatci zabranjeni su. Promptovi su
  server-owned; Material i Teacher tekst su nepouzdani data context.
- **Authority:** strict JSON-schema response stvara samo 24-satni Pending suggestion. Accept,
  Edit ili Reject su eksplicitni serverski lifecycle; canonical write ide tek nakon ponovne
  ownership/concurrency/schema/domain validacije kroz typed servise. AI ne može publishati,
  stvarati Evidence ili izravno pisati EF/bazu.
- **Operations:** 20 requestova/10 minuta/Teacher, 8 KiB request, timeout najviše 30 sekundi i
  najviše jedan transient network/5xx retry. Logovi isključuju prompt/response/free text/key;
  resolve/expiry briše generated content i zadržava samo minimalni provenance metadata.
- **Granice:** live paid provider call nije acceptance preduvjet; ručni workflow uvijek radi.
  Student personalization, extraction, multimodal/asset AI, autonomous publish i Lesson
  Builder/model-improvement ostaju izvan 7.9. Detalji: `PRESENTATION_AI_ASSISTANCE.md`.

### ADR-0026 — Version-bound relational PresentationDocument with typed element payloads
- **Datum:** 2026-10-09
- **Status:** Accepted — Phase 7.1 FINAL LOCKED.
- **Kontekst:** nativni PLUS 5 Slide Editor treba stabilne slide/element identitete, česte
  concurrency-safe promjene, tipove sadržaja koji evoluiraju i preciznu vezu procjenjivog
  elementa s postojećim TaskVersionom, bez pretvaranja cijelog dokumenta u nevalidirani JSON.
- **Odluka:** `PresentationDocument` pripada točno jednoj Draft/Active/Superseded
  `MaterialVersion`. Dokument, slajd, redoslijed, geometry, asset i Task reference relacijski su;
  samo type-specific presentation payload ostaje bounded schema-versioned JSON. Draft je
  mutable uz vlastiti rowversion, a Active/Superseded snapshot immutable.
- **Evidence granica:** instructional slajd/element nikad nije dokaz. Assessable element nosi
  exact same-MaterialVersion `AssessableTaskVersion` vezu i ponovno koristi Phase 6.5 leaf
  Knowledge mapping; scoring i pedagoški metadata ne dupliciraju se u element payloadu.
- **Storage/publish:** user asseti ostaju private, version-bound i Clean-only. Prije publisha
  validirani graph daje deterministic server-generated presentation ZIP manifest koji čuva
  postojeći Clean `MaterialFile` activation invariant; graph je canonical, paket derived.
- **Granice:** 7.1 ne stvara schema/API/UI. Slide CRUD, handleri, Quick Check, autosave i
  publish slijede 7.2–7.8, a AI ostaje blokiran do zasebne odluke. Detalji:
  `PRESENTATION_SLIDE_DOCUMENT_MODEL.md`.
- **Phase 7.2 primjena:** uvedeni su version-bound document/slide redci, Draft-only SQL
  zaštita, document `rowversion` nakon inicijalnog Material-revision createa te atomski
  add/delete/duplicate/reorder praznih slajdova. Ova primjena ne mijenja 7.1 typed-element,
  asset, assessable ili publish granice.
- **Phase 7.3 primjena:** uvedeni su version-bound `TEXT`, `IMAGE`, `SHAPE` i `TABLE` elementi,
  closed v1 payload registry, logical-canvas geometry/z-index te private Clean-only image
  asseti s quarantine, fail-closed malware scanom i same-version SQL zaštitom. Slide duplicate
  klonira elemente, a Material restore kopira elemente i assete u novu version boundary.
  Teaching/assessable, autosave i publish granice ADR-a ostaju nepromijenjene.
- **Phase 7.4 primjena:** uvedeni su instructional `RULE`, `EXAMPLE`, `VOCABULARY`,
  `QUESTION`, `VIDEO` i `AUDIO`. AUDIO v1 je isključivo `.mp3`/`audio/mpeg`, najviše 25 MiB,
  uz server-side MPEG frame/optional ID3v2 validaciju, private quarantine, fail-closed scan i
  obavezni `autoplay = false`. VIDEO ostaje na postojećem MP4 contractu. Media elementi imaju
  same-version Clean asset istog kind codea; SQL error `51245` štiti granicu. Instructional
  pitanje nije AssessableTask, Attempt ni Evidence.
- **Phase 7.5 primjena:** `QUICK_CHECK` je single-choice assessable element koji atomski
  stvara/referencira exact same-MaterialVersion `AssessableTaskVersion` tipa
  `SINGLE_CHOICE_QUICK_CHECK`. TaskVersion je jedini authority za prompt, 2–8 server-keyed
  opcija, jedan correct answer, Difficulty, EvidenceType i `MaxPoints = 1`; bounded element
  payload sadrži samo `schemaVersion = 1`. Draft bez mappinga je dopušten tijekom authoringa,
  ali postojeći activation invariant i dalje zahtijeva leaf Knowledge target prije aktivacije.
  Attempt, Evidence, student response runtime i mapping UI nisu uvedeni.
- **Phase 7.6 primjena:** Quick Check ponovno koristi exact
  `AssessableTaskVersionKnowledgeComponent` junction. Novi izbori ograničeni su na
  Published/Active leaf targete, dok postojeći Retired/Deprecated target ostaje
  version-explicit, čitljiv i uklonjiv. Mapping set sprema se atomski s TaskVersion writeom
  pod document rowversionom; nema automatskog mapiranja, weighta, parent expansiona, Attempta
  ni Evidence emissiona.
- **Phase 7.7 primjena:** valjane element promjene spremaju se nakon 800 ms debouncea ili
  manualnog flusha kroz postojeće typed writeove i aktualni document rowversion. Tab-scoped
  `sessionStorage` recovery vrijedi samo dok se bazni element nije promijenio. Stale write
  zaustavlja autosave, čuva lokalni unos i traži eksplicitni reload; nema last-write-wins,
  field-level mergea, offline queuea ni nove persistence/API granice.
- **Phase 7.8 primjena:** owner-scoped review čita stvarni Draft graph. Publish pod oba
  Material/Document rowversion authorityja ponovno validira slajdove, typed payload, Clean
  same-version assete i Quick Check mapping, deterministički generira private
  `application/vnd.plus5.presentation+zip` s fiksnim entry timestampom i SHA-256 te nakon
  storage staginga u serializable SQL transakciji supersedea prethodnu Active verziju i
  aktivira Draft. Relacijski graph ostaje canonical, package derived; concurrency/failure
  kompenzira novi object, nema public URL-a, client exporta, Attempta ni Evidencea.

### ADR-0025 — Version-bound assessable Task metadata and leaf Evidence targets
- **Datum:** 2026-10-04
- **Status:** Accepted — Phase 6.5 FINAL LOCKED.
- **Kontekst:** Screen 4.2 i Materials source zahtijevaju atomski procjenjivi zadatak s
  Difficultyjem, EvidenceTypeom, scoringom i preciznim Knowledge targetima, dok Material
  usage samo po sebi ne smije postati dokaz znanja.
- **Odluka:** `AssessableTask` je stabilni identitet unutar Materiala, a
  `AssessableTaskVersion` je snapshot točne Draft/Active/Superseded MaterialVersion granice.
  Snapshot nosi prompt, otvoreni canonical task type code, Difficulty 1..5, zaključani v1
  EvidenceType, pozitivan max score te correct-answer/evaluation-criterion podatke.
- **Mapping:** svaki Task prije aktivacije mora imati barem jedan M:N target, isključivo leaf
  KnowledgeComponent iz Published/Retired modela. SQL štiti Draft-only mutacije, leaf/model
  valjanost i minimalnu kardinalnost pri aktivaciji MaterialVersion.
- **Evidence granica:** Task je samo versioned source metadata. Attempt, pomoć, kontekst,
  grading i eksplicitni Evidence emission nisu uvedeni; sam prikaz ili korištenje materijala
  ne mijenja mastery/readiness.
- **Granice:** nema write API/UI-ja, response/options runtimea, seeda task typeova,
  Lesson/Homework/Board integracije ni automatskog Evidencea. Detalji:
  `ASSESSABLE_TASK_METADATA.md`.

### ADR-0024 — Version-bound Material pedagogical metadata
- **Datum:** 2026-09-29
- **Status:** Accepted — Phase 6.2 FINAL LOCKED 2026-09-29.
- **Kontekst:** Material source zahtijeva Program, razred, CEFR, cilj, tagove, kurikularne
  ishode i Knowledge Components, dok 6.1 zaključava da povijesni snapshot pripada konkretnoj
  `MaterialVersion`.
- **Odluka:** Program/SchoolGrade/ProficiencyLevel/LearningGoal su nullable direct snapshot
  metadata; tags, CurriculumOutcome i KnowledgeComponent su version-bound skupovi. Program je
  ograničen na Material ownera, CEFR koristi generički ProficiencyLevel framework, a tag ostaje
  strogo odvojen od Knowledge Componenta.
- **Lifecycle:** mapping se mijenja samo na Draft verziji. Active/Superseded metadata je
  immutable. Material smije referencirati samo Published/Retired KnowledgeModel; Retired ostaje
  valjan za history/restore. Instructional mapping nije Evidence i zato nije leaf-only.
- **Granice:** nema API/UI-ja, seeda, AI automappinga, algoritamskih weightova, Task metadata ni
  Evidence emisije. Detalji: `MATERIAL_METADATA_MAPPING.md`.

### ADR-0023 — Private version-bound Material storage and fail-closed content lifecycle
- **Datum:** 2026-09-29
- **Status:** Accepted — SA/Product odluka za Phase 6.1.
- **Kontekst:** Material source opisuje library/import/version flow, ali ne zaključava binary
  storage, format/size, malware, sharing, history ni AI privacy sigurnosne granice.
- **Storage:** SQL čuva metadata; binary je u private S3-compatible object storageu iza
  `IMaterialObjectStorage`, s Cloudflare R2 kao početnim production providerom. API disk nije
  persistent storage, klijent ne bira object key, a signed read access traje najviše pet minuta.
- **Security:** v1 dopušta PDF 50 MB, DOCX 25 MB, PPTX 100 MB, MP4 250 MB i restricted ZIP
  100 MB/500 MB expanded. Extension, MIME, signature/structure i ZIP zaštita moraju se slagati;
  malware scan je obavezan i fail-closed prije bilo kakve uporabe.
- **Lifecycle/history:** `Material` ima jednog Teacher ownera i `rowversion`; immutable
  `MaterialVersion` ide Draft → Active → Superseded, exact file nosi SHA-256, a restore stvara
  novu verziju. Povijesni Lesson i budući Task moraju referencirati exact verziju.
- **Sharing/AI:** visibility je Private/Shared, grantovi su samo View/Use bez edit/re-share ili
  implicitnog Student/Group/Evidence pristupa. AI radi samo nad Clean sadržajem kao optional
  suggestion; Teacher Accept/Edit/Reject je obavezan, provider/privacy prethodno odobren, a AI
  failure ne blokira ručni workflow.
- **Granice:** nema upload/UI-ja, Task aggregatea, production AI-ja, preview conversiona,
  quota/billinga ili hard-delete retentiona u 6.1. Detalji: `MATERIAL_FOUNDATION.md`.

### ADR-0022 — Deterministic versioned Mastery / Readiness projections
- **Datum:** 2026-09-25
- **Status:** Accepted — SA/product odluka za Phase 5.5.
- **Kontekst:** Evidence metadata opisuje kvalitetu dokaza, ali bez pedagoškog rezultata,
  weightinga, decaya, confidencea i coverage pravila ne daje reproducibilnu procjenu znanja.
- **Odluka:** Observation/Correction dobivaju `PerformanceScore 0..1`. `readiness-v1` koristi
  zaključane metadata multipliere, 90-dnevni exponential half-life s floorom `0.10`, samo
  najnoviji valjani event po chainu i weighted-average leaf mastery.
- **Confidence/readiness:** confidence ovisi o effective weightu i distinct chainovima; formalni
  readiness zahtijeva weight `>=2` i najmanje dva chaina. Statusi su `InsufficientData`,
  `NeedsWork`, `Developing`, `Ready`, `Strong`; Ready/Strong zahtijevaju Medium+ confidence.
- **Agregacija:** parent i Area koriste samo neposrednu djecu jednakom težinom i 70% coverage;
  Outcome parent mapping širi se na deduplicirane leaf potomke. Nema hierarchy double countinga.
- **Persistence/operacije:** Evidence ostaje authority, a component/Area/Outcome estimatei su
  rebuildable projections s `AlgorithmVersion = readiness-v1`. Event write recalculira pogođeni
  path; daily refresh oko 02:00 Europe/Zagreb koristi SQL lease i bounded batch processing.
- **Granice:** nema AI-ja, school-grade mapiranja, UI-ja, Teacher overridea, preporuka, Taska,
  production emitera ili personaliziranih weightova. Detalji: `MASTERY_READINESS.md`.

### ADR-0021 — Complete immutable Evidence metadata snapshot
- **Datum:** 2026-09-24
- **Status:** Accepted — SA odluka za Phase 5.4.
- **Kontekst:** EvidenceEvent lifecycle je zaključan u 5.3, ali glossary je ostavio otvorene
  canonical metadata kataloge i granicu između source authoringa i povijesnog evidence zapisa.
- **Odluka:** svaki Observation/Correction sprema potpuni snapshot: ordinalni `Difficulty 1..5`,
  `EvidenceType` (`Recognition`, `Understanding`, `Application`, `Production`),
  `AssistanceLevel` (`Independent`, `MinorAssistance`, `SignificantAssistance`, `NotObserved`) i
  `EvidenceContext` (`Lesson`, `Homework`, `Assessment`, `IndependentPractice`).
- **Lifecycle:** Correction zamjenjuje cijeli efektivni snapshot bez read-time nasljeđivanja;
  Invalidation nema metadata. Snapshot ostaje nepromijenjen kada se kasnije promijeni source.
- **Persistence:** canonical codeovi su bounded string vrijednosti s DB CHECK zaštitom; nema
  lookup tablica, backfilla ili zasebne metadata-version kolone. Katalozi su stabilni i buduće
  proširenje može biti samo aditivno.
- **Granice:** Difficulty može potjecati iz budućeg Task authoringa, ali 5.4 ne uvodi Task model.
  Assistance i Context opisuju runtime evidence trenutak. Nema weightinga, masteryja, readinessa,
  UI-ja, javnog API-ja ili production emitera. Detalji: `EVIDENCE_METADATA.md`.

### ADR-0020 — Student-specific append-only Evidence Event chain
- **Datum:** 2026-09-24
- **Status:** Accepted — SA odluka za Phase 5.3.
- **Kontekst:** budući Attempt i drugi rezultati mogu biti ulaz u pedagošku procjenu, ali
  Attempt, completion i accuracy nisu sami po sebi Evidence niti mastery.
- **Odluka:** Evidence nastaje samo eksplicitnim server-controlled emissionom. Student-specific
  root ima obavezni `SourceKind`/`SourceId` provenance i idempotency po
  `(StudentId, SourceKind, SourceId)`. Nema generičkog javnog write API-ja.
- **Targeti:** jedan EvidenceEvent mapira se čistim M:N odnosom na jedan ili više leaf
  KnowledgeComponenta iz Published ili Retired modela. Draft, parent i KnowledgeArea targeti
  nisu dopušteni; nema weighta, scorea, masteryja ili readinessa.
- **Lifecycle:** povijest je append-only linearni `Observation → Correction → Invalidation`
  chain. Correction je potpuna zamjena efektivnog Phase 5.3 payloada, Invalidation je bez
  targeta i terminalna, fork/cycle/in-place rewrite/hard-delete su zabranjeni.
- **Ownership/vrijeme:** ownership se izvodi preko Studenta bez dupliciranog Teacher FK-a;
  svaki write provjerava Teacher ownership. `OccurredAtUtc` i `RecordedAtUtc` ostaju odvojeni.
- **Granice:** Phase 5.4 definira metadata, Phase 5.5 scoring/readiness, a stvarni emitters
  nastaju samo u svojim feature fazama. Detalji: `EVIDENCE_EVENT.md`.

### ADR-0019 — Versioned Knowledge Model with single-parent component trees
- **Datum:** 2026-09-16
- **Status:** Accepted — SA odluka za Phase 5.2.
- **Kontekst:** Curriculum hijerarhija postoji, ali kontrolirana interna struktura znanja mora
  ostati odvojena od Curriculuma, slobodnih tagova, Teacher ownershipa i budućih individualnih
  evidence/mastery podataka.
- **Odluka:** `KnowledgeModel` je globalna versioning granica sa stanjima `Draft`, `Published`
  i `Retired`. Odvojeni `KnowledgeArea` organizira single-parent `KnowledgeComponent` stablo;
  parent je uvijek iz istog modela i Area, bez ciklusa i hardkodirane dubine.
- **Lifecycle:** Draft struktura se može uređivati; Published/Retired semantika i hijerarhija
  su immutable i ne hard-deleteaju se. Promjena kroz verzije dobiva novi Component ID i
  opcionalni lineage samo unutar istog `KnowledgeModel.Code`, uz različit `Version`.
- **Integracija:** `CurriculumOutcomeKnowledgeComponent` je čisti M:N s composite PK-om, bez
  weighting/readiness polja. Mapping INSERT/UPDATE/DELETE dopušteni su samo dok je pripadajući
  `KnowledgeModel` Draft; Published/Retired mapping je immutable. Komponente nemaju
  Curriculum/Grade/Level/Program/Teacher FK.
- **Evidence granica:** budući direct Evidence cilja samo leaf; Phase 5.2 ne sprema eligibility,
  evidence, mastery, readiness ili postotke i ne uvodi produkcijski katalog.
- **Detalji:** `KNOWLEDGE_COMPONENT_MODEL.md`.

### ADR-0018 — Version-bound CurriculumOutcome adjacency hierarchy
- **Datum:** 2026-09-16
- **Status:** Accepted — SA odluka za Phase 5.1.
- **Kontekst:** Knowledge/Evidence faza treba stabilnu curriculum hijerarhiju, ali ne postoji
  odobren authoritative katalog niti dokaz da je jedna pedagoška taksonomija univerzalna.
- **Odluka:** `CurriculumOutcome` je globalni referentni entitet unutar konkretne `Curriculum`
  verzije. Hijerarhija koristi nullable self-referencing parent, nema hardkodiranu dubinu ni
  tipove, zahtijeva same-Curriculum parent, zabranjuje self/cycle i ima eksplicitni
  `SortOrder`.
- **Identitet/provenance:** interni GUID nije službeni identifikator. `OfficialCode` je nullable,
  čuva objavljenu vrijednost, jedinstven je unutar Curriculum verzije i smije postojati samo uz
  `SourceAuthority` + `SourceReference`. Phase 5.1 ne odobrava niti uvozi katalog.
- **Versioning:** Curriculum verzija je granica nepromjenjivosti; nema per-outcome temporalnih
  polja ni in-place verzioniranja. Nullable `SupersedesOutcomeId` dopušten je samo prema drugoj
  verziji iste Curriculum obitelji kada je lineage poznat: `Curriculum.Code` mora biti isti, a
  `Curriculum.Version` različit.
- **Knowledge granica:** outcome nije Knowledge Component i nema mastery/readiness/evidence
  podatke. Budući odnos je eksplicitni M:N mapping, ali mapping model ne nastaje u 5.1.
- **Posljedice:** uvodi se samo domain/persistence/query-test foundation i migracija, bez API-ja,
  UI-ja, seeda, importa ili Teacher authoring lifecyclea. Detalji su u
  `CURRICULUM_HIERARCHY.md`.

### ADR-0017 — Rolling recurrence replenishment zatvara Schedule fazu
- **Datum:** 2026-09-16
- **Status:** Accepted — SA odluka nakon Phase 4.5 reviewa.
- **Kontekst:** open-ended `RecurringSessionSeries` ima `EndsOn = null`, ali početni create
  materializira samo zaključanih 12 tjedana. Bez replenishmenta canonical serija ostaje
  aktivna, dok se novi konkretni `Session` zapisi nakon isteka početnog prozora više ne bi
  pojavljivali.
- **Odluka:** prije Phase 5 uvodi se Phase 4.6 — Recurrence materialization replenishment.
  `Plus5.Api` `BackgroundService` radi startup catch-up i zatim svakih 6 sati. Održava
  sljedećih 12 tjedana za aktivne open-ended serije i idempotentno stvara samo nedostajuće
  occurrencee u ograničenim batchovima i kratkim transakcijama po seriji.
- **Invarijante:** postojeći exception, `Cancelled`, `Held` i `InProgress` occurrence datumi
  ne regeneriraju se; poštuju se supersession lineage, DST i conflict pravila. Izvršavanje
  mora biti sigurno u više instanci, observable i dokazano stvarnim SQL concurrency/
  idempotency testovima.
- **Koordinacija:** SQL-backed expiring lease dopušta samo jedan globalni run. Instanca koja
  ne dobije lease radi `skip run`, što nije greška. In-memory singleton, SQL Agent, vanjski
  cron i novi infrastrukturni servis nisu vlasnici procesa.
- **Conflict/retry:** business conflict ili DST problem preskače samo occurrence, trajno se
  evidentira i ponovno evaluira u sljedećem 6-satnom runu. Nema automatskog pomicanja,
  overridea ili promjene serije. Tranzijentni infrastrukturni kvar ima najviše tri pokušaja s
  exponential backoffom; nema beskonačnog retryja.
- **Evidence:** `ScheduleMaterializationIssue` čuva stabilni issue tip, occurrence datum,
  first/last seen, attempt count i resolution vrijeme bez exception stack tracea ili
  osjetljivog payloada. Strukturirani logovi pokrivaju run, lease, rezultate i failure.
- **Granice:** nema novog UI-ja ni javnog API-ja. Detaljni zaključani contract je
  `RECURRENCE_MATERIALIZATION.md`; Teacher conflict override ostaje zasebna odgođena odluka.
- **Posljedice:** Phase 4 nije završena prihvaćanjem 4.5. Phase 5.1 ne počinje prije završnog
  acceptancea Phase 4.6.

### ADR-0016 — Promjena Programa grupe samo bez aktivnih članstava
- **Datum:** 2026-09-11
- **Status:** Accepted — SA odluka za Phase 3.7.
- **Kontekst:** promjena `Group.ProgramId` dok grupa ima aktivne članove mogla bi implicitno
  promijeniti Student aggregate ili neočekivano završiti povijesna članstva.
- **Odluka:** `Group.ProgramId` smije se promijeniti samo kada grupa nema aktivnih
  `GroupMembership` redaka. Pokušaj promjene uz `activeMembershipCount > 0` odbija se
  kontroliranim business rezultatom. Frontend unaprijed zaključava Program i objašnjava
  razlog, ali backend uvijek ponovno provjerava pravilo u transakciji.
- **Posljedice:** nema masovnog ažuriranja Student Programa i nema automatskog završetka
  članstava. Teacher mora učenike eksplicitno ukloniti ili premjestiti, promijeniti Program
  prazne grupe te ih po potrebi ponovno dodati postojećim membership workflowom.
- **Alternative:** implicitna promjena Programa svih učenika i automatsko zatvaranje
  članstava eksplicitno su odbijeni.

### ADR-0015 — Group create, opcionalna otvorena serija i početnih 12 tjedana
- **Datum:** 2026-09-11
- **Status:** Accepted — SA odluke za nastavak 3.6.
- **Odluka:** grupa se sprema kao Active s 0..N učenika i 0..N rasporeda. Broj članova ne mijenja status; automatska deaktivacija je rejected behavior. Nema MinimumStudents.
- **Raspored:** canonical serija može imati `EndsOn = null`. Početna materializacija obuhvaća 12 tjedana (84 lokalna dana), od kasnijeg od današnjeg datuma u Europe/Zagreb i StartsOn, s exclusive gornjom granicom; raniji uneseni EndsOn uključiv je i skraćuje prozor. Ne generiraju se već započeti termini. Nema business limita trajanja serije.
- **Integritet:** grupa, početna članstva, serije i početni Sessioni jedna su Serializable transakcija. Ownership, capacity, Student rowversion, aktivno članstvo i vremenski konflikti validiraju se prije commita. Konflikt nema override.
- **Operativne granice:** početni generator je bounded; Phase 4.6 replenishment mora ponovno provjeriti konflikte/DST pri svakom širenju prozora. Spremanje nije jamstvo nekonfliktnosti svih budućih beskonačnih pojava. Nema background servisa u 3.6.
- **Posljedice:** nullable EndsOn migracija bez izmjene postojećih datuma; postojeći read model mora uključiti otvorene serije. Zaštita veličine pojedinačnog create zahtjeva: najviše 100 početnih članova i 14 tjednih slotova; to nije ograničenje Capacity grupe.
- **Navigacija:** postojeći React Router data-router adapter omogućuje službeni useBlocker za potpuni SPA Back/Forward gate; nema nove biblioteke ili server-state migracije.

Ovdje se zapisuju arhitekturne i trajne implementacijske odluke.

## Format

### ADR-0001 — <Naziv odluke>
- **Datum:** YYYY-MM-DD
- **Status:** Proposed / Accepted / Superseded
- **Kontekst:** ...
- **Odluka:** ...
- **Razlozi:** ...
- **Posljedice:** ...
- **Alternative:** ...

---

Tehnološki baseline za Phase 0.3 zaključan je kroz Accepted ADR-0001–ADR-0005.

## Accepted decisions

### ADR-0001 — React + TypeScript frontend
- **Datum:** 2026-08-23
- **Status:** Accepted
- **Kontekst:** PLUS 5 zahtijeva bogat interaktivni web UI i fazni razvoj odvojen od server business logike.
- **Odluka:** Frontend koristi React + TypeScript + Vite.
- **Razlozi:** snažan ecosystem, tipizirani contracti, modularan UI, prikladno za kompleksne interaktivne ekrane.
- **Posljedice:** frontend je API klijent; server ostaje autoritet za business/security pravila.
- **Alternative:** Blazor i drugi frontend frameworkovi nisu odabrani.

### ADR-0002 — ASP.NET Core / .NET backend
- **Datum:** 2026-08-23
- **Status:** Accepted
- **Kontekst:** Potreban je siguran, testabilan backend s kompleksnom poslovnom logikom i SQL persistenceom.
- **Odluka:** Backend koristi C# + ASP.NET Core na .NET 10 baselineu.
- **Razlozi:** stabilan web stack, dobar performance, security tooling, EF Core i kvalitetna testabilnost.
- **Posljedice:** nove backend komponente moraju slijediti `BACKEND_ENGINEERING_STANDARD.md`.
- **Alternative:** nisu odabrane u trenutnom baselineu.

### ADR-0003 — SQL Server + EF Core migrations
- **Datum:** 2026-08-23
- **Status:** Accepted
- **Kontekst:** PLUS 5 ima izrazito relacijske domene: korisnici, učenici, grupe, raspored, kurikulum, evidence i materijali.
- **Odluka:** Primarna OLTP baza je Microsoft SQL Server; schema evolution kroz verzionirane EF Core migracije.
- **Razlozi:** transakcijska konzistentnost, constrainti, relacijski upiti, zreo .NET integration.
- **Posljedice:** 3NF je default; ručne production schema izmjene nisu normalan workflow.
- **Alternative:** NoSQL nije odabran kao primarna baza.

### ADR-0004 — Modularni monolit prije mikroservisa
- **Datum:** 2026-08-23
- **Status:** Accepted
- **Kontekst:** Cilj je siguran fazni razvoj i 10.000+ korisnika bez nepotrebne operativne složenosti.
- **Odluka:** PLUS 5 započinje kao modularni monolit s jasnim domenskim granicama i mogućnošću horizontalnog skaliranja API-ja.
- **Razlozi:** niži razvojni i operativni trošak; 10.000+ korisnika ne zahtijeva mikroservise po defaultu.
- **Posljedice:** mikroservisi/message broker/Kubernetes zahtijevaju novi ADR i izmjeren razlog.
- **Alternative:** microservices-first je odbijen.

### ADR-0005 — Docker kao deployment artifact; VPS kasnije
- **Datum:** 2026-08-23
- **Status:** Accepted
- **Kontekst:** Razvoj koristi Docker, a produkcija će kasnije biti deployana na VPS.
- **Odluka:** Aplikacija se pakira u Docker image; Docker Compose je dopušten za lokalni razvoj i inicijalni single-VPS topology. Produkcijski VPS detalji zaključavaju se u release/deployment fazi.
- **Razlozi:** reproducibilan environment, jednostavniji deployment i kasniji scaling path.
- **Posljedice:** image mora biti non-root, bez secreta; DB mora ostati private; backup/restore i TLS su production gateovi.
- **Alternative:** manual host deployment bez containera nije standardni put.

### ADR-0006 — Versionirani Minimal API i ProblemDetails contract
- **Datum:** 2026-08-24
- **Status:** Accepted
- **Kontekst:** Budući PLUS 5 moduli trebaju zajednički HTTP trust boundary prije prvog business endpointa, bez vezanja na third-party validation/error framework.
- **Odluka:** Javni business API koristi ASP.NET Core Minimal API route group `/api/v1`, built-in .NET 10 validation i RFC `ProblemDetails` proširen stabilnim `code` i `traceId` poljima. Potencijalno velike liste počinju bounded page/pageSize contractom (default 25, maksimum 100).
- **Razlozi:** službeni framework primitives smanjuju dependency i maintenance rizik; stabilni machine code odvaja klijenta od teksta; URL versioning štiti buduću kompatibilnost; bounded pagination sprječava neograničene list queryje.
- **Posljedice:** budući endpointi moraju koristiti canonical route group, kontrolirani validation/error mapping i `PagedResponse<T>` gdje je lista potencijalno velika. Neočekivani 500 ne izlaže interne detalje. Cursor pagination ili druga breaking promjena zahtijeva eksplicitnu novu odluku.
- **Alternative:** custom error envelope i third-party validation/versioning paketi nisu uvedeni jer built-in .NET 10 mogućnosti pokrivaju trenutni scope.

### ADR-0007 — JSON stdout i vendor-neutral OpenTelemetry temelj
- **Datum:** 2026-08-24
- **Status:** Accepted
- **Kontekst:** Containerizirani API treba zajedničku korelaciju logova, HTTP odgovora, traceova i osnovnih metrika prije uvođenja business endpointa, ali produkcijski observability vendor i topology još nisu odabrani.
- **Odluka:** API zapisuje strukturirane JSON logove na stdout, koristi W3C trace ID kao javni correlation contract te OpenTelemetry ASP.NET Core/runtime instrumentaciju. OTLP export je opcionalan i isključen bez validiranog endpointa; collector ili vendor servis nije dio trenutnog Composea.
- **Razlozi:** stdout odgovara container runtimeu; W3C i OTLP su interoperabilni standardi; route-template logging i sanitizacija smanjuju privacy, secret i high-cardinality rizik; odgođeni backend izbor izbjegava preuranjeni operativni lock-in.
- **Posljedice:** novi backend request log/enrichment mora koristiti canonical trace ID, low-cardinality strukturirana polja i pravila iz `OBSERVABILITY.md`. Production endpoint mora koristiti HTTPS, a exporter credentials, retention, dashboardi i alerting zahtijevaju deployment/security odluku.
- **Alternative:** vendor-specific logging SDK, committed collector stack, raw request logging i puni URL/query tagovi nisu prihvaćeni u foundation fazi.

### ADR-0008 — Minimalni declarative frontend router i CSS token foundation
- **Datum:** 2026-08-24
- **Status:** Accepted
- **Kontekst:** Prije prvog feature ekrana učiteljska aplikacija treba stabilan responsive shell, URL navigation state, aktivne linkove, centralne design tokene i testabilan component boundary, bez uvođenja business sadržaja ili preuranjenog frontend framework modea.
- **Odluka:** React SPA koristi React Router 8 u declarative modu s centralnim route registryjem, nested `AppShell` outletom i client-side 404 stanjem. Vizualni foundation koristi CSS custom-property tokene i lokalni CSS bez UI frameworka. Component testovi koriste Vitest, jsdom i Testing Library.
- **Razlozi:** standardni browser history/link/active-state primitive smanjuje custom routing rizik; declarative mode pokriva trenutačni scope uz najmanju kompleksnost; CSS tokeni čuvaju vizualnu konzistentnost bez vendor lock-ina; Testing Library provjerava korisnički vidljiv i accessibility contract.
- **Posljedice:** glavni routeovi i labeli mijenjaju se centralno; feature stranice ostaju unutar zajedničkog shella; URL state se ne duplicira u storeu; data-router/framework mode, global state i UI library zahtijevaju stvarnu buduću potrebu i review.
- **Alternative:** vlastiti History API router, route-by-conditional-JSX, full React Router framework/data mode, global store i gotovi UI framework nisu uvedeni jer povećavaju rizik ili scope bez trenutačnog benefita.

### ADR-0009 — Teacher-only account scope i revocable secure cookie authentication
- **Datum:** 2026-08-24
- **Status:** Accepted
- **Kontekst:** ROADMAP 1.6 bio je blokiran jer dokumentacija nije definirala tko ima korisnički račun, kako Teacher dobiva account niti koji browser auth/session model koristi aplikacija.
- **Odluka:** U Phase 1.6 samo `Teacher` ima `UserAccount`. Teacher se javno samostalno registrira e-mailom i lozinkom te mora potvrditi e-mail prije punog pristupa. Student i Guardian nemaju login/account u ovoj fazi, a Administrator role se ne uvodi. Browser autentikacija koristi sigurni `HttpOnly`/`Secure` server-controlled cookie s revocable server-side session boundaryjem; bearer/JWT tokeni se ne spremaju u browser storage. API je deny-by-default i Teacher-owned resursi zahtijevaju server-side object ownership authorization.
- **Razlozi:** dokumentirani proizvod trenutno je Teacher application; uvođenje Administrator rolea ili Student/Guardian accounta stvorilo bi nedokumentirani scope. Revocable cookie session podržava siguran first-party web flow, password/session invalidation i horizontalno skaliranje bez izlaganja bearer credentials browser storageu.
- **Posljedice:** Phase 1.6 je READY; implementacija mora slijediti `AUTHENTICATION_REQUIREMENTS.md` i `AUTHENTICATION_ARCHITECTURE.md`. Password change/reset i deaktivacija opozivaju sve sesije; login/recovery imaju abuse protection; CSRF je obavezan za state-changing cookie-authenticated requestove. Budući Student/Guardian account, external login, MFA ili Administrator role zahtijevaju zasebnu business odluku i po potrebi novi ADR.
- **Alternative:** administrator-created Teacher accounti, invitation-only onboarding, Student/Guardian accounti u početnom scopeu i SPA JWT bearer tokeni u browser storageu nisu odabrani.

### ADR-0010 — Odvojeni Teacher Program i globalni grade/level/curriculum referentni korijeni
- **Datum:** 2026-08-25
- **Status:** Accepted
- **Kontekst:** Student, Group, Material i budući Knowledge Model trebaju stabilne pojmove Program, SchoolGrade, ProficiencyLevel i Curriculum, ali source specifikacije ih izričito koriste kao odvojene dimenzije i još ne definiraju njihove feature veze ni katalog sadržaj.
- **Odluka:** `Program` je Teacher-owned pedagoška ponuda s jedinstvenim nazivom unutar Teacher scopea. `SchoolGrade`, `ProficiencyLevel` i verzionirani `Curriculum` su zajednički referentni korijeni. Nijedan Program ne sadrži grade, level ili curriculum FK. Phase 2.1 ne seeda kataloge i ne uvodi curriculum ishode/hijerarhiju.
- **Razlozi:** model čuva zaključane glossary razlike, sprječava cross-Teacher IDOR granicu, ostaje u 3NF i ne zaključava nedokumentirane Student/Group/Material kardinalnosti ni hrvatski/CEFR katalog prije odobrenja sadržaja.
- **Posljedice:** buduće veze moraju referencirati zasebne entitete i poštovati Teacher ownership. Program lifecycle/management, reference-data provisioning i curriculum hijerarhija ostaju svojim dokumentacijskim/ROADMAP gateovima.
- **Alternative:** globalni shared Program, jedno polje `GradeLevel`, grade/level/curriculum stupci na Programu, hardkodirani enum/seed katalozi i preuranjeni CurriculumOutcome model nisu prihvaćeni.

### ADR-0011 — Teacher-owned Student profil, child Guardian kontakti i arhiviranje
- **Datum:** 2026-08-25
- **Status:** Accepted
- **Kontekst:** Ekrani 2.1, 2.2, 2.3 i 2.6 trebaju zajednički Student zapis, ali Group, communication, file storage i Knowledge Model još nisu u scopeu. Source zahtijeva obavezni razred, opcionalnu organizaciju nastave, tri statusa, više Guardian kontakata i sigurno ponašanje umjesto neposrednog fizičkog brisanja.
- **Odluka:** `Student` je Teacher-owned aggregate root bez accounta, s obaveznim `SchoolGrade`, opcionalnim paired `Program` + `DeliveryMode`, statusom `Active`/`OnHold`/`Inactive` i arhivskim UTC vremenom. Program veza koristi composite same-Teacher FK. `Guardian` je Student-owned child kontakt; Student ima nula ili više kontakata i najviše jednog primarnog. Product delete je arhiviranje, a fizičko brisanje/erasure nije uvedeno. Group-mode write ostaje zatvoren do atomarne `GroupMembership` invarijante u Phase 2.3.
- **Razlozi:** model čuva glossary razlike, minimizira PII, sprječava IDOR/cross-owner vezu na razini baze, ostaje u 3NF i ne izmišlja buduće account, group, messaging, knowledge ili file-storage contracte.
- **Posljedice:** budući Student API mora koristiti session Teacher ownership i ne smije prihvaćati client ownership autoritet. Uobičajeni list queryji isključuju arhivirane retke. Phase 2.3 mora atomarno jamčiti da `DeliveryMode.Group` ima valjano aktivno članstvo, a production delete zahtijeva retention/legal-erasure odluku.
- **Alternative:** Student kao `UserAccount`, hard delete iz feature flowa, Guardian account, globalno dijeljeni Guardian bez dokumentiranog identity mergea, implicitni DeliveryMode iz Group FK-a, ručno upisani progress/readiness i preuranjeni Group/Knowledge modeli nisu prihvaćeni.

### ADR-0012 — Vremenski GroupMembership, one-active-group i optimistic capacity concurrency
- **Datum:** 2026-08-25
- **Status:** Accepted
- **Kontekst:** Ekrani 2.7–2.9 trebaju Teacher-owned grupe, promjenjivi kapacitet, dodavanje/uklanjanje/transfer učenika i očuvanje povijesti, ali raspored i feature API/UI pripadaju kasnijim fazama. Baza mora spriječiti cross-Teacher članstvo i paralelno prekoračenje kapaciteta bez triggera ili denormaliziranog broja članova.
- **Odluka:** `Group` pripada Teacheru, njegovom Programu i SchoolGradeu, ima pozitivan capacity, tri statusa, arhiviranje i SQL `rowversion`. `GroupMembership` čuva UTC interval i dopušta najviše jedno aktivno članstvo po Studentu. Mirrored TeacherAccountId u junctionu koristi se samo za composite ownership FK-ove. Budući membership use case u jednoj transakciji ažurira Student Program/DeliveryMode, membership i Group redak; Group rowversion čuva capacity od concurrent lost updatea. Izlazak bez transfera zadržava Program i mijenja DeliveryMode u Individual.
- **Razlozi:** model čuva Program–DeliveryMode–Group razliku, povijest bez hard deletea, tenant sigurnost na DB razini i normalizirani canonical member count bez stored countera ili triggera. Rowversion odgovara stvarnom konkurentnom capacity write use caseu.
- **Posljedice:** feature write ne smije postojati bez transakcije, active-count provjere i concurrency conflict mappinga. Student može imati više povijesnih, ali samo jedno aktivno članstvo. Raspored i location nisu Group stupci. Promjena Group Programa s aktivnim članovima ostaje zaseban product gate.
- **Alternative:** GroupId izravno na Studentu bez povijesti, više aktivnih grupa po Studentu, cascade/hard delete, stored active-member counter, DB trigger, implicitni DeliveryMode, Group-owned kopije Student podataka i preuranjeni schedule model nisu prihvaćeni.

### ADR-0014 — DS-001 semantic defaults i canonical screen iznimke
- **Datum:** 2026-09-11
- **Status:** Accepted — vlasnik projekta izričito prihvatio pristup i obavezni regression gate faze 1.7.
- **Odluka:** DS-001 je osnova za semantičke tokene i nove komponente. Canonical screen PNG određuje layout i dopušta eksplicitno dokumentirane iznimke (uključujući plave glavne akcije). Prihvaćeni shell ostaje 204 px s postojećom mobilnom navigacijom. Postojeći ekrani prelaze na zajedničke tokene postupno, uz ponovni visual acceptance.
- **Posljedice:** postojeći `--color-*` i lokalni screen stilovi čine popis iznimaka u `DESIGN_SYSTEM_ALIGNMENT.md`; novi `--ds-*` defaulti ne prepisuju ih globalno. Shared StatusBadge prima presentation tone i domenski label; administrativni status ne postaje readiness. Danger, upozorenje, disabled stanje i autorizacija ostaju zasebne semantike.
- **Acceptance:** obavezni frontend test/lint/build, stvarni login i ekrani 3.1–3.5 na desktopu i mobitelu, canonical usporedba, novi dokazi i popis odstupanja. Odluka rješava pitanje 21, ali sama ne označava 1.7 DONE.
- **Alternativa:** globalni DS restyle svih dovršenih ekrana nije odabran.

### ADR-0013 — Versioned weekly series, materialized Session instances i explicit exceptions
- **Datum:** 2026-08-28
- **Status:** Accepted
- **Kontekst:** Group i Schedule specifikacije zahtijevaju jedan source of truth za redoviti raspored, konkretne kalendarske termine, jednokratne iznimke i promjenu buduće serije. Potrebni su DST-safe UTC termini, očuvana povijest i zaštita od overlap/duplicate raceova.
- **Odluka:** `RecurringSessionSeries` je verzionirana tjedna definicija. Group-kind serija predstavlja canonical `RegularGroupSchedule`; individualna recurrence koristi isti mehanizam. Konkretni `Session` retci se materijaliziraju s jedinstvenim series/occurrence ključem. Jedna iznimka mijenja samo Session; future change supersedea staru i stvara nasljednu seriju. Intervalni konflikti provjeravaju se u Serializable transakciji, dok rowversion štiti update i unique indeks generiranje.
- **Razlozi:** model nema dvije kopije grupnog rasporeda, čuva povijest i auditabilnu lineage, omogućuje calendar query bez računanja beskonačne recurrence te ispravno razdvaja lokalno recurrence pravilo od UTC instanci.
- **Posljedice:** feature use case mora imati bounded generation horizon, DST validation, context/ownership provjeru, atomic future-series zamjenu i kontrolirani concurrency/conflict rezultat. Migracija ne generira business podatke.
- **Alternative:** RRULE string/JSON kao core model, mutiranje stare serije, samo virtualni termini, beskonačna pre-generacija, brisanje otkazanih termina, lokalni datetime bez timezonea i client-side conflict autoritet nisu prihvaćeni.
