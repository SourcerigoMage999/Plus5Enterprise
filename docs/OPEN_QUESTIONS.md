# OPEN_QUESTIONS

## SEC-MAINT-001 — postojeći .NET transitive advisories

Tijekom Phase 7.5 restorea NuGet je prijavio postojeće advisoryje za transitive
`System.Security.Cryptography.Pkcs 10.0.11` i `System.Security.Cryptography.Xml 10.0.11`;
Phase 7.8 Docker restore dodatno ih je potvrdio te prijavio i transitive
`System.Security.Cryptography.Pkcs 9.0.11` u postojećem grafu. Phase 7.5/7.8 ne mijenjaju
dependency graph i ne uvode te pakete, pa upgrade nije dio feature scopea. Solution Architect
potvrdio je 2026-11-29 da nalaz ne blokira Phase 10.2 acceptance ni FINAL LOCK, uz
obavezan zaseban maintenance prije novog produkcijskog deploymenta.

**Status: OPEN — produkcijski deployment blokiran.** Standardni Docker restore/build
aktualne aplikacije završava s `NU1902`/`NU1903`. Zaseban maintenance utvrđuje patched
verzije paketa, reproducira restore, primjenjuje minimalni kompatibilni patch i potvrđuje
ciljane dependency/security provjere te Docker smoke. NuGet audit, `NU1902`/`NU1903`
i warnings-as-errors ostaju uključeni.

## Engineering maintenance — pre-existing Presentation contract boundary

Phase 7.9 targeted architecture provjera 2026-10-25 pokazala je da `Plus5.Api` assembly već
izravno referencira `Plus5.Domain.Evidence.EvidenceType` kroz raniji Phase 7.5
`PresentationEditorContracts` application DTO. Phase 7.9 ne uvodi taj type ni novi API →
Domain source dependency; njegov provider-neutralni Application → Infrastructure smjer je
ispravan. Prema `No opportunistic cleanup` pravilu contract boundary treba korigirati u
zasebnom maintenance radu, bez mijenjanja zaključanog 7.5 business ponašanja.

Ovo nisu pitanja koja AI smije sam riješiti pretpostavkom. Svako pitanje koje utječe na trajni business contract mora dobiti odluku prije odgovarajuće implementacijske faze.

## Blocking

1. ~~Koji je službeni tehnološki stack i ciljane verzije?~~ **RIJEŠENO 2026-08-23:** React + TypeScript + Vite frontend; C# + ASP.NET Core/.NET 10 backend; SQL Server + EF Core; Docker. Vidi `ARCHITECTURE_BASELINE.md` i ADR-0001–0005.
2. ~~Koji je detaljni authentication model, vrste korisnika i permissions model?~~ **RIJEŠENO 2026-08-24:** samo Teacher ima account u Phase 1.6; javna Teacher registracija s potvrdom e-maila; Student/Guardian bez accounta u ovoj fazi; nema Administrator rolea; revocable secure cookie auth i deny-by-default ownership authorization. Vidi `AUTHENTICATION_REQUIREMENTS.md`, `AUTHENTICATION_ARCHITECTURE.md` i ADR-0009.
3. ~~`4.1 Biblioteka materijala.docx` je 0 B.~~ **RIJEŠENO 2026-09-01:** novi teacher source detaljno opisuje 4.1 kroz `source_specs/4.1_Biblioteka_materijala.md`.
4. ~~Koji je točan algoritam readiness procjene iz Evidence Eventa (weighting, decay, broj
   dokaza, confidence, thresholds)?~~ **RIJEŠENO 2026-09-25:** `PerformanceScore 0..1`,
   metadata weight katalog, 90-dnevni decay, effective-chain resolution, confidence/readiness
   pragovi, 70% hierarchy coverage, rebuildable projections i daily refresh zaključani su u
   `MASTERY_READINESS.md` i ADR-0022. Automatsko mapiranje u školsku ocjenu odbijeno je.
