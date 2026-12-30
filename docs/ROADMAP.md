# ROADMAP

## Kako čitati ovaj ROADMAP

ROADMAP je **izvršni redoslijed razvoja**, a ne samo popis featurea. Svaka podfaza završava zasebnim summaryjem. Statusi: `TODO`, `READY`, `BLOCKED`, `DONE`.

---

# PHASE 0 — Documentation & Architecture Lock

## 0.1 Normalize source documentation — READY
**Cilj:** pretvoriti postojeće specifikacije u AI-čitljiv source-of-truth paket i evidentirati rupe.

**Scope:** dokumentacijski indeks, screen status, open questions, pravila i summary format.

**Acceptance:** svi postojeći čitljivi DOCX-ovi imaju Markdown snapshot; prazni/oštećeni izvori su označeni; nijedan nedokumentirani ekran nije proglašen spremnim.

## 0.2 Product/domain glossary — DONE
**Cilj:** zaključati značenje ključnih pojmova: Teacher, Student, Guardian, Group, Program, Grade/Level, Session, Material, Activity, Knowledge Component, Evidence Event, Readiness itd.

**Acceptance:** jedan canonical naziv i definicija po pojmu; uklonjene kontradikcije među specifikacijama.

**Dovršeno 2026-08-23:** canonical nazivi, hrvatski/UI nazivi, definicije i zaključane terminološke razlike zapisani su u `DOMAIN_GLOSSARY.md`. Nedokumentirane kardinalnosti, permissions i algoritmi ostavljeni su svojim ROADMAP gateovima.

## 0.3 Technology architecture decision — DONE
**Preduvjet:** **ZADOVOLJEN 2026-08-23** — vlasnik projekta zaključao React + TypeScript frontend, C# / ASP.NET Core .NET backend, SQL Server persistence i Docker baseline.

**Deliverable:** ažuriran `ARCHITECTURE_BASELINE.md`, obavezni engineering standardi + ADR zapisi u `DECISION_LOG.md`.

**Mora zaključati:** backend, frontend, DB, API, testing, Docker/deployment baseline, configuration/secrets i security baseline. Detaljni business auth contract i file policy ostaju eksplicitni gateovi za njihove ROADMAP faze, bez blokiranja bootstrap arhitekture.

**Dovršeno 2026-08-23:** baseline je zaključan u `ARCHITECTURE_BASELINE.md`, obavezni standardi u zasebnim engineering dokumentima, a trajne odluke u ADR-0001–ADR-0005. U fazi 0.3 validirana je njihova međusobna usklađenost i lokalna dostupnost .NET 10, Node/npm i Docker toolchaina.

## 0.4 Repository/bootstrap — DONE
**Cilj:** stvoriti minimalan buildable/testable repo prema zaključanoj arhitekturi.

**Out of scope:** feature business logika.

**Acceptance:** clean checkout → build + test prolaze; osnovni README/dev setup postoji.

**Dovršeno 2026-08-23:** dodani su .NET 10 modularni backend, React + TypeScript + Vite frontend, architecture testovi, reproducibilni dependency/toolchain lockovi, non-root Docker imageovi, lokalni Compose i root development README. Release buildovi, testovi, health smoke testovi, dependency auditi i stvarni container build/runtime provjere prolaze.

---

# PHASE 1 — Cross-cutting Application Foundation

## 1.1 Configuration, environments & secrets — DONE
**Dovršeno 2026-08-23:** zaključan je environment/configuration contract za Development, Staging i Production; API koristi strongly typed startup validation za javni frontend origin, eksplicitni host allowlist i odbija nepodržane environmente, frontend ima centralni validirani public-config boundary bez secreta, a Development/Compose primjeri i user-secrets pravila dokumentirani su u `CONFIGURATION.md`. Backend/frontend testovi, buildovi, auditi i Docker runtime smoke test prolaze.

## 1.2 Database/persistence foundation — DONE
**Dovršeno 2026-08-24:** uvedeni su SQL Server 2025 i EF Core 10 persistence temelj, prazna početna migracija bez business sheme, odvojeni bootstrap/migration/runtime identiteti, non-root one-shot migration image, kontrolirani Compose dependency redoslijed i database-aware readiness. Release buildovi, 33 backend/frontend testa, format/lint/typecheck, clean i ponovljeni migration apply, migration history, least-privilege ovlasti, persistent-volume restart, health endpointi i non-root runtime provjere prolaze.
## 1.3 API conventions, validation & error contract — DONE
**Dovršeno 2026-08-24:** zaključani su `/api/v1` Minimal API route group, built-in .NET 10 server validation, sigurni RFC `ProblemDetails` odgovori sa stabilnim `code` i `traceId` poljima, globalni exception boundary bez curenja internih detalja te bounded pagination contract. Release build, 36 backend i 4 frontend testa, format/lint/typecheck, dependency auditi i izolirani Docker runtime contract test prolaze.
## 1.4 Logging/telemetry foundation — DONE
**Dovršeno 2026-08-24:** API zapisuje strukturirane JSON stdout logove, vraća i propagira W3C `X-Trace-Id`, bilježi sigurne route-template completion događaje te registrira OpenTelemetry ASP.NET Core traces/metrics i runtime metrike s opcionalnim validiranim OTLP exportom. Osjetljivi URL/query/user-agent tagovi uklanjaju se prije exporta, live health buka je potisnuta, a buildovi, 54 backend i 4 frontend testa, auditi i izolirani Docker runtime/log contract prolaze.
## 1.5 Frontend app shell, routing & design tokens — DONE
**Dovršeno 2026-08-24:** uvedeni su responsive učiteljski app shell, centralni registry svih 11 dokumentiranih glavnih ruta, aktivna SPA navigacija, eksplicitni 404, skip-link/landmark/focus accessibility temelj i centralni CSS design tokeni. Svi moduli ostaju jasno označeni neutralni placeholderi bez fake podataka, autha ili feature logike. Vitest + Testing Library component-test temelj, 9 frontend i 54 backend testa, lint/typecheck/build, dependency auditi, browser desktop/mobile review te non-root frontend Docker runtime prolaze.
## 1.6 Authentication & authorization — DONE
**Preduvjet:** **ZADOVOLJEN 2026-08-24** — business auth contract zaključan je u `AUTHENTICATION_REQUIREMENTS.md`, a tehnički baseline u `AUTHENTICATION_ARCHITECTURE.md`.

**Cilj:** implementirati samo Teacher account/authentication/authorization foundation bez uvođenja budućih korisničkih uloga ili modula.

**Scope:** javna Teacher registracija, potvrda e-maila, login e-mailom i lozinkom, sigurna revocable cookie sesija, logout, forgot/reset/change password, session invalidation, deny-by-default API authorization, Teacher ownership boundary, rate limiting i obavezna frontend auth stanja.

**Out of scope:** Student/Guardian/Admin accounti, admin-created ili invitation onboarding, JWT bearer auth u browser storageu, social login, MFA, Remember me i permissions budućih modula.

**Acceptance:** svi kriteriji iz `AUTHENTICATION_REQUIREMENTS.md` i test obligations iz `AUTHENTICATION_ARCHITECTURE.md` prolaze; protected API je zatvoren po defaultu; auth secrets se ne logiraju niti spremaju u browser storage; phase summary je obavezan.

**Dovršeno 2026-08-24:** implementiran je isključivo Teacher account lifecycle: javna registracija, obavezna potvrda e-maila, login/logout, forgot/reset/change password, revocable server-side cookie sesije, CSRF, rate limiting i deny-by-default authorization. Dodani su potpuni auth UI flowovi bez browser token storagea, SQL migracije za identity/session/token podatke i trajni shared Data Protection key ring koji izvan Developmenta zahtijeva zaštitu certifikatom. Release build, 86 backend i 13 frontend testova, format/lint/typecheck, dependency auditi, EF migration provjere, desktop/mobile browser review te čisti non-root Docker runtime prolaze.

## 1.7 DS-001 token and component alignment audit — DONE

Usporediti `source_specs/DESIGN_SYSTEM_DS001.md`, UI kit, postojeće tokene i dovršene
canonical PNG acceptance dokaze. Zaključati semantički token mapping, primary/secondary/
danger pravila, status komponentu i regression postupak. Ne provoditi masovni restyle bez
desktop/mobile ponovne provjere. Ovaj audit je preduvjet sljedećeg novog business UI ekrana.

**Audit 2026-09-11:** uspoređeni su UI kit, canonical Grupe PNG, prihvaćene desktop/mobile
snimke i postojeći CSS. Nalazi, predloženi token mapping, status/action contract i regression
postupak zapisani su u [DESIGN_SYSTEM_ALIGNMENT.md](DESIGN_SYSTEM_ALIGNMENT.md).
**Odluka 2026-09-11 — ADR-0014:** vlasnik prihvatio semantičko proširenje uz canonical
screen iznimke i 204 px shell. Pitanje 21 je riješeno. DS tokeni, opt-in stilovi i zajednička
status komponenta su implementirani; završni status ovisi o obaveznom regression gateu.
**Dovršeno 2026-09-11:** DS tokeni i opt-in action/card/status stilovi, zajednički
StatusBadge i canonical iznimke su implementirani. Ispravljen mobilni overflow popisa
učenika. 29 frontend testova, lint/typecheck/build, Docker runtime i 25 desktop/mobile
snimki prolaze. [Visual gate](visual-acceptance/phase-1.7/README.md): canonical comparison,
desktop comparison i mobile adaptation PASS uz zapisane iznimke. Phase 3.6 nije započeta.

---

# PHASE 2 — Core Teaching Domain

## 2.1 Program, grade/level and curriculum foundation — DONE
**Cilj:** definirati osnovne entitete koje kasnije koriste učenici, grupe, materijali i Knowledge Model.

**Scope:** Teacher-owned `Program` te odvojeni globalni `SchoolGrade`, `ProficiencyLevel` i verzionirani `Curriculum` referentni korijeni, domenske invariante, 3NF persistence i migracija.

**Out of scope:** Program CRUD/UI/lifecycle, seed/import katalozi, Student/Group/Material veze, CurriculumOutcome hijerarhija, Knowledge Model i readiness/evidence logika.

**Acceptance:** canonical razlike iz glossaryja ostaju očuvane; ownership, unique i check constrainti postoje u bazi; clean/idempotent migration i regression suite prolaze; contract i odgođene odluke su dokumentirani.

**Dovršeno 2026-08-25:** zaključan je `CORE_TEACHING_FOUNDATION.md` i ADR-0010. Dodani su odvojeni `Program`, `SchoolGrade`, `ProficiencyLevel` i `Curriculum` domain/persistence modeli bez seed pretpostavki ili preuranjenih veza. Migracija `AddCoreTeachingFoundation` na stvarnom SQL Serveru stvara četiri tablice, restriktivni Teacher ownership FK, četiri natural-key unique indeksa i dva sort-order CHECK constrainta. Release build, 92 backend i 13 frontend testova, format/lint/typecheck, dependency auditi, EF model/idempotent SQL te čisti non-root Docker runtime prolaze.

## 2.2 Student aggregate / profile foundation — DONE

**Cilj:** zaključati najmanji siguran Student/Guardian profil koji koriste ekrani 2.1, 2.2, 2.3 i 2.6 bez uvođenja feature API-ja ili knowledge/readiness podataka.

**Scope:** Teacher-owned Student bez accounta, obavezni SchoolGrade, opcionalni same-Teacher Program + eksplicitni DeliveryMode, statusi Active/OnHold/Inactive, osnovni opcionalni kontakt/profile podaci, Student-owned Guardian kontakti, arhiviranje, 3NF persistence i migracija.

**Out of scope:** Student CRUD/API/UI, Group/GroupMembership, fotografije/file storage, bilješke, communication, privacy toggles, ProficiencyLevel procjene/ciljevi, Knowledge Model, mastery/readiness/progress/evidence i production legal-erasure workflow.

**Acceptance:** Teacher/object ownership i cross-Teacher Program zaštita postoje u bazi; status/organization/archive/primary-Guardian invariante imaju DB constraint; clean, upgrade i idempotent migration prolaze; nema Student/Guardian accounta, seeda ni readiness polja; contract, ADR i odgođene odluke su dokumentirani.

**Dovršeno 2026-08-25:** zaključani su `STUDENT_FOUNDATION.md` i ADR-0011. Dodani su Student, DeliveryMode, StudentStatus i Student-owned Guardian modeli, restriktivni Teacher/SchoolGrade/Program/Student FK-ovi, composite same-Teacher Program zaštita, četiri Student CHECK constrainta i filtered unique primarni Guardian indeks. Migracija `AddStudentProfileFoundation` prolazi clean i upgrade putanju na SQL Serveru, očuvava postojeći Program i odbija cross-owner, incomplete organization, invalid status, active archive i duplicate-primary zapise. Release build, 99 backend i 13 frontend testova, format/lint/typecheck, dependency auditi, EF model/idempotent SQL te čisti non-root Docker runtime prolaze.