5. ~~Kako se modeliraju redoviti termini grupe naspram konkretnih instanci termina i promjena serije?~~ **RIJEŠENO 2026-08-28:** versioned weekly `RecurringSessionSeries`, materialized `Session`, one-occurrence exception i successor-series contract zaključani su u `SCHEDULING_FOUNDATION.md` i ADR-0013.
6. ~~Koja je politika pohrane datoteka/materijala, maksimalne veličine i podržani formati?~~
   **RIJEŠENO 2026-09-29 — Phase 6.1, ADR-0023:** private S3-compatible object storage s
   početnim Cloudflare R2 providerom, bez binaryja u SQL/API disku; PDF/DOCX/PPTX/MP4/ZIP
   limiti, signature/structure validation, ZIP zaštita, quarantine i obavezni fail-closed scan
   zaključani su u `MATERIAL_FOUNDATION.md`.
7. **RIJEŠENO 2026-10-30 — Materials/Presentation/Lesson Builder, ADR-0023/0027/0029:** analiza
   Materiala dopuštena je samo nakon `Clean` scana. Phase 7.9 Presentation AI provider,
   EU/privacy, bounded prompt/data, structured suggestion, Teacher confirmation, provenance,
   failure fallback i default-disabled/no-charge contract zaključani su u
   `PRESENTATION_AI_ASSISTANCE.md`. Phase 9.2 zasebno zaključava Student/Group minimization,
   pseudonimizaciju, bounded learning context, explainability, confirmation, moderation,
   retention, audit, local Teacher-only opt-in preference learning i no-charge/default-off
   granicu u `LESSON_BUILDER_AI.md`.
8. **RIJEŠENO 2026-10-30 — Phase 5.2/5.3/9.3, ADR-0019/0020/0030:** `KnowledgeModel` i
   `KnowledgeComponent` lifecycle, version boundary, Area/tree struktura, lineage i
   CurriculumOutcome M:N zaključani su u `KNOWLEDGE_COMPONENT_MODEL.md`. Student-specific
   Evidence provenance, idempotentni emission, leaf targeti i append-only
   Observation/Correction/Invalidation lifecycle zaključani su u `EVIDENCE_EVENT.md`, a potpuni
   immutable metadata snapshot i bounded katalozi u `EVIDENCE_METADATA.md`.
   Phase 9.1 zaključava da `KnowledgeBlock` nije KnowledgeComponent, ActivityTemplate ni
   LessonActivity te da ne mapira KC automatski. Phase 9.3 zaključava versioned System roster
   KB-001–KB-025, source-maturity statuse, typed deterministic applicability,
   sequence/composition i exact-version reference u `KNOWLEDGE_BLOCK_CATALOG.md`.
9. Koji je finalni participant/permission/retention/delivery contract za Poruke i privitke?
10. Koje su finalne metric definitions, privacy, export/PDF i immutable `ReportSnapshot` politike za Izvještaje?
11. Je li Finance samo interna evidencija ili uključuje payment processing, račune, fiskalizaciju ili porezne obveze; koji su currency/precision contracti?
12. Koji je notification event/delivery/retention contract i koji kanali postoje izvan web centra?
13. Audit postavki 12.1–12.7: potvrditi da svaka poslovna odluka ima jedan source of truth.
14. Završni functional audit i MVP rez: označiti featuree kao MVP / nakon MVP-a / kasnije.
15. **P-01 Student/Guardian i maloljetnici:** tko daje privolu, upravlja računom, vidi
    napredak, odobrava rezervaciju/otkazivanje i smije kupiti uslugu za maloljetnika?
16. **BR-ST-01 Student–Teacher odnos:** kako nastaje i prestaje, dopušta li više Teachera,
    koji se podaci dijele te kako rade referral, block i povlačenje pristupa?
17. **BR-PAY-01 commercial/payment:** subscription, credits/paketi sati, provizija,
    payment provider, refund, otkazivanje/no-show, failed payment, obnova, grace period,
    račun/billing dokument i porezna/fiskalna granica.
18. **BR-MSG-01 cross-role komunikacija:** tko kome smije pisati, Guardian vidljivost,
    block/report, moderiranje, kontaktni podaci, privitci i životni vijek razgovora?