## 2.3 Group foundation — DONE

**Cilj:** zaključati najmanji siguran Group i GroupMembership temelj potreban za buduće ekrane 2.7, 2.8 i 2.9 bez rasporeda, termina ili feature API/UI sloja.

**Scope:** Teacher-owned Group s obaveznim same-Teacher Programom i SchoolGradeom, statusima Active/OnHold/Inactive, pozitivnim kapacitetom, arhiviranjem, optimistic concurrency zaštitom te vremenskim članstvom koje dopušta najviše jednu aktivnu grupu po Studentu.

**Out of scope:** Group CRUD/API/UI, raspored, lokacija, trajanje i Session, materijali, ciljevi, bilješke, progress/readiness/Knowledge Model, minimalan broj članova, fizičko brisanje i promjena Programa grupe s aktivnim članovima.

**Acceptance:** ownership i cross-Teacher zaštita postoje u bazi; status/capacity/archive/membership invariante imaju domain ili DB zaštitu; upgrade, clean i idempotent migration prolaze; concurrent capacity contract je eksplicitan; nema preuranjenih Session ili knowledge polja; contract, ADR i odgođene odluke su dokumentirani.

**Dovršeno 2026-08-25:** zaključani su `GROUP_FOUNDATION.md` i ADR-0012. Dodani su Group, GroupStatus i vremenski GroupMembership modeli, restriktivni composite ownership FK-ovi, filtered unique one-active-group indeks, status/capacity/archive/interval CHECK constrainti i `rowversion` za transakcijsku zaštitu kapaciteta. Student dobiva eksplicitne domain prijelaze za ulazak u grupni Program i izlazak u individualni način uz očuvanje Programa. Migracija `AddGroupFoundation` prolazi clean i upgrade putanju na SQL Serveru, očuvava postojeće Studente te odbija cross-owner, drugo aktivno članstvo, nevaljan kapacitet/status/archive/interval i duplicate-name zapise. Release build, 107 backend i 13 frontend testova, format/lint/typecheck, dependency auditi, EF model/idempotent SQL te čisti non-root Docker runtime prolaze.

## 2.4 Schedule/session foundation — DONE

**Cilj:** zaključati najmanji siguran model konkretnog termina i verzioniranog tjednog rasporeda potreban za buduće ekrane 3.1–3.4, bez feature API/UI sloja ili lesson-delivery evidencije.

**Scope:** Teacher-owned Location, konkretni UTC Session s individualnim ili grupnim kontekstom, eksplicitni statusi, tjedna RecurringSessionSeries za redoviti Group raspored i individualnu recurrence, occurrence identity, “samo ovaj termin” iznimka, “svi budući” versioning, optimistic concurrency i conflict transaction contract.

**Out of scope:** Schedule CRUD/API/UI, arbitrary RRULE, overnight, generation horizon/background replenishment, conflict override, shared-room permissions, reminders/notifications, attendance, stvarni held-lesson zapis, plan sata, materijali, domaća zadaća i Knowledge Model.

**Acceptance:** recurrence i series-change pravila iz 3.3/3.4 su formalizirana; ownership/context/time/status invariante imaju domain ili DB zaštitu; clean, upgrade i idempotent migration prolaze na SQL Serveru; “samo ovaj” i “svi budući” contracti su testirani; nema preuranjenog API/UI ili delivery scopea.

**Dovršeno 2026-08-28:** zaključani su `SCHEDULING_FOUNDATION.md` i ADR-0013. Dodani su Location, RecurringSessionSeries i Session modeli, restriktivni same-Teacher composite FK-ovi, CHECK constrainti, Teacher-first kalendarski indeksi, unique occurrence zaštita i `rowversion`. Upgrade 6→7 i clean SQL Server migracije prolaze uz očuvan sentinel i 0 seed redaka; devet negativnih constraint scenarija je odbijeno, a rowversion promjena potvrđena. Release build, 118 backend i 13 frontend testova, format/lint/typecheck, dependency auditi, EF model/idempotent SQL te čisti non-root Docker runtime i health provjere prolaze.

---

# PHASE 3 — Teacher UI: Students & Groups

## 3.1 Screen 2.1 Student list — DONE

**Dovršeno 2026-08-28:** implementirani su Teacher-authorized `GET /api/v1/students` i `/overview`, owner-scoped pretraga, filteri i bounded pagination, tablični/kartični responsive ekran, URL stanje, loading/empty/error/retry stanja te pregled statusa i programa. Zadnji sat koristi samo postojeći `Held` Session; napredak ostaje neutralno “Nije dostupno” do Knowledge/Evidence faze. Create/dossier/edit akcije su eksplicitno onemogućene do svojih podfaza. Release build, 116 API/domain/persistence i 4 architecture testa, 16 frontend testova, format/lint/typecheck/build, stvarna SQL Server translacija, Docker health i non-root runtime prolaze.

**Visual gate 2026-08-29:** PASS. Stvarni ekran uspoređen je s canonical PNG-om iz izvornog paketa `Za programera - novo.zip`. Desktop 1536×1024 i mobilna prilagodba 390×844 vizualno su pregledani; dokazi i namjerna odstupanja dokumentirani su u `docs/visual-acceptance/README.md`.
## 3.2 Screen 2.3 Create student — DONE

**Dovršeno 2026-09-01:** implementirani su Teacher-authorized i CSRF-zaštićeni create endpoint, owner-scoped referentne opcije, opcionalni Guardian i Program te atomska GroupMembership dodjela s capacity/concurrency zaštitom. `/students/new` slijedi canonical PNG, ima validaciju, loading/error/configuration-empty stanja, live sažetak i responsive prikaz. Uspješan save vodi na iskrenu Phase 3.3 dossier boundary rutu. Release build, 120 backend testa, 19 frontend testova, lint/typecheck/build te desktop i mobilni visual acceptance prolaze.
## 3.3 Screen 2.2 Student digital dossier (administrative/core view) — DONE

**Dovršeno 2026-09-01; SQL runtime gate 2026-09-02:** implementiran je Teacher-authorized `GET /api/v1/students/{id}` s privacy-preserving `404`, owner-scoped profilom, primarnim Guardianom, aktivnom GroupMembership te stvarnim sljedećim `Scheduled` i zadnjim `Held` Sessionom. Popis i create flow vode na responsive canonical dosje. Knowledge/Evidence, readiness, materijali, aktivnosti, komunikacija i bilješke ostaju eksplicitna neutralna stanja bez lažnih podataka. Release build, 122 backend testa, 21 frontend test, lint/typecheck/build, desktop 1536×1024 i mobilni 390×844 visual acceptance te potpuni Docker Compose/SQL Server 2025 runtime gate prolaze.
## 3.4 Screen 2.6 Edit student — DONE

**Dovršeno 2026-09-02:** implementirani su owner-scoped edit read model, CSRF-zaštićeni update/archive endpointi, SQL `rowversion` optimistic concurrency, atomske promjene GroupMembershipa s capacity zaštitom te uređivanje i dodavanje Guardian kontakata. `/students/{id}/edit` slijedi canonical trostupčani `2.6` layout, ima eksplicitnu archive potvrdu, responsive prikaz i neutralne granice za Knowledge, bilješke, privacy i storage. Release build, 126 backend i 4 architecture testa, 23 frontend testa, stvarni SQL Server save, Docker health/non-root runtime te desktop 1536×1024 i mobilni 390×844 visual acceptance prolaze.
## 3.5 Screen 2.7 Groups — DONE

**Dovršeno 2026-09-02:** owner-scoped query/API, pretraga/filteri/pagination, pregled grupa i rasporeda, kandidatni učenici te CSRF/rowversion-zaštićeno dodavanje/uklanjanje članstva. Transfer ponovno koristi Phase 3.4. Build, 132 API/domain/persistence + 4 architecture testa, 28 frontend testova i izolirani SQL test zadnjeg mjesta prolaze. Docker engine i health provjere rade. **Visual acceptance PASS:** stvarni desktop 1536×1024 i mobilni 390×844 prikaz uspoređeni su s canonical PNG-om; ispravljeni su razmak profila/akcija, gustoća redaka, vizualna hijerarhija i mobilna čitljivost tablice. Dokazi i namjerna odstupanja: `visual-acceptance/README.md`; contract: `GROUP_LIST.md`. Commit/push čekaju zasebno odobrenje; 3.6 nije započeta.
## 3.6 Screen 2.8 Create group — DONE

**2026-09-11:** ADR-0015, Active grupa s 0 učenika, opcionalni raspored i nullable EndsOn,
atomski Group/Membership/Series/Session create, početnih 12 tjedana, conflict/DST/ownership/
rowversion zaštita i puni dirty-navigation gate. 138 backend/SQL + 4 architecture + 37
frontend testova PASS; build/format/lint/Docker i canonical desktop/mobile review PASS
uz evidentirane iznimke. `summaries/PHASE_3.6_CREATE_GROUP_SUMMARY.md` i
`visual-acceptance/phase-3.6/README.md` sadrže rezultate i granice. Završni review prihvaćen
je nakon usklađenja vulnerability audit traga; commit `4bae5be` pushan je na `main`.
## 3.7 Screen 2.9 Edit group — DONE

**SA odluka 2026-09-11 — ADR-0016:** Program grupe može se promijeniti samo bez aktivnih
članstava. Backend odbija promjenu uz aktivne članove; nema implicitne promjene Student
Programa ni automatskog završetka članstava.

**Dovršeno 2026-09-11:** owner-scoped GET/PUT edit, CSRF, rowversion, unique/capacity
provjere, Program/member gate, atomsko versioniranje budućeg rasporeda i postojeći
membership workflow. Canonical desktop/mobile i dirty-navigation visual acceptance prolaze;
hard delete i archive posljedice za raspored ostaju izvan zaključanog scopea. Nema nove
migracije ili dependencyja. Točni završni testni rezultati zapisani su u Phase 3.7 summaryju.
Commit `dd5ffb1` pushan je na `main`; nastavak na Phase 4 odobren je 2026-09-12.

**Out of scope za ovu fazu:** izračun readinessa i detaljni Knowledge Model ako PHASE 5 još nije dovršena; UI mora koristiti neutralne placeholder/hidden states definirane prije implementacije, ne lažne postotke.

---

# PHASE 4 — Schedule

## 4.1 Screen 3.1 Calendar — DONE

**Dovršeno 2026-09-12:** owner-scoped read-only `GET /api/v1/schedule`, bounded lokalni
date range u `Europe/Zagreb`, Group/Program/Location filtri, tjedni/dnevni URL flow,
mini-kalendar, sljedeći podsjetnici te eksplicitne unique-student/planned-attendance/seat
metrike. Canonical desktop/mobile week/day visual gate prolazi sa stvarnim Sessionima i bez
document overflowa. Release build, 141 backend/SQL, 4 architecture i 46 frontend testova,
format/lint/build, auditi i Docker health/non-root runtime prolaze. Contract:
`SCHEDULE_CALENDAR.md`; završni audit: `summaries/PHASE_4.1_SCHEDULE_CALENDAR_SUMMARY.md`.
Nema nove migracije/dependencyja ni Session writea.

**Završni SA review: APPROVED — 2026-09-12.**

## 4.2 Screen 3.2 Session detail — DONE

**Dovršeno 2026-09-12:** Teacher-only `GET /api/v1/schedule/{sessionId}`, privacy-preserving
404, group/individual context, temporalni roster na početku Sessiona, dossier/group/calendar
linkovi, canonical status/bilješka/povijest i pošteno zaključane LessonPlan, attendance,
materials, homework, notification i write zone. Calendar kartice i podsjetnici otvaraju detalj.
Canonical desktop/mobile gate prolazi sa stvarnim Sessionom, 0 browser grešaka i bez document
overflowa. Contract: `SESSION_DETAIL.md`; završni audit:
`summaries/PHASE_4.2_SESSION_DETAIL_SUMMARY.md`. Nema migracije, dependencyja ni writea; 4.3
nije započeta.

**Završni SA approval: APPROVED — 2026-09-12.**

## 4.3 Screen 3.3 Create session — DONE

**Dovršeno 2026-09-12:** Teacher-only, CSRF-protected i Serializable atomski create za dodatni
jednokratni Group Session te jednokratni ili tjedni Individual Session. Otvorena individualna
serija sprema canonical recurrence i početnih 12 tjedana; grupni redoviti raspored ostaje 2.8/2.9.
Owner/context/location zaštita, Europe/Zagreb DST validacija, Teacher/location/recurrence
conflicti i concurrent write provjeravaju se na serveru. Calendar date flow, stvarni
Group/Student/Location izbori, duplicate-prefill, dirty guard i navigation na novi detalj rade.
Canonical desktop/mobile gate prolazi s 0 browser grešaka i bez document overflowa. Release
build, 142 backend/SQL, 4 architecture i 55 frontend testova, format/lint/build, auditi te
Docker health/non-root runtime prolaze. Contract: `SESSION_CREATION.md`; završni audit:
`summaries/PHASE_4.3_SESSION_CREATION_SUMMARY.md`. Nema nove migracije ni dependencyja.

**Završni SA approval: APPROVED — 2026-09-12.**

## 4.4 Screen 3.4 Edit session — DONE

**Dovršeno 2026-09-13:** Teacher-only owner-scoped edit/cancel, RowVersion i CSRF zaštita,
server conflict preview te Serializable update jedne instance ili jednostavne promjene
vremena/lokacije buduće serije. Jedna instanca postaje series exception; buduća promjena
supersedira staru seriju, stvara successor i materializira 12 tjedana bez gubitka povijesti.
Cancel mijenja status bez brisanja. Kontekst/mode i budući notification/reminder contracti
ostaju pošteno zaključani, a Group day/slot struktura vodi u 2.9. Canonical desktop/mobile gate
prolazi sa stvarnim Sessionom, 0 writeova, 0 browser grešaka i bez document overflowa. Release
build, 143 backend/SQL, 4 architecture i 59 frontend testova, format/lint/build, auditi te
Docker health/non-root runtime prolaze. Contract: `SESSION_EDITING.md`; završni audit:
`summaries/PHASE_4.4_SESSION_EDITING_SUMMARY.md`. Nema nove migracije ni dependencyja.

**Završni SA approval: APPROVED — 2026-09-13.**

## 4.5 Recurrence/series consistency tests — DONE — čeka završni SA review

**Dovršeno 2026-09-16:** stvarni SQL regression gate potvrđuje one-occurrence izolaciju,
future-series supersession/lineage, 12-tjedni bounded horizont, očuvanje ručnih exceptiona te
`InProgress`, `Held` i `Cancelled` occurrencea, preskakanje njihovih datuma u successoru,
otkazivanje samo običnih budućih `Scheduled` instanci i točno jednog successora pri
konkurentnim writeovima. Generator je dodatno zaključan kao determinističan i jedinstven po
slotu/datumu; postojeći DST/EndsOn/conflict/ownership testovi ostaju zeleni. Release build,
146 backend/SQL, 4 architecture i 59 frontend testova, format/lint/build, auditi te Docker
health/non-root runtime prolaze. Završni audit:
`summaries/PHASE_4.5_RECURRENCE_SERIES_CONSISTENCY_SUMMARY.md`. Nema API/UI/schema/dependency
promjene niti replenishment workera.

**Acceptance 4.5: PASS.** Promjena jednog termina ne mijenja canonical raspored;
future-series promjena versionira seriju, čuva eksplicitne occurrence odluke i pod
concurrencyjem ne stvara divergentne successore. Ukupna Phase 4 ostaje otvorena do 4.6.

## 4.6 Recurrence materialization replenishment — FINAL LOCK

**Cilj:** održavati zaključani rolling 12-week `Session` horizont za aktivne open-ended
`RecurringSessionSeries` tako da canonical serija nastavi stvarati konkretne termine i nakon
isteka početnog prozora.

**Minimalni scope:** periodičko bounded-batch izvršavanje; idempotentno stvaranje samo
nedostajućih occurrencea; očuvanje exception, `Cancelled`, `Held` i `InProgress` datuma;
poštovanje supersession lineagea, DST i conflict pravila; multi-instance safe koordinacija;
strukturirani logovi i observability; stvarni SQL concurrency/idempotency testovi. Nema novog
UI-ja.

**Contract zaključan 2026-09-16:** `Plus5.Api` `BackgroundService`, startup catch-up, 6-satna
cadence, SQL-backed expiring lease, kratke bounded transakcije, per-occurrence conflict/DST
skip, durable issue evidence, najviše tri tranzijentna pokušaja i strukturirani operational
logovi. Nema Teacher `Save anyway` overridea. Source of truth:
`RECURRENCE_MATERIALIZATION.md` i ADR-0017.

**Dovršeno 2026-09-16:** startup catch-up i 6-satni worker održavaju rolling 12-week horizont
aktivnih open-ended serija. SQL-backed lease, batch od najviše 50 serija, kratka transakcija po
seriji, revalidacija lineagea/DST-a/konflikata i unique DB zaštita osiguravaju multi-instance
sigurnost i idempotentnost. Conflict i DST problem preskaču samo occurrence, ostavljaju durable
`ScheduleMaterializationIssue` i ponovno se evaluiraju u sljedećem runu; tranzijentni SQL kvar
ima najviše tri pokušaja. Nema novog UI-ja ni javnog API-ja. Stvarni SQL concurrency,
idempotency, migration-upgrade i issue-lifecycle gateovi prolaze 9/9; puni backend suite prolazi
155/155, architecture 4/4 i frontend 59/59. Release build, format/lint/build, oba security audita
te Docker migration/health/non-root/runtime smoke test prolaze. Završni audit:
`summaries/PHASE_4.6_RECURRENCE_MATERIALIZATION_REPLENISHMENT_SUMMARY.md`.

**Acceptance 4.6: PASS — nastavak odobren 2026-09-16.** Replenishment održava prozor bez duplikata,
ne vraća eksplicitne ili terminalne occurrence odluke, jedna globalna instanca obrađuje batch, a
operativni problemi ostaju vidljivi i auditabilni.

**Acceptance cijele Phase 4: FINAL LOCK.** 4.1–4.5 regression gateovi
ostaju zeleni; replenishment održava 12-tjedni prozor bez duplikata i bez vraćanja eksplicitno
izmijenjenih ili terminalnih occurrencea; paralelno izvršavanje ne stvara divergentno stanje;
operativni neuspjesi su vidljivi. Završni SA acceptance 4.6 dan je 2026-09-16 i gate za 5.1
je zadovoljen.

---

# PHASE 5 — Knowledge Model & Evidence Engine

> Ova faza je temelj za readiness, detalje znanja, inteligentne preporuke, materijale, zadatke, domaće zadaće i Ploču. Ne smije se svesti na UI postotke.

## 5.1 Curriculum hierarchy — FINAL LOCK

**Cilj:** uvesti globalni `CurriculumOutcome` model-only adjacency tree unutar konkretne
Curriculum verzije, sa službenim identifier/provenance granicama, opcionalnim cross-version
lineageom i stvarnim relational integrity gateom.

**Zaključani scope 2026-09-16:** same-Curriculum parent, bez hardkodirane dubine/tipa, bez
ciklusa, eksplicitni `SortOrder`, nullable authoritative `OfficialCode`, Curriculum-version
immutability i budući eksplicitni M:N Knowledge mapping. Nema production kataloga/importa,
Knowledge/Evidence modela, API-ja ili UI-ja. Source of truth: `CURRICULUM_HIERARCHY.md` i
ADR-0018.

**Dovršeno 2026-09-16:** uveden je globalni, version-bound `CurriculumOutcome` adjacency tree
bez Teacher ownershipa, produkcijskog kataloga ili Knowledge/Evidence semantike. Domena i baza
štite nenegativni redoslijed, same-Curriculum parent, self-reference, arbitrary cycle te
supersession samo između različitih verzija iste `Curriculum.Code` obitelji. Nova
migracija prolazi upgrade i idempotentni script gate protiv stvarnog SQL Servera, ne mijenja
postojeće podatke i ostavlja katalog praznim. Phase suite prolazi 10/10, puni backend suite
165/165, architecture 4/4 i frontend 59/59; Release build, format/lint/build, oba security
audita te Docker migration/health/non-root/runtime smoke testovi prolaze. Završni audit:
`summaries/PHASE_5.1_CURRICULUM_HIERARCHY_SUMMARY.md`.

**Acceptance 5.1: FINAL LOCK — odobreno 2026-09-16.** Hijerarhija, službeni identitet,
provenance i version lineage imaju
relational integrity i testnu osnovu; nema izmišljenih outcomea, javnog API-ja ni preuranjenog
Knowledge mappinga. Gate za Phase 5.2 je zadovoljen; nastavak ostaje zasebna podfaza.

## 5.2 Knowledge Component model — FINAL LOCK

**Cilj:** uvesti globalni versioned `KnowledgeModel`, odvojeni `KnowledgeArea`, single-parent
`KnowledgeComponent` tree i eksplicitni CurriculumOutcome M:N, bez produkcijskog kataloga,
Evidencea, masteryja, readinessa, API-ja ili UI-ja.

**Zaključani scope 2026-09-16:** `Draft → Published → Retired` model lifecycle; immutable
Published/Retired struktura; same-model/same-area parent, bez DAG-a/ciklusa/hardkodirane dubine;
Active/Deprecated komponenta; optional same-family/different-version lineage; future direct
Evidence samo na leafu; čisti CurriculumOutcome M:N bez weighting polja, uz mapping mutacije
samo dok je KnowledgeModel Draft. Source of truth: `KNOWLEDGE_COMPONENT_MODEL.md` i ADR-0019.

**Dovršeno 2026-09-16:** uvedeni su globalni versioned `KnowledgeModel`, odvojeni
`KnowledgeArea`, single-parent `KnowledgeComponent` tree i čisti CurriculumOutcome M:N.
Domena, composite FK-ovi i SQL triggeri štite lifecycle, immutable objavljenu strukturu,
same-model/same-area parent, arbitrary cycle, cross-version same-family lineage i povijest bez
hard-deletea. Aditivni Curriculum mapping lifecycle guard zaključava mapping nakon objave
modela i ostaje primjenjiv na baze koje već imaju početnu 5.2 migraciju. Leaf se izvodi
queryjem, a katalog/mapping ostaju prazni bez seeda. Aktualni Phase suite na stvarnom SQL
Serveru prolazi 13/13 bez skipova, uključujući apply cijelog migration chaina i Draft,
Published/Retired mapping lifecycle gate. Raniji puni SQL regression prolazi 177/177, aktualni
host regression 152/178 uz 26 očekivano preskočenih opt-in SQL testova, architecture 4/4,
Release build, format i EF/idempotent migration gate prolaze. Prethodni
Docker/migration/health/non-root/runtime evidence ostaje valjan. Završni audit:
`summaries/PHASE_5.2_KNOWLEDGE_COMPONENT_MODEL_SUMMARY.md`.

**Acceptance 5.2: FINAL LOCK — odobreno 2026-09-18.** Version/lifecycle, Area/tree, lineage,
leaf i Curriculum mapping granice imaju domain i stvarni SQL relational integrity evidence;
nema produkcijskog kataloga, Evidencea, masteryja, readinessa, API-ja ni UI-ja. Phase 5.3 može
početi tek nakon zasebno zaključanog Evidence Event contracta.

## 5.3 Evidence Event model — FINAL LOCK

**Cilj:** uvesti Student-specific, provenance-backed i append-only EvidenceEvent aggregate bez
automatskog pretvaranja Attempta u Evidence, javnog generic write API-ja ili preuranjenog
scoring/readiness modela.

**Zaključani scope 2026-09-24:** idempotentni root po `(StudentId, SourceKind, SourceId)`, čisti
M:N prema leaf komponentama Published/Retired KnowledgeModela, linearni
`Observation → Correction → Invalidation` lifecycle, potpuni correction payload, terminalna
invalidacija, bez in-place izmjene ili hard-deletea. Ownership se izvodi preko Studenta, a
`OccurredAtUtc` i `RecordedAtUtc` su odvojeni. Source of truth: `EVIDENCE_EVENT.md` i ADR-0020.

**Implementirano 2026-09-24:** dodani su domain aggregate/factoryji, interni server-controlled
emission service, EF mapping, restriktivni FK-ovi, composite keyevi, unique filtered indeksi,
CHECK constrainti i SQL triggeri za append-only lifecycle, chain identitet/cycle/terminalnost te
leaf/Draft target granice. Migracija ne seedira Evidence i nema javnog API-ja ni UI-ja.
Release build, 189/189 backend i 4/4 architecture testa, fokusirani SQL 6/6, frontend 59/59,
format/lint/typecheck/build, oba vulnerability audita, EF/idempotent migration gate te čisti
Docker build/migration/health/non-root/runtime schema smoke prolaze. Završni evidence nalazi se
u `summaries/PHASE_5.3_EVIDENCE_EVENT_MODEL_SUMMARY.md`.

**Acceptance 5.3: FINAL LOCK — odobreno prije Phase 5.4 odluke 2026-09-24.** Zaključani
provenance, idempotency, ownership, target i append-only lifecycle ostaju nepromijenjeni. Raniji
REVIEW READY status administrativno je usklađen bez ponovnog otvaranja faze.

## 5.4 Evidence metadata: difficulty, help, evidence type — FINAL LOCK

**Zaključani scope 2026-09-24:** potpuni immutable metadata snapshot na svakom
Observation/Correction događaju: `Difficulty 1..5`, četiri EvidenceType codea, četiri
AssistanceLevel codea i četiri EvidenceContext codea. Invalidation nema metadata, Correction
zamjenjuje cijeli efektivni snapshot, a source promjene ne mijenjaju povijest. Nema weightinga,
readinessa, Task redizajna, UI-ja, javnog API-ja ili production emitera. Source of truth:
`EVIDENCE_METADATA.md` i ADR-0021.