19. **BR-ACC-01 Student account lifecycle:** registracija/verifikacija/recovery,
    dobna granica, deaktivacija, brisanje, retention, anonimizacija i Guardian control?
20. **BR-TM-01/02 Teacher marketplace:** postoje li recenzije/reputation te što znači
    verificirani Teacher, tko verificira i koji dokaz/status lifecycle vrijedi?
21. **RIJEŠENO 2026-09-11 — ADR-0014:** vlasnik prihvatio DS-001 kao osnovu uz
    canonical screen iznimke i očuvanje 204 px shella. Semantičko proširenje i postupna
    primjena zamjenjuju globalni restyle. [DESIGN_SYSTEM_ALIGNMENT.md](DESIGN_SYSTEM_ALIGNMENT.md)
    definira mapping i obavezni regression gate; 1.7 završava tek nakon izvršenih provjera.
22. ~~Koji su privacy, audit i model-improvement contracti za Lesson Builder tvrdnju da AI
    pamti Teacherove prihvaćene, uređene i odbijene prijedloge?~~ **RIJEŠENO 2026-10-30 —
    Phase 9.2, ADR-0029:** bilježe se samo lokalni Teacher-style preference signali,
    defaultno isključeni, opt-in/resettable i bez Student-specific memoryja, provider
    fine-tuninga ili training feedbacka. Detalji: `LESSON_BUILDER_AI.md`.

## Preostali feature/domain gateovi prije kasnijih modula

- prije Program management UI/API-ja zaključati rename/status/archive/delete lifecycle i permissions
- prije prvog unosa stvarnih referentnih podataka odobriti SchoolGrade, ProficiencyLevel framework i Curriculum katalog/import source
- **RIJEŠENO 2026-09-16 — Phase 5.1, ADR-0018:** `CurriculumOutcome` je globalni
  version-bound adjacency tree bez hardkodirane dubine/tipa; službeni code je nullable i traži
  provenance, Curriculum verzija je temporalna granica, lineage ostaje unutar istog
  `Curriculum.Code` uz različit `Version`, a budući Knowledge odnos je eksplicitni M:N mapping.
  Phase 5.1 nema production katalog/import. Detalji: `CURRICULUM_HIERARCHY.md`.

- **RIJEŠENO 2026-09-29 — Phase 6.1, ADR-0023:** Materials storage, format/size/upload
  security, ownership/sharing, versioning i AI-confirmation contract. Upload orchestration/UI,
  mapping i operational provider deployment ostaju scope svojih kasnijih faza, ne otvorene
  business odluke.
- **RIJEŠENO 2026-10-30 — Phase 9.1, ADR-0028:** formalni Lesson Plan,
  ActivityTemplate i LessonActivity lifecycle/versioning, participant/Session ownership,
  concurrency, exact Material/Task reference i Attempt/Evidence granice zaključani su u
  `LESSON_BUILDER_DOMAIN.md`. **Phase 9.2 / ADR-0029** dodatno zaključava AI/privacy,
  explainability, confirmation, retention, audit i Teacher preference granice u
  `LESSON_BUILDER_AI.md`. **Phase 9.3 / ADR-0030** zaključava versioned Knowledge Block
  katalog, source-maturity publish granicu i deterministic applicability pravila u
  `KNOWLEDGE_BLOCK_CATALOG.md`.
- **RIJEŠENO 2026-11-01 — Phase 9.5, ADR-0031:** default-disabled AI koristi no-cost
  `SYSTEM_BASELINE_V1`, target duration snapshot, atomic Apply i šest-area balance bez scorea
  ili predikcije. **Phase 9.6** sada računa Material relevance samo iz exact KC overlapa,
  veže immutable exact current Active/Clean MaterialVersion i ostavlja historical verziju
  pinned bez auto-upgradea. Detalji: `LESSON_BUILDER_TIMELINE_BALANCE.md` i
  `LESSON_PLAN_EDITOR_MATERIAL_ATTACHMENTS.md`.