**Implementirano 2026-09-24:** domain snapshot, interni emission contract, EF string mapping,
aditivna migracija bez backfilla te lifecycle/range/canonical-code CHECK constrainti. Correction
sprema puni zamjenski snapshot, Invalidation nema metadata, a postojeći append-only trigger štiti
kolone od in-place izmjene. Release build, fokusirani 13/13 i puni stvarni SQL 191/191 suite,
architecture 4/4, frontend 59/59, format, EF/idempotent script, dependency auditi te čisti Docker
rebuild/migration/health/non-root/runtime-schema gate prolaze. Završni evidence nalazi se u
`summaries/PHASE_5.4_EVIDENCE_METADATA_SUMMARY.md`.

**Acceptance 5.4: FINAL LOCK — odobreno 2026-09-25.** Metadata input contract i SQL/runtime
evidence ostaju nepromijenjeni; zasebna Phase 5.5 odluka sada eksplicitno definira algoritamski
učinak bez retroaktivnog otvaranja Phase 5.4.

## 5.5 Readiness calculation rules — FINAL LOCK

**Zaključani scope 2026-09-25:** obavezni `PerformanceScore 0..1` na
Observation/Correctionu, deterministički metadata weight katalog, 90-dnevni half-life s floorom
`0.10`, latest-valid-event-per-chain resolution, leaf mastery, confidence/readiness pragovi,
70% parent/Area/Outcome coverage, rebuildable versionirane projekcije, affected-path
recalculation i daily decay refresh. Automatska školska ocjena, AI, UI, Teacher override,
preporuke, Task/Attempt model i production emitters nisu u scopeu. Source of truth:
`MASTERY_READINESS.md` i ADR-0022.

**Implementirano 2026-09-25:** `readiness-v1` domain calculator, canonical statusi,
PerformanceScore lifecycle/DB zaštita, component/Area/CurriculumOutcome projekcije,
event-driven transactional recalculation i daily 02:00 Europe/Zagreb refresh sa SQL leaseom i
bounded batchovima. Migracija `AddMasteryReadinessV1` nema seed ni business backfill. Domain,
host i stvarni SQL regression pokrivaju weight/decay/threshold/coverage, distinct chaine,
Correction/Invalidation, hierarchy/outcome agregaciju, constraints, migration upgrade i lease.
Završni evidence: `summaries/PHASE_5.5_MASTERY_READINESS_SUMMARY.md`.

**Acceptance 5.5: FINAL LOCK — odobreno 2026-09-26.** Zaključani `readiness-v1` algoritam,
projection model i runtime evidence ostaju nepromijenjeni; Phase 5.6 UI je zasebni read-only
potrošač i ne uvodi novu business formulu.

## 5.6 Screen 2.4 Readiness assessment — FINAL LOCK

**Zaključani scope 2026-09-26:** owner-scoped read-only prikaz postojećih `readiness-v1`
KnowledgeArea projekcija za jednog učenika. Svako područje prikazuje score, canonical readiness,
confidence, distinct evidence-chain count, effective weight, vrijeme izračuna i model/version
kontekst. Prazan projection state prikazuje eksplicitno "nema dovoljno podataka" bez sintetičkog
postotka. Digitalni dosje vodi na zaseban 2.4 route.

Ukupna student/test readiness vrijednost, predviđena školska ocjena, recommendation engine,
strength/focus interpretacije, PDF export i Lesson Builder handoff nisu uvedeni: Phase 5.5 nema
takvu projekciju ni ugovor, a UI ne smije sam stvarati novu business formulu. Source of truth:
`summaries/PHASE_5.6_READINESS_ASSESSMENT_SUMMARY.md`.

**Acceptance 5.6: FINAL LOCK — odobreno 2026-09-26.** Stvarni desktop/mobile/no-data visual
gate, dvije odvojene model verzije, owner-scoped API i puni regression evidence prolaze.
Endpoint ne otkriva postoji li strani/arhivirani učenik, a frontend uvijek prikazuje
pouzdanost i podrijetlo procjene uz rezultat.

## 5.7 Screen 2.5 Knowledge detail overview — FINAL LOCK

**Zaključani scope 2026-09-26:** owner-scoped read-only prikaz postojećih `MasteryEstimate`
projekcija po točnoj Knowledge Model verziji, Area i component hijerarhiji. Prikazuju se score,
readiness, confidence, Evidence-chain count, effective weight, calculated-at i algorithm
version. Model-derived područja nisu hardkodirana, različite verzije se ne stapaju, a no-data
nije `0 %`. Source of truth: `KNOWLEDGE_DETAIL.md`.

Overall score, školska ocjena, probability, trend, recent activity feed, recommendations, PDF,
Lesson Builder handoff i ručni override nisu uvedeni jer za njih ne postoji zaključana
projekcija/provenance. Završni evidence: `summaries/PHASE_5.7_KNOWLEDGE_DETAIL_OVERVIEW_SUMMARY.md`.

**Acceptance 5.7: FINAL LOCK — odobreno 2026-09-26.** Puni regression i stvarni
desktop/mobile/no-data visual acceptance protiv canonical 2.5 PNG-a prolaze. Owner-scoped
query, verzijska razdvojenost, no-data semantika i zaključane scope granice ostaju
nepromijenjene; Phase 5.8 je zasebno presentation proširenje.
## 5.8 Grammar detail — FINAL LOCKED

**Zaključani scope 2026-09-26:** postojeći owner-scoped Knowledge detail proširen je
odabirom stvarne model-derived komponente, sinkroniziranim desnim panelom, hijerarhijskom
putanjom/child drill-downom i punim projection explainabilityjem. No-data ostaje različit od
`0 %`, a točan Knowledge Model code/version uvijek je vidljiv. Source of truth:
`GRAMMAR_DETAIL.md`.

Trend, activity feed, recommendations, PDF, Lesson Builder handoff i ručni score override
nisu uvedeni jer za njih nema zaključanog backend contracta. Desktop/mobile/component-no-data
visual evidence: `visual-acceptance/phase-5.8/`.

**Acceptance 5.8: FINAL LOCKED.** SA review odobrio je business/UI implementaciju,
architecture/security i visual acceptance bez dodatnih promjena koda ili contracta.

## 5.9 Vocabulary detail — FINAL LOCKED

**Zaključani scope 2026-09-27:** postojeći generički, owner-scoped Knowledge detail
primijenjen je na model-derived Vocabulary područje bez zasebne domene, endpointa ili
hardkodiranog engleskog kataloga. Area/topic selection, sinkronizirani detaljni panel,
arbitrary-depth hijerarhija, model version i projection explainability koriste postojeći
Phase 5.5–5.8 contract. Source of truth: `VOCABULARY_DETAIL.md`.

Recognize/understand/choose/write/use-in-context nije novo UI polje ni formula; prikazuje se
samo ako konkretni verzionirani Knowledge Model te razine modelira kao komponente. Trend,
activity feed, recommendations, PDF i Lesson Builder handoff nisu uvedeni bez backend
contracta. Stvarni desktop/mobile evidence: `visual-acceptance/phase-5.9/`.

**Acceptance 5.9: FINAL LOCKED.** SA review odobrio je business/UI implementaciju,
architecture/security i visual acceptance bez dodatnih promjena koda ili contracta.

## 5.10 Reading detail — FINAL LOCKED

**Zaključani scope 2026-09-27:** postojeći generički, owner-scoped Knowledge detail
primijenjen je na model-derived Reading područje bez zasebne domene, endpointa ili
hardkodiranog skill kataloga. Reading ostaje skill-first: konkretni Knowledge Model
određuje vještine i subskills, a tema teksta nije primarna struktura. Source of truth:
`READING_DETAIL.md`.

Text type/length/difficulty, trend, activity feed, recommendations, PDF i Lesson Builder
handoff nisu uvedeni bez zaključanog Materials/Task provenance i pripadajućih backend
contracta. Stvarni desktop/mobile evidence: `visual-acceptance/phase-5.10/`.

**Acceptance 5.10: FINAL LOCKED.** SA review odobrio je business/UI implementaciju,
architecture/security i visual acceptance bez dodatnih promjena koda ili contracta.

## 5.11 Listening detail — FINAL LOCKED

**Zaključani scope 2026-09-27:** postojeći generički, owner-scoped Knowledge detail
primijenjen je na model-derived Listening područje bez zasebne domene, endpointa ili
hardkodiranog skill kataloga. Listening ostaje zaseban od Readinga; konkretni Knowledge
Model određuje skill/subskill hijerarhiju. Source of truth: `LISTENING_DETAIL.md`.

Audio duration/difficulty/speech rate/speaker/content type, broj slušanja, response time,
trend, activity feed, recommendations, PDF i Lesson Builder handoff nisu uvedeni bez
zaključanog Materials/Task/Attempt provenance i algoritamskog contracta. Stvarni
desktop/mobile evidence: `visual-acceptance/phase-5.11/`.

**Acceptance 5.11: FINAL LOCKED.** SA review odobrio je business/UI implementaciju,
architecture/security i visual acceptance bez dodatnih promjena koda ili contracta.

## 5.12 Speaking detail — FINAL LOCKED

**Zaključani scope 2026-09-27:** postojeći generički, owner-scoped Knowledge detail
primijenjen je na model-derived Speaking područje bez zasebne domene, endpointa,
hardkodiranog skill kataloga ili assessment writea. `Samopouzdanje` nije psihološki score;
budući model smije pratiti opaživu `Samostalnost u govoru`. Source of truth:
`SPEAKING_DETAIL.md`.

Teacher assessment emitter, audio storage/recording, transcript/AI analiza, trend, activity
feed, recommendations, PDF i Lesson Builder handoff nisu uvedeni bez zaključanog
Speaking Activity/Attempt, provenance, privacy i AI contracta. Stvarni desktop/mobile
evidence: `visual-acceptance/phase-5.12/`.

**Acceptance 5.12: FINAL LOCKED.** SA review odobrio je business/UI implementaciju,
architecture/security i visual acceptance bez dodatnih promjena koda ili contracta.

## 5.13 Writing detail — FINAL LOCKED

**Zaključani scope 2026-09-27:** postojeći generički, owner-scoped Knowledge detail
primijenjen je na model-derived Writing područje bez zasebne domene, endpointa,
hardkodiranog skill kataloga ili assessment writea. Pisani rad može hraniti više
komponenti samo kroz eksplicitne Evidence targete. Source of truth: `WRITING_DETAIL.md`.

Dostavljeni Writing PNG binarno je identičan Speaking PNG-u i prikazuje Speaking;
koristi se samo za zajednički 2.5 layout, dok tekstualni Writing source vodi semantiku.
Pohrana rada, strukturirana Teacher procjena, AI analiza, trend, activity feed,
recommendations, PDF i Lesson Builder handoff nisu uvedeni bez zaključanog
Writing Activity/Attempt, provenance, privacy i AI contracta. Stvarni desktop/mobile
evidence: `visual-acceptance/phase-5.13/`.

**Acceptance 5.13: FINAL LOCKED.** SA review odobrio je business/UI implementaciju,
architecture/security i visual acceptance bez dodatnih promjena koda ili contracta.

---

# PHASE 6 — Materials Foundation

## 6.1 Material domain model & storage strategy — FINAL LOCKED

**Zaključani scope 2026-09-29:** uvedeni su Teacher-owned `Material`, immutable
`MaterialVersion`, version-bound `MaterialFile` i eksplicitni `MaterialShare` View/Use grantovi.
Private S3-compatible object storage s početnim Cloudflare R2 providerom ostaje iza
`IMaterialObjectStorage`; binary se ne sprema u SQL ni na persistentni API disk. Format/size,
opaque key, SHA-256, validation, quarantine, fail-closed malware scan i Clean-only activation
contract zaključani su u `MATERIAL_FOUNDATION.md` i ADR-0023.

Phase 6.1 implementira domain/application/persistence foundation i stvarni SQL integrity gate.
Ne implementira 6.2 mapping, upload API/UI iz 6.6, production R2/ClamAV deployment, Task domenu,
AI provider/UI, preview conversion ni Lesson Builder.

**Acceptance 6.1: FINAL LOCKED.** SA review odobrio je domain/persistence implementaciju,
storage/security contract i stvarni SQL migration/lifecycle evidence bez dodatnih promjena.

## 6.2 Material metadata ↔ curriculum/knowledge mapping — FINAL LOCKED

**Implementirano 2026-09-29:** konkretna `MaterialVersion` sada nosi opcionalni same-Teacher
Program, SchoolGrade, ProficiencyLevel/CEFR i LearningGoal snapshot te version-bound tag,
CurriculumOutcome i KnowledgeComponent veze. Tag ostaje organizacijska oznaka, outcome i
component junctioni su čisti M:N bez algoritamskih polja, a Draft KnowledgeModel nije valjan
canonical Material target. SQL FK/PK/trigger sloj štiti ownership, duplikate i immutable
Active/Superseded povijest. Detalji: `MATERIAL_METADATA_MAPPING.md` i ADR-0024.

**Acceptance 6.2: FINAL LOCKED.** SA review odobrio je domain/EF/migration implementaciju,
stvarni SQL upgrade/lifecycle evidence i zaključane scope granice bez dodatnih promjena.
## 6.3 Screen 4.1 Material library — FINAL LOCKED

**Implementirano 2026-10-01:** Teacher-only `/materials` sada prikazuje isključivo
Clean/Active/current materijale iz server-side owner ili eksplicitnog share scopea. Uvedeni
su paginirani read API, overview/facets API, search, Program/Grade/Subject/Type/Tag filtri,
sort, Mine/shared tabovi, grid/list prikaz, responsive stanja i stvarni canonical
desktop/mobile visual evidence. Storage detalji i tuđi retci ne izlaze iz autoriziranog SQL
skupa. Contract: `MATERIAL_LIBRARY.md`.

Create/import, detail, edit, duplicate, add-to-lesson, share mutation, archive/delete i
thumbnail/preview conversion nisu preuranjeno implementirani; njihove su kontrole pošteno
disabled do Phase 6.4 i 6.6–6.8.

**Acceptance 6.3: FINAL LOCKED — odobreno 2026-10-01.** Release/regression, architecture,
frontend, stvarni SQL query, Docker/health/non-root i canonical desktop/mobile visual gateovi
odobreni su bez dodatnih promjena business/UI contracta.

## 6.4 Screen 4.2 Material detail — FINAL LOCKED

**Implementirano 2026-10-03:** Teacher-only `/materials/:materialId` i
`GET /api/v1/materials/{materialId}` prikazuju isključivo autorizirani Active/current/Clean
snapshot. Owner ili eksplicitni Shared recipient dobiva osnovni metadata, file display podatke,
learning goal, tagove te version-bound Knowledge/Curriculum mapping; missing, foreign, private,
archived i non-clean ostaju indistinguishable `404`. Contract: `MATERIAL_DETAIL.md`.

Canonical desktop/mobile evidence nalazi se u `visual-acceptance/phase-6.4/`. Phase 6.6 dodala je
private storage adapter za import, ali binary open, signed download i present ostaju disabled dok
zaseban read-access endpoint i preview contract ne budu implementirani; Task/Evidence semantika
čeka 6.5, edit/version history 6.7, permissions 6.8, a Lesson/usage/readiness veze svoje kasnije
faze.

**Acceptance 6.4: FINAL LOCKED — odobreno 2026-10-03.** Release, regression, architecture,
stvarni SQL, Docker/health i canonical visual gateovi odobreni su bez dodatnih promjena
business/UI contracta.
## 6.5 Evidence-capable task metadata within material — FINAL LOCKED

**Implementirano 2026-10-04:** uvedeni su stable `AssessableTask`, version-bound
`AssessableTaskVersion` i leaf-only `AssessableTaskVersionKnowledgeComponent` mapping. Snapshot
nosi prompt, otvoreni canonical task type code, Difficulty 1..5, zaključani EvidenceType,
correct answer/evaluation criterion i pozitivan max score. Composite FK-ovi, CHECK constrainti i
SQL triggeri štite same-Material vezu, Draft-only mutacije, Published/Retired leaf targete,
minimalno jedan target pri aktivaciji te immutable Active/Superseded povijest. Contract:
`ASSESSABLE_TASK_METADATA.md`; ADR-0025.

Screen 4.2 read model i UI sada prikazuju stvarne task snapshotove i pošteno prazno stanje.
Task metadata nije Attempt niti EvidenceEvent; nema automatskog gradinga, emissiona ili promjene
mastery/readinessa. Write authoring, options/response runtime i Lesson/Homework/Board integracije
nisu dio 6.5.

**Acceptance 6.5: FINAL LOCKED — odobreno 2026-10-04.** Release/regression, architecture,
fokusirani stvarni SQL migration/integrity, Docker runtime/health i canonical desktop/mobile
visual gateovi odobreni su bez dodatnih promjena business/UI contracta.
## 6.6 Screen 4.4 Import own material — FINAL LOCKED

**Implementirano 2026-10-06:** Teacher-only `/materials/import` vodi kroz datoteku, osnovne
podatke, cilj/mapiranje i eksplicitni review. `GET /api/v1/materials/import/options` vraća
owner-scoped i verzionirane reference, a CSRF/rate-limit zaštićeni multipart write provodi
format-specifične size/MIME/signature/structure/ZIP provjere i SHA-256. Binary prolazi private
S3-compatible quarantine, stvarni ClamAV fail-closed scan i clean promociju prije atomske SQL
Draft→Active aktivacije. Contract: `MATERIAL_IMPORT.md`.

Persistent S3Mock/ClamAV Compose deployment, stvarni HTTP 201 import/detail read-back te canonical
desktop/mobile evidence nalaze se u `visual-acceptance/phase-6.6/`. AI/OCR, Task extraction,
edit/version history, share mutation, preview conversion, Lesson/Evidence i public URL nisu
uvedeni.

**Acceptance 6.6: FINAL LOCKED — odobreno 2026-10-06.** Release build, ciljani import/security testovi,
215-testni backend i 78-testni frontend regression, architecture 4/4, dependency auditi,
Docker storage/scanner/restart-persistence/runtime/health i canonical visual gateovi odobreni
su bez dodatnih promjena business/UI contracta.
## 6.7 Screen 4.5 Edit material and version history — FINAL LOCKED

**Implementirano 2026-10-08:** owner-only `/materials/{materialId}/edit` pruža stvarni
metadata/mapping editor, read-only version history, Save Draft, transakcijski publish i restore
povijesnog snapshota kao novi Draft. Svaka verzija dobiva vlastitu private Clean file kopiju i
opaque key; metadata, mapping i AssessableTaskVersion snapshoti ostaju verzionirani, dok Active
i Superseded redovi ostaju immutable. Contract: `MATERIAL_EDITING.md`.

Stvarni SQL/storage flow dokazao je import v1 → Draft v2 → Active v2/Superseded v1 → restore
Draft v3. Canonical desktop/mobile evidence nalazi se u `visual-acceptance/phase-6.7/`.
Visibility/share mutation ostaje 6.8, a slide/content editor, Quick Check, preview/export i
autosave ostaju Phase 7.

**Acceptance 6.7: FINAL LOCKED — odobreno 2026-10-08.** Release build, targeted i full
regression, architecture, EF model drift, stvarni SQL/storage version lifecycle,
Docker/health/non-root i canonical desktop/mobile visual gateovi odobreni su bez dodatnih
promjena business/UI contracta.
## 6.8 Material sharing, visibility and permissions contract — FINAL LOCKED

**Implementirano 2026-10-09:** owner-only `/materials/{materialId}/sharing` omogućuje promjenu
`Private`/`Shared` vidljivosti te atomsko dodavanje, promjenu i uklanjanje eksplicitnih
`MaterialShare` grantova prema točnoj e-mail adresi aktivnog Teacher računa. Grantovi su
isključivo `View` ili `Use`; nema edit, re-share, ownership-transfer, public/link/org scopea
niti implicitnog pristupa Student/Group/Evidence/readiness/Lesson podacima. Contract:
`MATERIAL_SHARING.md`.

Backend ponovno provjerava owner scope, Active/current/Clean granicu, recipient status,
self-share/duplicate pravila, CSRF i `Material.RowVersion`. Unknown, deaktiviran, self ili drugi
nedopušteni recipient vraća isti neutralni `material_share_invalid_recipient` rezultat, a sharing
PUT ima zaseban limit od 10 pokušaja u minuti po izvornoj IP adresi. Povratak na `Private` u istoj
transakciji prvo uklanja sve grantove, a postojeći SQL trigger ostaje završna zaštita da Private
materijal ne zadrži grant. Nema nove EF migracije ni model drifta.

Stvarni runtime flow i desktop/mobile evidence nalaze se u `visual-acceptance/phase-6.8/`.
Canonical Screen 4.1 služi kao Materials/shell baseline jer source nema zaseban sharing PNG;
permission semantiku vode zaključani Phase 6.1 contract i ADR-0023.

**Acceptance 6.8: FINAL LOCKED — odobreno 2026-10-09.** Release build, targeted i full
regression baseline, architecture, stvarni SQL concurrency/integrity flow, enumeration-safe
recipient korekcija s dedicated rate limitom, EF model drift, Docker runtime/health,
desktop/mobile visual gate i dependency auditi odobreni su bez dodatnih promjena business/UI
contracta.

---

# PHASE 7 — PLUS 5 Presentation Editor

## 7.1 Technical design for slide document model — FINAL LOCKED

**Dizajnirano 2026-10-09:** nativna prezentacija je version-bound `PresentationDocument` unutar
točne MaterialVersion. Relacijski model nosi document/slide/element identitet, redoslijed,
geometry, same-version asset i AssessableTaskVersion veze; bounded schema-versioned JSON služi
samo type-specific presentation payloadu. Draft je mutable uz document rowversion, a
Active/Superseded graph immutable. Instructional sadržaj ne stvara Evidence, dok budući
assessable element ponovno koristi exact Phase 6.5 TaskVersion i leaf Knowledge mapping.

Planirani publish deterministički stvara server-generated Clean presentation ZIP manifest i
time čuva zaključani MaterialFile activation invariant. PPTX import nije automatska konverzija,
AI ostaje blokiran, a ova podfaza nema domain/EF/schema/API/UI implementaciju. Contract:
`PRESENTATION_SLIDE_DOCUMENT_MODEL.md`; odluka: ADR-0026.

**Acceptance 7.1: FINAL LOCKED — odobreno 2026-10-09.** Document/version/concurrency,
typed-payload, asset, instructional/assessable, security i publish-package granice su
dokumentirane i odobrene; 7.2 nije započeta.
## 7.2 Slide CRUD/reorder/duplicate — FINAL LOCKED

**Implementirano 2026-10-10:** uvedeni su version-bound `PresentationDocument` i prazni
`PresentationSlide` persistence, aditivna migracija, Draft/PRESENTATION SQL integrity triggeri
te owner-only GET/initialize/add/delete/duplicate/reorder endpointi. Prvi document create koristi
Material rowversion; svi daljnji writeovi koriste document rowversion i stale zahtjev vraća
kontrolirani `409`. Zadnji slajd se ne briše, redoslijed ostaje contiguous i najviše je 200
slajdova. Contract: `PRESENTATION_SLIDE_CRUD.md`.

Route `/materials/:materialId/presentation` implementira canonical P3 hijerarhiju nad stvarnim
Draft podacima. Desktop/mobile runtime evidence nalazi se u `visual-acceptance/phase-7.2/`.
Content elementi, Quick Check, autosave i preview/publish ostaju 7.3–7.8.

**Acceptance 7.2: FINAL LOCKED — odobreno 2026-10-11.** Release build, targeted domain/API i stvarni
SQL migration/concurrency/integrity testovi, architecture, EF drift/idempotent script,
frontend test/lint/typecheck/build, Docker health/non-root, dependency audit i canonical
desktop/mobile visual gate odobreni su bez dodatnih promjena business/UI contracta.
## 7.3 Core content elements — FINAL LOCKED

**Implementirano 2026-10-16:** Presentation Editor podržava version-bound `TEXT`, `IMAGE`,
`SHAPE` i `TABLE` elemente sa zatvorenim v1 payload registryjem, logical-canvas geometryjem,
contiguous z-indexom, document rowversion concurrencyjem i Draft-only SQL zaštitom. Private
PNG/JPEG/WebP asset prolazi signature/size validaciju, quarantine, stvarni fail-closed malware
scan i Clean promote; storage interni podaci nisu dio API-ja. Contract:
`PRESENTATION_CORE_ELEMENTS.md`.

Owner-only API i responsive canonical P3 editor omogućuju persisted create/update/delete,
image upload/read, property editing i layer selection. Slide duplicate klonira elemente, a
Material restore kopira elemente i assete u novu version boundary. Teaching elementi, Quick
Check/Knowledge mapping, autosave i preview/publish ostaju 7.4–7.8. Stvarni desktop/mobile
evidence nalazi se u `visual-acceptance/phase-7.3/`.

**Acceptance 7.3: FINAL LOCKED — odobreno 2026-10-16.** Release build, targeted
domain/API/security, stvarni SQL migration/integrity, EF drift/idempotent script, architecture,
frontend i canonical desktop/mobile gate odobreni su bez dodatnih promjena business/UI
contracta.
## 7.4 Teaching-specific elements — FINAL LOCKED

**Implementirano 2026-10-16:** Presentation Editor podržava version-bound `RULE`, `EXAMPLE`,
`VOCABULARY`, instructional `QUESTION`, private MP4 `VIDEO` i private MP3 `AUDIO` elemente.
Zatvoreni v1 payload registry ne dopušta HTML, arbitrary URL ni assessable/scoring polja.
AUDIO je zaključan na `.mp3`/`audio/mpeg`, 25 MiB, structural MPEG/optional ID3v2 provjeru i
`autoplay = false`. Media upload ponovno koristi private quarantine → fail-closed ClamAV →
Clean pipeline, a SQL štiti same-version Clean asset i podudaranje kinda. Contract:
`PRESENTATION_TEACHING_ELEMENTS.md`.