- **RIJEŠENO 2026-11-07 — Phase 9.8, ADR-0032:** Lesson Activity detail/edit, deep duplicate,
  Draft-only delete, atomic contiguous reorder i activity KC subset koriste parent
  rowversion. AI regeneration ostaje defaultno isključen suggestion workflow, mijenja samo
  šest dopuštenih tekst/work-mode polja, nikad ne prima Notes i nema PLUS 5 naplatu.
  Detalji: `LESSON_ACTIVITY_DETAIL_EDITING_AI.md`.
- **RIJEŠENO 2026-11-15 — Phase 10.1, ADR-0033:** LessonSession persistence, exact Ready
  version anchoring, atomic start, multi-active uniqueness, committed-save idempotency,
  revision concurrency i recovery zaključani su u `LESSON_SESSION_RUNTIME.md`. Activity/
  Attempt runtime ostaje Phase 10.2; Completed void, Evidence finalization/invalidation i
  closure audit ostaju otvoreni Phase 10.5/11 gate.
- **RIJEŠENO 2026-11-19 — Phase 10.2, ADR-0034:** Teacher-mediated teacher-led universal
  activity runtime, single-choice v1 renderer, participant snapshot, kontrolirani activity
  lifecycle, append-only material usage, immutable idempotent Attempt i zabrana automatskog
  Evidence emissiona zaključani su u `UNIVERSAL_ACTIVITY_RUNTIME.md`. Self-paced i udaljeni
  Student kanal ostaju za zasebnu buduću odluku. Teacher-assessed Evidence, closure i
  finalization ostaju Phase 10.5/11.
- **RIJEŠENO 2026-11-29 — Phase 10.3, ADR-0035:** SA je odobrio opseg prikaza, povijest
  ispravaka, Deferred vidljivost, pravila signala i ovlasti. Canonical
  `LIVE_STUDENT_DIAGNOSTIC.md` uključuje provjeru izvornog DOCX-a i PNG-a 6.3.
  Dokumentacijski gate je prošao uz TECH-10.3-01 i TECH-10.3-02. Bilješke, follow-up,
  hintovi i mjerenje vremena ostaju za zasebne contracte.
- **RIJEŠENO 2026-12-11 — Phase 10.4, ADR-0036:** SA-10.4-01–05 odobravaju exact Ready
  baseline i odvojene vremenske mjere, zaseban `Partial`, operativnu točnost s Deferred
  redakcijom, grupne rezultate iz participant snapshota i exact-version povijest
  materijala. [Canonical contract](LIVE_LESSON_SUMMARY.md) bilježi v1 granicu izvora 6.4.
  Za postojeće `Partial` i `Skipped` akcije vrijedi obvezan razlog iz Phase 10.2.
  Dokumentacijski gate prošao je 2026-12-11. Implementacija je odobrena.
- **RIJEŠENO 2026-12-13 — Phase 10.5, ADR-0037:** SA-10.5-01–05 određuju potvrdu
  završetka i status cilja, idempotentni atomski završetak s kalendarskim `Held`,
  eksplicitnu kvalifikaciju Evidencea uz Deferred redakciju, auditirani void uz
  očuvan `Held` te bilješke, prijedlog zadaće i follow-up u v1. [Canonical contract](LESSON_CLOSURE.md).
  Phase 11 preuzima povijesni prikaz, Phase 12 dodjelu zadaće. Prekid aktivnog sata
  i samostalna procjena učitelja ostaju za buduće contracte.
- **RIJEŠEN TEHNIČKI GATE — Phase 10.5:** SA je 2026-12-13 prihvatio dokumentaciju
  i odobrio TECH-10.5-01–03. Prijavljeni SQL dokazi pokrivaju standalone i
  caller-owned transakcije, zajednički Evidence i Mastery/Readiness commit ili
  rollback, invalidaciju, testni replay i konkurentnost. SA je prihvatio
  [dokaze](summaries/PHASE_10.5_EVIDENCE_TRANSACTION_GATE_SUMMARY.md) i odobrio punu implementaciju.