**Acceptance 7.4: FINAL LOCKED — odobreno 2026-10-18.** Release build, targeted payload/media/API i
SQL integrity testovi, frontend lint/typecheck/build/test te minimalni desktop/mobile visual
gate dokumentirani su u Phase 7.4 summaryju. Full regression, dependency audit i Docker
infrastructure validation su N/A jer Phase 7.4 ne mijenja njihove zaključane granice.
Quick Check, Knowledge mapping, autosave i preview/publish nisu dio ove faze.
## 7.5 Interactive question / Quick Check — FINAL LOCKED

**Implementirano 2026-10-20:** Presentation Editor podržava atomski version-bound
single-choice `QUICK_CHECK`: stabilni AssessableTask, exact same-MaterialVersion
`AssessableTaskVersion`, 2–8 server-keyed odgovora, jedan correct answer, Difficulty 1–5,
EvidenceType i fiksni `MaxPoints = 1`. Teacher-only create/update koriste CSRF, postojeći
rate limit, owner scope i document rowversion. SQL `51246/51247` štiti authoring snapshot i
element/task podudaranje. Contract: `PRESENTATION_QUICK_CHECK.md`.

**Acceptance 7.5: FINAL LOCKED — odobreno 2026-10-20.** Targeted domain/API/security, stvarni SQL
migration/integrity, frontend i minimalni canonical desktop/mobile gate dokumentirani su u
Phase 7.5 summaryju. Knowledge mapping, autosave, preview/publish, StudentAttempt i Evidence
nisu dio ove faze.
## 7.6 Knowledge Component mapping per question — FINAL LOCKED

**Implementirano 2026-10-21:** Quick Check property panel sada uređuje exact
`AssessableTaskVersionKnowledgeComponent` mapping. Novi owner-scoped katalog vraća samo
`Published + Active + leaf` kandidate uz bounded search/pagination; selected zapisi prikazuju
KnowledgeArea i exact KnowledgeModel code/version. Backend ponovno provjerava leaf/status,
čuva postojeće Retired/Deprecated povijesne reference i atomski sprema cijeli mapping set pod
document rowversionom. Contract: `PRESENTATION_KNOWLEDGE_MAPPING.md`.

**Acceptance 7.6: FINAL LOCKED — odobreno 2026-10-21.** Release build, targeted API/security,
stvarni SQL query/atomic mapping, frontend i minimalni canonical desktop/mobile gateovi
prolaze. Full regression, dependency audit i Docker infrastructure validation su N/A prema
STRICT VALIDATION BUDGET-u jer shared granice, dependency graph i infrastruktura nisu
promijenjeni. Autosave, preview/publish, AI mapping, Attempt i Evidence nisu dio ove faze.
## 7.7 Autosave/version safety — FINAL LOCKED

**Implementirano 2026-10-23:** valjane element promjene automatski se spremaju nakon 800 ms
debouncea kroz postojeće typed write endpointove i aktualni document rowversion. Manualni
`Spremi nacrt` koristi isti flow. Editor prikazuje saved/dirty/saving/error/conflict stanje,
čuva tab-scoped recovery snapshot, upozorava pri napuštanju s nespremljenim unosom i pri
`409` sukobu ne radi last-write-wins nego zadržava lokalni unos do eksplicitnog reloada.
Contract: `PRESENTATION_AUTOSAVE_VERSION_SAFETY.md`.

**Acceptance 7.7: FINAL LOCKED.** Targeted frontend 9/9, lint, TypeScript i
production build prolaze. Minimalni stvarni visual gate prolazi s jednim desktop
1536×1024 i jednim mobile 390×844 viewportom, stvarnim Teacher loginom, aktualnim API-jem i
Docker SQL-om, vidljivim spremljenim autosave statusom, bez document overflowa, capture
writeova ili browser/page grešaka. Full regression, dependency audit, backend/SQL i Docker
infrastructure gateovi su N/A jer faza ne mijenja njihove zaključane granice.
## 7.8 Preview & save flow — FINAL LOCKED

**Implementirano 2026-10-24:** owner-scoped review prikazuje stvarne version-bound metadata,
pedagoške reference, spremljene slajdove i content counts. Publish ponovno provjerava graph,
oba rowversion authorityja, Quick Check mapping i Clean assete, generira deterministički
private `application/vnd.plus5.presentation+zip` package te u serializable transakciji
supersedea prethodnu Active verziju i aktivira Draft. Contract:
`PRESENTATION_PREVIEW_SAVE.md`.

**Acceptance 7.8: FINAL LOCKED — odobreno 2026-10-24.** Backend/API/storage targeted 21/21,
frontend 2/2, Release build, targeted format, lint, TypeScript i production build prolaze.
Stvarni review → package → publish runtime i minimalni canonical desktop/mobile gate prolaze
bez globalnog overflowa, capture writeova ili browser/page grešaka. Full regression,
dependency audit, SQL/migration/architecture i Docker infrastructure validacija su N/A prema
STRICT VALIDATION BUDGET-u; dependency graph, schema i infrastruktura nisu promijenjeni.
## 7.9 AI assistance — FINAL LOCKED

**Implementirano 2026-10-25:** optional/default-disabled OpenAI Responses adapter iza
provider-neutralnog porta, canonical `gpt-6.1-sol` na EU endpointu, `store=false`, bounded
server-owned prompt/context, strict structured output i četiri suggestion use casea. Svaki
rezultat ostaje Pending dok Teacher eksplicitno ne prihvati, uredi ili odbije; server ponovno
provjerava ownership, rowversion i domenska pravila prije typed canonical writea. Student,
Evidence, binary, provider-tool i publish pristup su zabranjeni. Contract:
`PRESENTATION_AI_ASSISTANCE.md`.

AI je defaultno isključen, nema automatskih provider poziva, dodatnog troška ni naplate u
aplikaciji; ručni editor uvijek radi. Samo deployment owner može ga uključiti serverskom
konfiguracijom i vlastitim API ključem.

**Acceptance 7.9: FINAL LOCKED.** Targeted provider/domain/API, stvarni SQL
migration/lifecycle, frontend, Release build, EF drift, format/lint/typecheck/build i minimalni
stvarni desktop/mobile visual gate prolaze. Novi provider-neutral dependency smjer je ispravan;
globalni architecture suite ostaje 3/4 zbog ranijeg Phase 7.5 `EvidenceType` contracta koji
7.9 ne mijenja. Live paid provider poziv, full regression, dependency audit i ponovna Docker
infrastructure certifikacija su N/A prema STRICT VALIDATION BUDGET-u.

---

# PHASE 8 — Teacher Dashboard

## 8.1 Dashboard read model/API — FINAL LOCKED

**Implementirano 2026-10-25:** Teacher-only `GET /api/v1/dashboard` vraća owner-scoped
današnje termine u `Europe/Zagreb`, prvi budući Scheduled termin te pošten nearhivirani
Student status summary. Session projekcija nosi samo postojeći Student/Group, razred,
Program, title, location/online, status i participant kontekst. Lesson Plan, Board,
notification/message/activity, homework, finance, recently-used Material i ukupni readiness
podaci nisu simulirani prije svojih contracta. Contract: `TEACHER_DASHBOARD_READ_MODEL.md`.

**Acceptance 8.1: FINAL LOCKED.** Backend Release build, targeted query/API/auth
3/3 i targeted format prolaze. SQL, frontend/visual, full regression, dependency audit i
Docker infrastructure validation su N/A prema STRICT VALIDATION BUDGET-u jer nema schema,
UI, dependency ni infrastructure promjene.

## 8.2 Screen 1.1 Teacher dashboard — FINAL LOCKED

**Implementirano 2026-10-26:** `/` sada prikazuje stvarni Teacher Radni stol nad zaključanim
8.1 read modelom: canonical quick actions, današnji raspored, sljedeći sat i nearhivirani
Student status pregled. Dostupne akcije vode na postojeće Students, Schedule i Materials
routeove; poruke, homework, test/ispit, financije, Lesson Plan i pokretanje sata ostaju jasno
disabled dok njihovi contracti ne postoje. Loading, error/retry i poštena empty stanja ne
izmišljaju podatke. Desktop/mobile visual evidence koristi stvarni login, API i SQL te nema
document overflow ni browser/page greške. Contract: `TEACHER_DASHBOARD_SCREEN.md`.

**Acceptance 8.2: FINAL LOCKED.** Targeted frontend 8/8, lint, typecheck i
production build prolaze. Targeted backend korekcija 8.1 SQL Server projekcije prolazi build
bez warninga i dashboard testove 3/3; stvarni API vraća HTTP 200. Minimalni canonical visual
gate 1536×1024 i 390×844 prolazi. Full regression, dependency audit i Docker infrastructure
validation su N/A prema STRICT VALIDATION BUDGET-u.

---

# PHASE 9 — Lesson Builder

## 9.0 Detailed specification 5.1–5.6 and KB-001–KB-025 — DOCUMENTED / DRAFT GATES
Source: `source_specs/5.0_Priprema_sata_Lesson_Builder.md` i 5.1–5.6 screen specovi.

## 9.1 Lesson Plan Activity and Knowledge Block formal domain contract — FINAL LOCKED

**Dizajnirano 2026-10-30:** zaključani su stabilni `LessonPlan` root i immutable versioned
snapshoti, `Student XOR Group` participant kontekst, optional same-context Session,
Draft/Ready/Superseded lifecycle, restore/edit kroz novi Draft, root/version optimistic
concurrency te owner-scoped archive bez hard deletea. `ActivityTemplateVersion` se kopira u
konkretni `LessonActivity` snapshot; budući `LessonSessionActivity` ostaje Phase 10.

Knowledge Block je opcionalna versioned pedagoška klasifikacija, a nije
`KnowledgeComponent`, template ni aktivnost i ne mapira automatski znanje. LessonActivity
čuva contiguous redoslijed, trajanje 1–480, instructional KC veze te exact
`MaterialVersion`/`AssessableTaskVersion` reference. Planirani Quick Check nije Attempt ni
Evidence. Contract: `LESSON_BUILDER_DOMAIN.md`; odluka: ADR-0028.

**Acceptance 9.1: FINAL LOCKED — odobreno 2026-10-30.** Formalni lifecycle, versioning, ownership,
participant/session, concurrency, activity/template/KB, Knowledge, Material/Task i
Attempt/Evidence boundaryji dokumentirani su bez runtime/schema scopea. `git diff --check`
prolazi; build/test/SQL/frontend/visual i dependency audit su N/A za DOCS_ONLY fazu.
## 9.2 AI input privacy explainability confirmation and audit contract — FINAL LOCKED

**Dizajnirano 2026-10-30:** Lesson Builder AI je defaultno isključen provider-neutralni
suggestion servis nad OpenAI Responses API-jem, modelom `gpt-6.1-sol`, EU endpointom i
`store=false`. Samo eksplicitna Teacher akcija smije napraviti bounded, stateless request;
tools/web/file/computer, provider memory, binaryji i obavezna/in-app naplata su zabranjeni.

Server-side context builder uklanja Student/Guardian PII i sensitive/free-form podatke,
agregira relevantni canonical readiness/Evidence/lesson/homework kontekst te za group flow
koristi request-local pseudonime bez cross-student leakagea. Structured suggestion zahtijeva
explainability, provenance, moderation i Teacher Accept/Edit/Reject; regenerate stvara novi
suggestion, a undo je normalni rowversion-safe canonical write. Lokalno preference learning
je Teacher-only, opt-in i resettable, bez Student memoryja ili provider traininga. Contract:
`LESSON_BUILDER_AI.md`; odluka: ADR-0029.

**Acceptance 9.2: FINAL LOCKED — odobreno 2026-10-30.** Provider/cost, privacy/minimization, group
fairness, retention, explainability, confirmation, concurrency, moderation, local feedback,
audit i operational granice dokumentirane su bez runtime/provider/schema scopea. `git diff
--check` prolazi; build/test/SQL/frontend/visual i dependency audit su N/A za DOCS_ONLY fazu.
## 9.3 Versioned KB-001–KB-025 catalog and applicability rules — FINAL LOCKED

**Dizajnirano 2026-10-30:** svih 25 KB codeova zaključani su kao immutable System-owned
stable roots s versioned Draft/Published/Retired snapshotima. KB-001–KB-005 početno su
Published v1, a KB-006–KB-025 Draft v1 i nisu selectable/AI candidates. LessonActivity i
ActivityTemplateVersion koriste optional exact KnowledgeBlockVersion; jedan activity ima
najviše jedan primary KB, dok KC mapping ostaje zaseban M:N.

Typed deterministic applicability odvaja hard eligibility od recommendation/warning pravila,
koristi tri-state missing semantiku i stable reason codeove. Duration envelope daje guidance,
a ručni LessonActivity duration ostaje canonical. Sequence ne radi silent reorder; KB-024/025
smiju biti Composite uz acyclic parent/child graph, dubinu najviše 2 i child-duration Ready
invariant. Phase 9.2 privacy ima prednost nad legacy KB draftovima. Contract:
`KNOWLEDGE_BLOCK_CATALOG.md`; odluka: ADR-0030.

**Acceptance 9.3: FINAL LOCKED — odobreno 2026-10-30.** Roster/maturity, ownership, code/version
lifecycle, exact references, duration, typed applicability, sequence/composition,
privacy-precedence, catalog deployment i historical-readability granice dokumentirane su bez
runtime/schema/seed scopea. `git diff --check` prolazi; build/test/SQL/frontend/visual i
dependency audit su N/A za DOCS_ONLY fazu.
## 9.4 Goal selection — FINAL LOCKED

**Implementirano 2026-10-31:** Teacher-only Screen 5.1 na `/lesson-plans` sada odabire točno
jednog owner-scoped Studenta ili Grupu, opcionalni budući Session istog konteksta, obavezni
goal do 300 znakova i 1–50 Active Knowledge Componenta iz Published modela. Atomarni create
stvara `LessonPlan`, Draft verziju 1 i exact KC mappinge; SQL constrainti/triggeri štite
participant XOR, owner/session kontekst, version/current-ready i snapshot/mapping
immutability. AI ostaje default-disabled bez provider poziva i bez dodatne naplate.

**Acceptance 9.4: FINAL LOCKED — odobreno 2026-10-31.** Release build prolazi bez warninga, targeted
backend/SQL 4/4, architecture 4/4, frontend 2/2 uz lint/typecheck/build te stvarni canonical
desktop/mobile visual gate prolaze. Full regression, dependency audit i Docker infrastructure
validation su N/A prema STRICT VALIDATION BUDGET-u. Contract:
`LESSON_BUILDER_GOAL_SELECTION.md`.
## 9.5 Suggested lesson structure timeline and balance check — FINAL LOCKED

**Implementirano 2026-11-01:** `/lesson-plans/:lessonPlanId/structure` prikazuje no-cost
`SYSTEM_BASELINE_V1` preview, target duration snapshot, pet determinističkih aktivnosti,
exact KC pokrivenost, šest statusnih balance područja i odvojeni broj dostupnih Material
kandidata. Eksplicitni Apply atomarno stvara canonical aktivnosti i mappinge nad praznim
Draftom uz owner scope, CSRF i optimistic concurrency. Migration-deployed KB-001–KB-025
katalog drži 001–005 Published v1, a 006–025 Draft v1; KB-006 se ne koristi kao lažna
provjera razumijevanja. AI/provider/naplata, Material attachment, editor i Evidence nisu
uvedeni. Contract: `LESSON_BUILDER_TIMELINE_BALANCE.md`; odluka: ADR-0031.

**Acceptance 9.5: FINAL LOCKED — odobreno 2026-11-03.** Targeted backend/SQL/frontend, architecture,
release build i minimalni stvarni desktop/mobile visual gate dokumentirani su u Phase 9.5
summaryju. Full regression, dependency audit i Docker infrastructure validation su N/A prema
STRICT VALIDATION BUDGET-u.
## 9.6 Lesson Plan editor and immutable material-version attachment — FINAL LOCKED

**Implementirano 2026-11-04:** `/lesson-plans/:lessonPlanId/editor` prikazuje owner-scoped
Screen 5.3 nad postojećim Draft activity graphom te omogućuje search i attach/detach exact
`MaterialVersion`. Novi attachment dopušta samo current Active/Clean owner ili Shared+Use
verziju; historical exact referenca ostaje pinned bez auto-upgradea. Writeovi koriste CSRF,
serializable transakciju i parent rowversion, a SQL triggeri `51320–51321` štite Draft i
access/lifecycle granice. Material relevance ostaje objašnjivi status, bez readiness scorea,
AI/provider poziva ili naplate. Contract: `LESSON_PLAN_EDITOR_MATERIAL_ATTACHMENTS.md`.

**Acceptance 9.6: FINAL LOCKED — odobreno 2026-11-04.** Release build, targeted backend/SQL/frontend,
EF drift/idempotent script, architecture i minimalni stvarni desktop/mobile visual gate
prolaze. Full regression, dependency audit i Docker infrastructure validation su N/A prema
STRICT VALIDATION BUDGET-u.
## 9.7 Activity / Knowledge Block selection — FINAL LOCKED

**Implementirano 2026-11-06:** `/lesson-plans/:lessonPlanId/activity-selection` prikazuje
owner-scoped current Published/Active Knowledge Blockove uz participant/homework hard
eligibility, bounded search i duration filter. Eksplicitni Add uz CSRF i parent rowversion u
serializable transakciji dodaje server-authoritative aktivnost na kraj Draft timelinea i
preslikava trenutačne plan KC mappinge. Duplicate tip ostaje dopušten uz upozorenje; ne postoji
lažni ActivityTemplate katalog. Contract: `LESSON_ACTIVITY_KNOWLEDGE_BLOCK_SELECTION.md`.

**Acceptance 9.7: FINAL LOCKED — odobreno 2026-11-06.** Release build, targeted backend/frontend,
architecture, stvarni SQL runtime i minimalni desktop/mobile visual gate prolaze. Full
regression, dependency audit i Docker infrastructure validation su N/A prema STRICT
VALIDATION BUDGET-u.
## 9.8 Lesson Activity detail/edit and regeneration — FINAL LOCKED

**Implementirano 2026-11-07:** `/lesson-plans/:lessonPlanId/activities/:activityId` prikazuje
owner-scoped Screen 5.5 i omogućuje rowversion-safe manualni edit, activity KC subset, deep
duplicate, Draft-only delete i atomarni contiguous reorder. Default-disabled AI suggestion
smije predložiti samo šest zaključanih content/work-mode polja; Notes, trajanje, Purpose,
KB/KC, materijali/taskovi, redoslijed i Board flags ostaju authority manualnog Draft graph-a.
Nema automatskih provider poziva, PLUS 5 AI billing/credits ni in-app naplate. Contract:
`LESSON_ACTIVITY_DETAIL_EDITING_AI.md`; odluka: ADR-0032.

**Acceptance 9.8: FINAL LOCKED — odobreno 2026-11-07.** Release build, targeted backend 6/6,
stvarni SQL migration/backfill/trigger 1/1, EF model drift, architecture 4/4, frontend
targeted 4/4, lint/typecheck/build i minimalni desktop/mobile visual gate prolaze. Full
regression i dependency audit su N/A prema STRICT VALIDATION BUDGET-u. Compose konfiguracija
je valjana; puni image build nije phase gate i zasebno je zabilježen postojeći dependency
advisory maintenance finding koji nije uveden diffom.
## 9.9 Confirmed Lesson Plan / ready state — FINAL LOCKED

**Gate:** Phase 9.1 domain, Phase 9.2 AI/privacy, Phase 9.3 KB catalog, Phase 9.4
goal-selection runtime, Phase 9.5 structure/timeline runtime i Phase 9.6 editor/material
attachment runtime i Phase 9.7 Activity / Knowledge Block selection su FINAL LOCKED. Phase
9.8 je FINAL LOCKED. Phase 9.9 implementira owner-scoped potvrdu cijelog Draft grapha,
atomarni `Draft → Ready` / prethodni `Ready → Superseded`, `CurrentReadyVersionId`, SQL
integrity guard, immutable Ready snapshot i deep-clone Ready → novi Draft za naknadno
uređivanje. `/lesson-plans/:lessonPlanId/confirmation` prikazuje canonical pregled, a Board
CTA ostaje disabled do Phase 10. Planiranje ne stvara `LessonSession`, `Attempt`,
`EvidenceEvent` niti mijenja Knowledge Model.

**Acceptance 9.9: FINAL LOCKED — odobreno 2026-11-13.** Release build, targeted backend 4/4 sa
stvarnim SQL migration/lifecycle testovima, EF model drift/idempotent script, architecture
4/4, frontend targeted 4/4, lint/typecheck/build i minimalni desktop/mobile visual gate
prolaze. Full regression, dependency audit i Docker infrastructure validation su N/A prema
STRICT VALIDATION BUDGET-u; dependency graph, Dockerfile, Compose i runtime identity nisu
promijenjeni.

---

# PHASE 10 — PLUS 5 Board / Live Lesson

## 10.0 Detailed specification 6.1–6.5 — DOCUMENTED
Source: `source_specs/6.0_PLUS5_Ploca.md` i 6.1–6.5 runtime specovi.

## 10.1 Teacher board and Lesson Session lifecycle — FINAL LOCKED

**Canonical contract:** `LESSON_SESSION_RUNTIME.md`; ADR-0033. Zaključani su exact Ready
version anchoring, multi-active owner-scoped recovery, atomic calendar start, runtime
activity materialization, idempotent committed-save i revision concurrency. Phase 10.1 ne
implementira activity execution, Attempt/Evidence, live diagnostic, summary ni closure.

**Dovršeno 2026-11-19:** implementirani su exact Ready-version `LessonSession` aggregate,
atomarni scheduled/unscheduled start, owner-scoped recovery, Pending runtime timeline,
exact MaterialVersion/AssessableTaskVersion reference, committed operation ledger, revision
concurrency i Teacher Board na `/board`. Ciljani backend i stvarni SQL testovi 7/7,
architecture 4/4, frontend 4/4, Release build, EF drift/idempotent script,
lint/typecheck/build te desktop/mobile visual acceptance prolaze.

**Acceptance 10.1: FINAL LOCKED — odobreno 2026-11-19.** Start i retry su idempotentni, calendar
sync i runtime materialization su atomski, stale mutation vraća konflikt, recovery read ne
mijenja stanje, a Phase 10.2–10.5 funkcije ostaju jasno odgođene.
## 10.2 Universal activity runtime and Attempt capture — FINAL LOCKED

**Canonical contract:** `UNIVERSAL_ACTIVITY_RUNTIME.md`; ADR-0034. V1 je Teacher-mediated i
teacher-led, s jednim procjenjivim `SINGLE_CHOICE_QUICK_CHECK` rendererom, individualnim
participant progressom, kontroliranim activity lifecycleom, append-only material usage
poviješću i immutable idempotentnim Attemptima. Attempt ne emitira EvidenceEvent.

**Acceptance 10.2: FINAL LOCKED — SA odobreno 2026-11-29.** Ciljani backend 4/4
(tri stvarna SQL testa), Architecture 4/4 i Frontend 5/5. Lokalni upgrade, EF provjere i
desktop/mobile prikaz aktivne aktivnosti prolaze. Quick Check je provjeren ciljanim SQL
i frontend testovima. SA prihvaćanje temelji se na dostavljenoj dokumentaciji i prijavljenoj
validaciji. Novi produkcijski deployment ostaje blokiran zasebnim nalazom
`SEC-MAINT-001`. Dokazi su u `summaries/PHASE_10.2_UNIVERSAL_ACTIVITY_RUNTIME_SUMMARY.md`.

## 10.3 Live student diagnostic — FINAL LOCKED

SA odluke od 2026-11-29 integrirane su u `LIVE_STUDENT_DIAGNOSTIC.md` i ADR-0035.
Contract pokriva jedan autorizirani participant, aktivnosti istog sata, točne verzije,
izvorni i efektivni odgovor, Deferred redakciju na serveru i konzervativni signal
poteškoće. Izvorni DOCX i canonical PNG ekrana 6.3 provjereni su. SA dokumentacijski
gate prošao je 2026-11-29. Odobrenje za implementaciju uključuje TECH-10.3-01 i TECH-10.3-02.

**Acceptance 10.3: FINAL LOCKED — SA odobreno 2026-11-29.** SA je prihvatio
kompatibilnost contracta i postojeće dokaze prema STRICT VALIDATION BUDGET-u.
Ciljani API, stvarni SQL, frontend i desktop/mobile visual acceptance prošli su. Dokazi su u
`summaries/PHASE_10.3_LIVE_STUDENT_DIAGNOSTIC_SUMMARY.md` i `visual-acceptance/phase-10.3/`.

## 10.4 Live lesson summary and plan-vs-executed view — FINAL LOCKED

**Canonical contract:** [LIVE_LESSON_SUMMARY.md](LIVE_LESSON_SUMMARY.md), ADR-0036.
SA je 2026-12-11 odobrio svih pet odluka o usporedbi plana i izvedbe, djelomičnim
aktivnostima, operativnoj točnosti, grupnim rezultatima i povijesti materijala.
Sažetak je read-only. Evidence, Mastery i završetak sata ostaju u zasebnim contractima.

**Documentation gate:** PASSED — SA odobrio implementaciju 2026-12-11.