- Povijest sati: [Phase 11 dokumentacijski gate](#phase-11--povijest-sati-sa-documentation-gate).
- Domaće zadaće: [Phase 12.2 — SA pregled G1–G7](#phase-122--homework-assignment-creation--editing).
- Poruke: participants, permissions, private broadcast replies, attachments, retention i delivery
- Izvještaji: metric definitions, insufficient-data behavior, privacy, export i Report Snapshot
- Financije: internal ledger naspram invoice/payment/tax/fiscalization boundary
- Postavke: 12.1–12.7 single-source-of-truth audit
- Obavijesti: event/read-resolved/delivery/retention contract
- Profil/Auth: zaključani Phase 1.6 contract ima prednost; novi account tipovi i MFA zahtijevaju novu odluku

Detaljni screen/lifecycle source sada postoji za 4.1, 4.4–4.5, 5.1–5.6, 6.1–6.5, 7.1–7.2, 8.1–8.3, 9.1–9.2, 10.1–10.9, 11.x, 12.x, 13.1 i 14.x. Screen dokumentacija zato više nije blocker; gore navedeni business/technical contracti jesu.

## Phase 11 — Povijest sati SA documentation gate

**Status: RIJEŠENO 2026-12-14 — SA-11-01–05 odobreni.**
[Canonical contract](SESSION_HISTORY.md) i [ADR-0038](DECISION_LOG.md#adr-0038--read-only-session-history-and-historical-provenance)
bilježe odobreni v1. Nakon FINAL LOCK-a 11.1, SA je 2026-12-14 odobrio implementaciju 11.2.

| ID | Područje | Odobrena odluka |
| --- | --- | --- |
| SA-11-01 | Vidljivost poništenih sati i njihovi rezultati | `Completed` i označeni `Voided` redovi u istom popisu uz filter statusa. Izvorni datum i audit ostaju dostupni. `Voided` se izostavlja iz operativnih metrika, uz eventualni izvorni rezultat samo u audit detalju pod Deferred zaštitom. |
| SA-11-02 | Početni opseg pretrage, filtara i desnih panela u 7.1 | Pretraga i filtri koriste stvarne povijesne reference i spremljene zastavice prisutnosti, kronološki poredak i keyset. Brzi pregled koristi valjane sate u istom kontekstu. Prosječna točnost kroz sate, najčešće teme i izvedeni uvidi čekaju zasebnu definiciju. |
| SA-11-03 | Prije/nakon stanje znanja iz 7.2 DOCX-a | V1 prikazuje exact KC/Evidence lineage, odluku pri završetku i trenutačnu valjanost. Povijesni Mastery prije/nakon označen je kao nedostupan do point-in-time contracta. |
| SA-11-04 | Ulazi u povijest, susjedi i handoff | Ulazi iz Ploče, 2.2 i potvrđenog 6.5 zadržavaju autorizirani kontekst. Susjedi koriste iste filtre i poredak. 5.1 je navigacija bez automatskog prijenosa privatnog konteksta. |
| SA-11-05 | Povijesne oznake, razdoblje i učenički opseg | Exact Ready naslov je označeni fallback. Povijesni identitet veže se na postojeće reference, a nepoznata metadata ostaje nedostupna. Učenički filter grupnog sata koristi izvornog sudionika i njegovu dopuštenu točnost. TECH-11-01 zaključava zonu i DST provjeru. |

## Phase 12.1 — Pregled domaćih zadaća

**RESOLVED — SA-12-01–07** prema [contractu](HOMEWORK_OVERVIEW.md) i ADR-0039.

| ID | Status | Odluka |
| --- | --- | --- |
| SA-12-01 | RESOLVED | Minimalna perzistencija dodjele, primatelja i predaje. Samo pregled. |
| SA-12-02 | RESOLVED | Fiksni primatelji, podskup grupe, izolacija po učitelju i individualni filtar. |
| SA-12-03 | RESOLVED | Eksplicitni izvor, povijesni sudionici, oznaka poništenja i točne verzije. |
| SA-12-04 | RESOLVED | Četiri lifecycle stanja i šest preklapajućih redova prema contractu. |
| SA-12-05 | RESOLVED | Opcionalni UTC rok, Europe/Zagreb, 168 sati i odvojeni brojači radova i dodjela. |
| SA-12-06 | RESOLVED | Naslov, primatelj, grupa, rok, razdoblje, izvor, dva sortiranja i keyset. |
| SA-12-07 | RESOLVED | Buduća učiteljska evidencija primitka. Bez automatskog Evidencea ili podsjetnika. |

### Odgođeni write contracti

- 12.2 — [G1–G7 riješeni](#phase-122--homework-assignment-creation--editing). **FINAL LOCKED — SA odobreno 2026-12-30.**
- 12.3 — [Dokumentacijski gate otvoren](#phase-123--homework-submission-review--grading) 2026-12-30. Digitalni pristup, Evidence i obavijesti zahtijevaju posebna odobrenja.

## Phase 12.2 — Homework Assignment Creation & Editing

**RESOLVED — G1–G7 / SA APPROVED.** [Ugovor 8.2](HOMEWORK_ASSIGNMENT_EDITING.md) i
[ADR-0040](DECISION_LOG.md#adr-0040--homework-assignment-creation-and-editing) bilježe odluke.
SA je 2026-12-29 potvrdio konzistentnost i odobrio implementaciju 12.2. Završnim pregledom 2026-12-30 prihvatio je G1–G7 i ADR-0040. **FINAL LOCKED.**

| ID | Status | SA odluka |
| --- | --- | --- |
| G1 | RESOLVED | Nacrt može imati samo naslov. Isti ID i nova revizija za uređivanje. Kopija iz svakog autoriziranog stanja ili promjena spremljene grupe/izvora traži novi ID. |
| G2 | RESOLVED | Pregled s revizijom i serverskom potvrdom. Jedna transakcija za aktivaciju i N identiteta predaje, uključujući izravnu dodjelu bez zasebnog spremanja. |
| G3 | RESOLVED | Pojedinac ili eksplicitni odabir unutar jedne grupe. Promjena članstva prije potvrde zahtijeva ponovni pregled. Primatelji ostaju fiksni nakon aktivacije. |
| G4 | RESOLVED | Offline upute bez obveznog KC-a, vlastiti materijali ili autorizirane vlastite kopije, točne verzije i zaključani KC zadataka. Bez izravne uporabe dijeljenog sadržaja i novog editora. |
| G5 | RESOLVED | Održani sat može biti izvor i bez prijedloga. Samo izričito preuzimanje teksta. Poništenje blokira aktivaciju vezanog nacrta i čuva već aktiviranu dodjelu. |
| G6 | RESOLVED | Zagreb i UTC, opcionalni rok. Aktivacija zaključava sadržaj i primatelje. Izmjena aktivnog roka zahtijeva razlog i audit uz očuvanu povijesnu pravodobnost. |
| G7 | RESOLVED | Teacher, CSRF, vlasništvo, OperationId i ExpectedRevision. Sigurno ponavljanje uz ponovnu autorizaciju, konflikt 409 i čuvanje potvrda barem 90 dana. |

## Operativne odluke prije produkcijskog releasea

- odabrati produkcijski SMTP provider, verificiranu sender domenu/adresu, SPF/DKIM/DMARC postavke i secret provisioning; Phase 1.6 zadržava provider-neutralni TLS SMTP adapter i lokalni capture contract
- zaključati Student/Guardian retention, pravni zahtjev za erasure te anonimizaciju povezanih povijesnih zapisa prije production delete funkcije

## Odgođene Student odluke

- odobriti kontrolirani Gender katalog ili potvrditi trajni free-text contract prije nego se taj podatak koristi za filtere, izvještaje ili automatizaciju
- ~~Group faza mora zaključati vremensku valjanost i kardinalnost `GroupMembershipa` te atomarno provoditi pravilo da `DeliveryMode.Group` ima aktivno članstvo.~~ **RIJEŠENO 2026-08-25:** vremenski interval, najviše jedno aktivno članstvo, same-Teacher composite FK i transakcijski Student/Group rowversion contract zaključani su u `GROUP_FOUNDATION.md` i ADR-0012.
- fotografija učenika ostaje blokirana općom file-storage politikom i ne sprema se kao URL/path pretpostavka u Student foundationu
- novi student-facing source ne mijenja Teacher-only Phase 1.6: prije Student logina
  riješiti pitanja 15–20, prijetnje cross-role IDOR-a, consent i guardian access/revocation

## Odgođene Group odluke

- **RIJEŠENO — Phase 3.6, ADR-0015:** prazna Active grupa je legitimna, raspored je
  opcionalan, završni datum nije obavezan. Početni Session horizont je 12 tjedana;
  grupa/članstva/raspored spremaju se atomski, konflikt blokira write. Automatska
  deaktivacija prema broju učenika je rejected behavior, ne odgođeni feature.
- **RIJEŠENO — Phase 3.7, ADR-0016:** promjena Group Programa dopuštena je samo bez
  aktivnih članstava. Uz aktivne članove backend odbija promjenu; masovna promjena Student
  Programa i automatski završetak članstava rejected su ponašanja.
- minimalni broj učenika nije potreban za 3.6; ne uvodi se MinimumStudents. Draft lifecycle
  i pravo brisanje ostaju nedefinirani; foundation koristi capacity i arhiviranje.

## Odgođene Schedule odluke

- **RIJEŠENO — Phase placement, ADR-0017:** početni materialization horizon ostaje 12
  tjedana; rolling održavanje budućeg prozora obavezna je Phase 4.6 prije Phase 5, bez UI-ja.
  Replenishment mora biti idempotentan, bounded, multi-instance safe, poštovati postojeće
  occurrence odluke, lineage, DST i konflikte te imati stvarne SQL concurrency testove.
- **RIJEŠENO — Phase 4.6, ADR-0017:** vlasnik je `Plus5.Api` `BackgroundService`; radi
  startup catch-up i zatim svakih 6 sati. SQL-backed expiring lease daje multi-instance
  sigurnost. Conflict/DST preskače samo occurrence i ostavlja durable issue; business retry je
  sljedeći scheduled run, a tranzijentni infrastrukturni retry ima najviše tri pokušaja.
  Detalji su zaključani u `RECURRENCE_MATERIALIZATION.md`.
- definirati smije li Teacher svjesno overrideati conflict upozorenje i pod kojim audit pravilima
- arbitrary recurrence/overnight, shared room permissions, reminders i notification delivery ostaju zasebni gateovi

## Pravilo

Kada se pitanje riješi, odluka se prebacuje u odgovarajući source-of-truth dokument i po potrebi u `DECISION_LOG.md`; ovo pitanje se označava riješenim.

## Phase 12.3 — Homework Submission, Review & Grading

**DOCUMENTATION GATE OPEN — SA 2026-12-30.** Implementacija čeka odobrenje zasebnog ugovora. [12.2](HOMEWORK_ASSIGNMENT_EDITING.md) daje identitet predaje po primatelju. Sam identitet ne potvrđuje primitak rada.

| Područje | Otvoreno za SA odluku |
| --- | --- |
| Primitak | Kako učitelj evidentira rad bez učeničkog računa, vrijeme primitka i tada važeći rok? |
| Verzije | Kako povezati ponovnu predaju s prethodnom verzijom i zahtjevom za doradu? |
| Statusi | Koji su dopušteni prijelazi pojedine predaje i kako na njih djeluju zatvaranje i otkazivanje zadaće? |
| Porijeklo | Kako razlikovati digitalni Attempt od rada u bilježnici ili izvan aplikacije? |
| Pregled | Kako učitelj potvrđuje pregled i ocjenu te kada Deferred feedback postaje vidljiv? |
| Ispravci | Kako poništiti pogrešan zapis i sačuvati izvornu vrijednost, razlog, autora i slijed ispravaka? |
| Evidence i Mastery | Koja se opažanja mogu koristiti i kako spriječiti dvostruki učinak nakon ispravka? |