**Acceptance 10.4: FINAL LOCKED — SA odobreno 2026-12-11.** Ciljani backend, stvarni SQL Server,
architecture, frontend i vizualni gate prošli su. Dokazi su u [rezimeu faze](summaries/PHASE_10.4_LIVE_LESSON_SUMMARY.md)
i [visual acceptance](visual-acceptance/phase-10.4/README.md).

## 10.5 Lesson closure, Evidence finalization and follow-up — FINAL LOCKED

**Canonical contract:** [LESSON_CLOSURE.md](LESSON_CLOSURE.md), ADR-0037.
Odluke od 2026-12-13 pokrivaju eksplicitni završetak, atomsku Evidence finalizaciju
i kalendarski `Held`, auditirani void, završne bilješke, tekstualni prijedlog domaće
zadaće i follow-up. Povijesni prikaz 7.1/7.2 pripada Phase 11.

**SA dokumentacijski review:** prihvaćen 2026-12-13. Odobren je tehnički preduvjet
TECH-10.5-01–03 za eksplicitno vlasništvo SQL transakcije, Evidence i recalculation.
**Technical gate: PASSED.** SA je prihvatio dokaze za sva tri uvjeta i odobrio punu implementaciju.
[Rezime tehničkog gatea](summaries/PHASE_10.5_EVIDENCE_TRANSACTION_GATE_SUMMARY.md).

**Acceptance 10.5: FINAL LOCKED — SA odobreno 2026-12-14.** SA je prihvatio dokumentaciju
i prijavljene dokaze za backend, stvarni SQL Server, architecture, frontend, EF migraciju
i desktop/mobile visual acceptance. Evidence transaction gate je zatvoren. `SEC-MAINT-001`
ostaje zaseban blocker za novi produkcijski deployment. Dokazi su u [rezimeu faze](summaries/PHASE_10.5_LESSON_CLOSURE_SUMMARY.md)
i [visual acceptance](visual-acceptance/phase-10.5/README.md).

---

# PHASE 11 — Session History — FUNCTIONALLY COMPLETE

## 11.0 Detailed specification 7.1–7.2 — DOCUMENTED
Izvori: [7.1 Povijest sati](source_specs/7.1_Povijest_sati.md) i
[7.2 Detalj održanog sata](source_specs/7.2_Detalj_odrzanog_sata.md).

## 11.1 Completed Lesson Session history list — FINAL LOCKED

**7.1:** owner-scoped kronologija dovršenih i označenih poništenih sati, pretraga,
filtri, paginacija i ulaz u detalj iz globalnog, učeničkog ili grupnog konteksta.

**Acceptance 11.1: FINAL LOCKED — SA odobreno 2026-12-14.** Prošli su Release, ciljani backend i stvarni SQL,
architecture, frontend i 1536×1024 / 390×844 visual acceptance. [Rezime](summaries/PHASE_11.1_LESSON_HISTORY_LIST_SUMMARY.md)
i [vizualni dokazi](visual-acceptance/phase-11.1/README.md).

## 11.2 Completed lesson historical detail — FINAL LOCKED

**7.2:** read-only exact Ready plan i izvedba, verzije materijala i zadataka,
Attempts i ispravci uz Deferred zaštitu, Evidence lineage i audit poništavanja.

**Acceptance 11.2: FINAL LOCKED — SA odobreno 2026-12-19.** SA je prihvatio dokumentaciju,
prijavljene rezultate za Release build, ciljani API, stvarni SQL, architecture i frontend te
1536×1024 / 390×844 visual acceptance. [Rezime](summaries/PHASE_11.2_LESSON_HISTORY_DETAIL_SUMMARY.md) ·
[Vizualni dokazi](visual-acceptance/phase-11.2/README.md).

**SA dokumentacijski gate prošao 2026-12-14.** [Canonical contract](SESSION_HISTORY.md) i
[ADR-0038](DECISION_LOG.md#adr-0038--read-only-session-history-and-historical-provenance)
bilježe odluke SA-11-01–05 i tehničko pravilo TECH-11-01 za vremenske zone i DST.
11.2 koristi exact Evidence/KC povijest. Povijesni Mastery prije/nakon čeka zaseban contract.

---

# PHASE 12 — Homework

## 12.0 Detailed specification 8.1–8.3 — DOCUMENTED
## 12.1 Homework overview and operational queues — FINAL LOCKED

**8.1:** operativni pregled domaćih zadaća učitelja, pretraga i filtri, napredak po dodjeli,
redovi za pregled i kašnjenje te Brzi pregled i rokovi.

**Dokumentacijski gate:** [Contract](HOMEWORK_OVERVIEW.md), [Accepted ADR-0039](DECISION_LOG.md#adr-0039--homework-overview-and-operational-queues) i [SA-12-01–07](OPEN_QUESTIONS.md#phase-121--pregled-domacih-zadaca) odobravaju minimalnu SQL migraciju i Teacher read-only pregled. IMPLEMENTATION APPROVED / SA DOCUMENTATION GATE PASSED → DOCUMENTATION GATE PASSED. Prijedlog iz završetka sata ostaje tekst.

**Acceptance 12.1: FINAL LOCKED — SA odobreno 2026-12-29.** [Sažetak](summaries/PHASE_12.1_HOMEWORK_OVERVIEW_SUMMARY.md) i [vizualna provjera](visual-acceptance/phase-12.1/README.md). [MIG-12.1-01](visual-acceptance/phase-12.1/MIG-12.1-01.md) — stvarna idempotentna EF CLI skripta prošla je dvaput na istoj bazi od prazne sheme do 33 migracije i 47 aktivnih triggera. Usporedba s MigrateAsync 47/47 nakon normalizacije formatiranja. SA je prihvatio SQL integraciju. Potvrđena je provjera punog SQL teksta za 37 definicija triggera i jedan backfill. [Integrirani diff](visual-acceptance/phase-12.1/MIG-12.1-01.patch) prihvaćen. **MIG-12.1-01 — CLOSED / SA ACCEPTED.**

## 12.2 Homework Assignment Creation & Editing (8.2) — FINAL LOCKED

**SA ugovor:** [G1–G7](OPEN_QUESTIONS.md#phase-122--homework-assignment-creation--editing) odobreni su i uneseni u
[kanonski dokument 8.2](HOMEWORK_ASSIGNMENT_EDITING.md) i [Accepted ADR-0040](DECISION_LOG.md#adr-0040--homework-assignment-creation-and-editing).
Zaključani [12.1](HOMEWORK_OVERVIEW.md) ostaje temelj. Dodaju se privatni nacrt, dupliciranje,
pregled i atomska dodjela, fiksni primatelji, točne verzije i promjena aktivnog roka uz audit.
Aktivacija zaključava sadržaj i primatelje. MIG-12.1-01 ostaje zatvoren.

**Acceptance 12.2: FINAL LOCKED — SA odobreno 2026-12-30.** ADR-0040 i G1–G7 zadovoljeni. SA je prihvatio [implementacijski sažetak i SQL dokaze](summaries/PHASE_12.2_HOMEWORK_ASSIGNMENT_EDITING_SUMMARY.md) te [vizualne dokaze](visual-acceptance/phase-12.2/README.md).

## 12.3 Homework Submission, Review & Grading (8.3) — DOCUMENTATION GATE OPEN

**SA 2026-12-30.** Prije implementacije potreban je zaseban SA pregled [otvorenih odluka](OPEN_QUESTIONS.md#phase-123--homework-submission-review--grading). Polazište su prazni identiteti predaja iz 12.2, zaključani sadržaj i povijest rokova. Zatvaranje ili otkazivanje čuva povijesne predaje, pokušaje i Evidence. Digitalni pristup učenika, obavijesti i automatsko stvaranje Evidencea zahtijevaju posebno odobrenje.

---

# PHASE 13 — Messaging

## 13.0 Detailed specification 9.1–9.2 — DOCUMENTED
## 13.1 Inbox, sent, archived and draft conversations — TODO
## 13.2 Conversation detail, composer, attachments and Context Links — TODO

**Gate:** zaključati participants/permissions, private replies na broadcast, attachments, retention, delivery, read state i abuse/privacy contract. AI smije predložiti draft, ali ne smije automatski poslati poruku.

---

# PHASE 14 — Reports

## 14.0 Detailed specification 10.1–10.9 — DOCUMENTED
## 14.1 Reports overview and Student/Group selection — TODO
## 14.2 Student report overview with Period Context — TODO
## 14.3 Knowledge analysis — TODO
## 14.4 Activity timeline analysis — TODO
## 14.5 Task, Attempt and result analysis — TODO
## 14.6 Completed-session analysis — TODO
## 14.7 Engagement and behavior analysis — TODO
## 14.8 Parent-report draft, section selection and export preview — TODO
## 14.9 Parent-report review, immutable Report Snapshot and messaging handoff — TODO

**Gate:** zaključati izvore podataka, metric definitions, confidence/insufficient-data behavior, privacy, export/PDF i immutable `ReportSnapshot` contract. Knowledge, Engagement i Assessment Readiness ne smiju se svesti na jednu metriku.

---

# PHASE 15 — Finance

## 15.0 Detailed specification 11.1–11.3 — DOCUMENTED
## 15.1 Finance overview, trends and opportunity suggestions — TODO
## 15.2 Completed sessions, financial entries and payment status — TODO
## 15.3 Financial detail, adjustment, void and audit trail — TODO

**Gate:** formalno zaključati internal-ledger naspram invoice/payment/tax/fiscalization scopea, valutu i money precision, group per-Student payment semantics te permissions/audit. Održani sat može stvoriti stavku, ali se financijska povijest ne briše tiho; poslovne prijedloge potvrđuje Teacher.

---

# PHASE 16 — Settings, Notifications & Profile

## 16.0 Detailed specification 12.x–14.x — DOCUMENTED
## 16.1 General / Teacher settings — TODO
## 16.2 Teaching and Group preferences — TODO
## 16.3 Assessment, attendance and homework rules — TODO
## 16.4 Pricing and business rules — TODO
## 16.5 Notification preferences and channel policy — TODO
## 16.6 Privacy, security and data controls — TODO
## 16.7 Settings single-source-of-truth audit and MVP boundary — BLOCKED
## 16.8 Notification center and event/read-resolved model — TODO
## 16.9 User menu and Teacher profile — TODO
## 16.10 Account/security UI — TODO

**Gate:** završiti audit postavki 12.1–12.7 tako da svaka odluka ima jedan source of truth; zaključati notification event/delivery/retention contract. `Message` nije `Notification`, a read notification ne rješava povezani poslovni događaj. Auth funkcije ostaju podređene zaključanim Phase 1.6 contractima; budući MFA/2FA ili novi account tipovi zahtijevaju zasebnu odluku.

---

# PHASE 17 — Student Application and Cross Role Foundation

Novi student-facing source dokumentira 44 detaljna ekrana, ali nije dozvola za implementaciju bez
novog account/authorization i parental-consent contracta. Teacher i Student koriste iste
canonical business entitete; ne stvaraju se paralelni modeli po ulozi.

## 17.0 Student screen/source audit and final 1.1 home specification — TODO
## 17.1 Student/Guardian identity minor consent and permissions architecture — BLOCKED
## 17.2 Student–Teacher relationship lifecycle and data visibility — BLOCKED
## 17.3 Student shell profile settings account and notification center — BLOCKED until 17.1
## 17.4 Student home 1.1 — BLOCKED until 17.0–17.3
## 17.5 Self study 2.1–2.8 — BLOCKED until Knowledge/Evidence and content contracts
## 17.6 My lessons 3.1–3.7 and Student live board — BLOCKED until Lesson Session and real-time authorization
## 17.7 Student homework 4.1–4.6 — BLOCKED until Homework participant contract
## 17.8 Help booking and Teacher discovery 5.1–5.6 / 7.1–7.4 — BLOCKED
## 17.9 Student progress 6.1–6.5 — BLOCKED until Knowledge/Evidence definitions
## 17.10 Student messages 8.1–8.2 — BLOCKED until cross-role messaging/moderation contract
## 17.11 Guardian/payment/subscription implementation boundary — BLOCKED
## 17.12 Cross-role end-to-end privacy accessibility and visual acceptance — TODO after implementation

Obavezni otvoreni gateovi: P-01, BR-ST-01, BR-PAY-01, BR-MSG-01, BR-ACC-01 i
BR-TM-01/02 iz `OPEN_QUESTIONS.md`. P-01 prethodi payments/booking odlukama.

# PHASE 18 — Hardening & Release

## 18.1 End-to-end critical journeys — TODO
## 18.2 Security review — TODO
## 18.3 Performance review — TODO
## 18.4 Accessibility review — TODO
## 18.5 Backup/restore and operational runbook — TODO
## 18.6 Production deployment validation — TODO
## 18.7 Release summary / known limitations — TODO

---

# Obavezni completion zapis po podfazi

Za svaku dovršenu stavku kreira se:

`summaries/PHASE_<id>_<slug>_SUMMARY.md`

po predlošku `PHASE_SUMMARY_TEMPLATE.md`.
