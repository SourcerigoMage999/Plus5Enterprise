# PLUS 5 — Phase 10.5 Lesson Closure, Evidence Finalization & Follow-up

**Status: FINAL LOCKED — SA accepted 2026-12-14.**

**Evidence transaction gate: CLOSED.** SA accepted the implementation based on
the submitted documentation and reported validation.

**SA decision date:** 2026-12-13. **Decision record:** ADR-0037.

The approved Phase 10.5 decisions are based on the 2026-12-13 documentation package.
Sources include [screen 6.5](source_specs/6.5_Zavrsetak_sata.md),
[screen 7.2](source_specs/7.2_Detalj_odrzanog_sata.md),
[LessonSession runtime](LESSON_SESSION_RUNTIME.md), [activity runtime](UNIVERSAL_ACTIVITY_RUNTIME.md),
[live student diagnostic](LIVE_STUDENT_DIAGNOSTIC.md), [live lesson summary](LIVE_LESSON_SUMMARY.md),
[scheduling](SCHEDULING_FOUNDATION.md), [Evidence events](EVIDENCE_EVENT.md),
[Evidence metadata](EVIDENCE_METADATA.md), [Mastery and Readiness](MASTERY_READINESS.md)
and [project rules](PROJECT_RULES.md). Phase 0–10.4 FINAL LOCKED contracts remain authoritative.

## 0. Goal and boundaries

Provide a single Teacher-authoritative **Review → Save and finish → Completed history** workflow and audited exceptional **Void** workflow. Preserve immutable Ready plan, runtime/material/Attempt/correction lineage and exact versions. Finalize only expressly approved, verifiable Evidence. No automatic Mastery assignment, attendance, billing, homework assignment/submission or messaging.

### SA-10.5-01 — End-of-lesson form and unresolved activities

- **Required**: `LessonSessionId`, `ExpectedRevision`, stable `OperationId` (UUID), explicit confirmation; `GoalOutcome` one of `Achieved | PartiallyAchieved | NotAchieved | InsufficientlyAssessed` corresponding exactly to source 6.5; review of all current runtime activities. Teacher identity comes from authentication. Completion time is server UTC, never supplied by browser.
- `GoalOutcome` is a *lesson-level Teacher judgment*, not a Student mastery score. Do not infer it from operational accuracy.
- Before completion, all `Pending`, `InProgress`, `Paused` activities must be resolved explicitly to `Completed`, `Partial` or `Skipped` through existing typed Phase 10.2 commands. `Partial`/`Skipped` require their already-locked reason. The closure request cannot silently bulk-resolve or reinterpret statuses. `Completed`, `Partial` and `Skipped` remain distinct in historical projections. No obligation to force every activity to `Completed`.
- Allow zero submissions, empty groups and zero assessable Tasks: session may still finish with `InsufficientlyAssessed` goal status. Missing response is not absence, incorrectness or assessment.
- Closure screen displays Phase 10.4 immutable baseline comparison, unresolved count, unpublished Deferred counts **without revealing correctness**, pending Evidence selections/exclusions, note/follow-up inputs, and explicit irreversible-action warning. Read-only preview is not an authoritative commit; Save revalidates everything.
- Optional `ClosureSummary` (0–2000 chars), optional `ObservedDifficulties` (0–1000 chars) and optional `FollowUpText` (0–1000 chars). Plain text only, normalized/length-validated, no rich HTML, no secrets. A blank value stays blank; do not generate or require a note to mark completion. Follow-up is a recorded intention, **not** a generated next session or assignment.

### SA-10.5-02 — Atomic completion and calendar reconciliation

- One short SQL Server `Serializable` transaction with deterministic lock order: owner-scoped LessonSession and revision, linked calendar Session if any, activity terminal state/participation snapshot, feedback publication state, selected Attempt/correction effective snapshots and exact source targets, Evidence dedupe/lineage, operation ledger and audit.
- Preconditions: authenticated owning Teacher, LessonSession `InProgress`, revision matches, no unresolved activities, no invalid selected Evidence, and existing linked calendar Session still belongs to that execution and is `InProgress`. For scheduled lesson, completion changes calendar `Session: InProgress → Held` **in the same transaction**, respecting existing Session rowversion and owner/context. Calendar `StartsAtUtc`/`EndsAtUtc` remain original scheduled interval; actual completion lives on LessonSession. Unscheduled lesson does **not** create a Session.
- Atomic writes: closure snapshot + `LessonSession: InProgress → Completed` with `CompletedAtUtc` + `Revision++`, final structured notes/follow-up, exact selected Evidence root events with their required metadata/targets, ledger result, audit, and optional `Session → Held`. Either all commit or none. Never invoke remote providers or notifications within transaction.
- Same `(LessonSessionId, OperationId)` and same normalized fingerprint: return **original committed response**, without new Evidence/calendar/notes writes (even when session is now Completed). Same ID with different fingerprint: conflict. A different new request against Completed: terminal conflict (no second finish). Stale revision: `409` with safe latest-state reload. SQL deadlock/retry preserves the **same** operation identity and fingerprint. Duplicate source root stays protected by Evidence unique identity.
- Normal runtime writes after completed return terminal conflict. Read-only Board/summary/diagnostic are still accessible under ownership rules. `Saved/Finished` is displayed only after transaction commit. Completion does not send emails, generate follow-up Session or automatically compute grades.

### SA-10.5-03 — Explicit Evidence qualification and Deferred boundary

- The Phase 5.3–5.5 Evidence contracts remain authoritative: `Observation → Corrections → optional Invalidation`, unique root by `(StudentId, SourceKind, SourceId)`, full immutable metadata, at least one valid published/retired leaf target and Score `0..1`. **An Attempt, activity completion, or operational accuracy never automatically produces Evidence.**
- Candidate set is the **last submitted effective Attempt** for each `(LessonSessionParticipantId, LessonSessionActivityId, MaterialUsageId, AssessableTaskVersionId)` observation key. Original Attempt plus append-only correction chain remains intact. No evidence is created for non-submitters, unstructured Knowledge Blocks or free-form ad-hoc talk. Exclude superseded earlier Attempts for that observation key. Historical material/task identity stays pinned.
- Every candidate receives explicit Teacher disposition during closure: `IncludeAsEvidence` or `ExcludeFromEvidence` (default: Exclude), with optional bounded reason for exclusion. The UI must never preselect inclusion. Teacher must see the selected Student, exact task/version and effective result and confirm source provenance. Every included candidate must have trusted `Difficulty` (1..5) and intended `EvidenceType` from exact task version, verifiable at least one eligible leaf KnowledgeComponent target from exact source provenance, and explicit observed `AssistanceLevel` (default `NotObserved`, never default `Independent`). `EvidenceContext=Lesson`; `SourceKind=LESSON_QUICK_CHECK_ATTEMPT` (new stable v1 source discriminator), `SourceId=StudentAttempt.Id` (selected last submitted Attempt). `PerformanceScore` is the authoritative *effective* earned/max score (for Quick Check 0 or 1), with server-bound 0..1; no browser-supplied scores or targets. `OccurredAtUtc=Attempt.SubmittedAtUtc`; `RecordedAtUtc=server commit UTC`.
- **Deferred not yet published:** any candidate from unpublished Deferred feedback is **ineligible** for Evidence at closure. Teacher must either publish the feedback using the pre-existing audited Phase 10.2 command **before** final completion and review the resulting snapshot, or explicitly exclude it. A hidden candidate can never leak correctness through closure preview, excluded reason, payload, aggregate or post-completion projection; the existing Deferred state remains authoritative. Completion never auto-publishes feedback.
- If required intended `EvidenceType`, exact leaf target mapping or any other metadata is absent/invalid, mark candidate `NotEligible` with privacy-safe generic explanation; do **not** invent metadata, create incomplete Evidence or reinterpret an old Task. Session can still complete when candidate is excluded. No generic public Evidence API.
- **Teacher assessment in v1:** Teacher may explicitly *confirm whether an eligible structured Quick Check Attempt is to be used as evidence* and choose the actually observed assistance. This is not a new free-form teacher-scored result or rubric. Standalone rubric/teacher-authored observation, subjective performance scores and homework-derived Evidence require a separate documented contract in later phases. The closure goal status is never emitted as Evidence.
- Emission uses the existing internal server-controlled Evidence service, in the same ambient transaction / equivalent explicit atomic unit of work. Do not nest or prematurely commit independent transactions. The service must accept a specific typed lesson source request; if the currently implemented service cannot enlist atomically, treat this as an **implementation blocker**, not permission to weaken atomicity.
- **Evidence traceability:** store a typed association from `LessonSession`/selected source Attempt to created Evidence root ID (or derive reliably from `SourceKind/SourceId` with required index). Persist a closed-time manifest of selected and excluded candidates sufficient to audit what was finalized, without duplicating raw Student answers. Freeze the effective score and metadata on Evidence; late Attempt writes are prohibited.
- Mastery/Readiness use already locked event-driven projection rules; **do not invent a new scoring formula or directly mutate estimates**. Ensure any existing downstream projection invalidation/recomputation path consumes new Evidence events safely; a stale durable projection that falsely remains authoritative must not be presented as current.

### SA-10.5-04 — Completed lesson void, audit and Phase 11 boundary

- Implement a **separate exceptional** owner-scoped `VoidCompletedLesson` typed command in Phase 10.5, not a generic delete, undo or silent calendar cancel. Requires `ExpectedRevision`, stable `OperationId`, mandatory bounded `VoidReason` (10–500 chars), explicit double confirmation and appropriate Teacher authorization. Only `Completed → Voided`; no reopen or recreation of voided execution. `InProgress → Voided` remains **outside this workflow** and requires a separate future cancellation/abandonment contract; do not route it through completion.
- Atomic `Serializable` transaction: lock session, current Evidence successor chains for the session's emitted source identities, operation ledger and audit; append terminal Evidence `Invalidation` events to every currently effective non-invalidated chain (correct immediate predecessor, stable `ReasonCode=LESSON_VOIDED`, no targets/metadata/score), set `LessonSession: Completed → Voided` with `VoidedAtUtc`/`VoidReason` and revision, commit together. Existing Attempts and Evidence history are never edited/deleted. Retrying same void intent is idempotent and emits no duplicate invalidations. Cross-lesson Evidence must remain untouched. Existing chains already terminally invalidated are not re-invalidated.
- **Calendar nuance:** linked `Session` was already moved to terminal `Held` when the real lesson completed. **Do not change it to `Cancelled`**: that would violate the locked calendar lifecycle (`Held` terminal) and conflate an actually-held occurrence with invalidation of its pedagogical record. Preserve `Held`, show the linked LessonSession as `Voided` in history with reason; any future calendar repair must use a separate approved contract.
- Existing Mastery/Readiness projection invalidation/recalculation triggered by Evidence invalidation must be observed consistently; no bespoke scoring. If current projections cannot safely account for newly invalidated sources, block void and surface repair-required rather than exposing misleading effective estimates.
- Phase 10.5 owns **write-side** terminal state transitions, finalization and invalidation. Phase 11 owns **history list/detail read models, filtering/navigation and historical display** (7.1/7.2). Phase 10.5 provides minimal owner-scoped, immutable closure/void record and reliable link/route to the eventual history view; do not implement Phase 11 whole screen early.

### SA-10.5-05 — Notes, homework, follow-up and history 7.2

- Save final `ClosureSummary`, `ObservedDifficulties`, `FollowUpText`, `GoalOutcome`, completion timestamp, final activity status/reasons, selected/excluded Evidence manifest, source version lineage and optional calendar reference in the same closure transaction. Every field is Teacher-private and subject to owner/participant checks. **Avoid copying mutable Student/Group PII into a new snapshot**; preserve existing participant/context references and historical snapshot policy.
- **Homework v1 is a textual recommendation only** (optional `HomeworkSuggestionText`, 0–1000 chars). No Assignment, Submission, due date, recipients, notifications, Evidence or Student/Guardian access. If the eventual feature uses actual assignment records, that is Phase 12 under its own contract. UI must label this as *suggestion*, not “assigned homework”.
- Follow-up is a saved plan/intention, not automatic schedule mutation or case/notification workflow. No automatic transfer to next lesson, student record, messaging or billing.
- Phase 10.5 stores enough immutable/anchored data for Screen 7.2; Phase 11 presents: GoalOutcome, baseline vs executed, elapsed and verifiable active time, per-activity statuses and reasons, ad-hoc interventions, exact material usage history, participant Attempts and effective corrections under existing Deferred privacy, emitted/invalidated Evidence chain status, notes, homework suggestion and follow-up. It must not reinterpret operational accuracy as Mastery.
- For a Voided session, history distinctly shows original completion + void reason/timestamp and Evidence invalidation lineage, never disguising it as a valid held pedagogical evaluation.

## Proposed API (typed, owner-only)

```http
GET  /api/v1/lesson-sessions/{id}/closure-preview
POST /api/v1/lesson-sessions/{id}/complete
POST /api/v1/lesson-sessions/{id}/void
GET  /api/v1/lesson-sessions/{id}/closure-record
```

All POST requests require existing Teacher cookie-auth, CSRF, owner/participant validation, typed bounded payload, `ExpectedRevision` and `OperationId`. Missing/foreign lesson, Student, participant, Attempt or source reference returns privacy-safe `404`; stale state/duplicate key mismatch returns `409` Problem Details and a safe reload path. No cross-owner enumeration. `GET` is read-only and `Cache-Control: no-store`; no raw Student answers or free-text notes in logging, analytics or idempotency response blobs. Preview must apply Deferred server redaction, bounded queries and no unbounded attempt/participant lists. Validate `reason` and free-text content server-side; render escaped, not as HTML.

## Suggested storage (minimum additions; verify actual schema before coding)

- Prefer extending existing `LessonSession` for terminal properties already reserved (`CompletedAtUtc`, `VoidedAtUtc`, `VoidReason`, `Revision`) and adding a **narrow** closure detail record (GoalOutcome and bounded final text) instead of duplicate entities. Allow separate normalized `LessonSessionEvidenceDisposition`/manifest only where needed for deterministic evidence selection/audit and avoid multi-purpose JSON blob.
- Reuse `LessonSessionOperation` and `LessonSessionAuditEvent` for complete/void idempotency and audit, with adequate bounded response. Preserve existing Evidence tables, SQL trigger protections, ownership composite FKs and material/Attempt references.
- No new identity provider, Student account, messaging, outbox sender, scheduler, assignment system or general event bus for this phase.

## Transaction and failure matrix

| Scenario | Required behavior |
|---|---|
| unresolved Pending/InProgress/Paused activity | reject completion, no partial write; Teacher resolves via existing typed actions |
| missing/foreign source or calendar mismatch | privacy-safe not found / conflict, zero writes |
| stale expected revision | 409; no state or Evidence writes |
| duplicate complete with identical OperationId/payload | original committed result, zero added Evidence or Session updates |
| duplicate OperationId with different payload | 409; zero writes |
| crash after SQL commit before HTTP response | same OperationId retry returns committed result |
| failure during Evidence emission or Session → Held | entire completion transaction rolls back |
| deferred unpublished candidate selected as Evidence | reject selected candidate; publish first or explicitly exclude; no correctness leak |
| invalid Evidence target/metadata | reject inclusion, allow explicit exclusion |
| void completed lesson with emitted Evidence | atomically append terminal invalidations, mark Voided, audit, preserve Held calendar |
| repeated void | original idempotent response; no second invalidation |
| subsequent read of Completed/Voided | owner-scoped read-only, exact history retained |

## Targeted acceptance / STRICT VALIDATION BUDGET

1. Teacher submits goal outcome plus explicit dispositions; unresolved activities block finish. `Partial` and `Skipped` retain their reasons.
2. Scheduled completion atomically results in LessonSession `Completed` + calendar Session `Held`; unscheduled produces no calendar row. Rollback test forces failure after Evidence and verifies no partial writes.
3. Concurrent finish, stale revision, same and changed idempotency fingerprint, lost HTTP acknowledgement and late Attempt all have deterministic SQL outcomes.
4. Exact Task/Material version preserved; latest effective Attempt selected once per observation key; non-submitters never get 0% or fake Evidence.
5. Missing KC/metadata and unpublished Deferred are excluded or rejected as inclusion; no implicit evidence, no hidden correctness leak. Explicitly included eligible candidate creates one valid root and no duplicates.
6. Existing Evidence append-only SQL constraints remain enforced; teacher-other Student and malformed source IDs yield privacy-safe failures; CSRF and bounded text verified.
7. Void completed lesson invalidates only its live emitted chains, including effective corrected predecessor; preserves audit, original history and calendar `Held`; repeat void idempotent.
8. Existing Mastery/Readiness consumes Observation/Invalidation through locked projection path; no direct UI/client computation or contradictory stale effective state.
9. Closure and historical record use correct owner-scoped fields. Homework suggestion does not create Assignment/Submission and follow-up does not create next Session.
10. Targeted backend unit/integration + real SQL Server transaction/concurrency/rollback/invalidation tests; relevant architecture tests; frontend tests; desktop 1536×1024 and mobile 390×844 authenticated visual acceptance. Run EF migration/apply/drift/idempotent script **if schema changes**. Full regression/dependency/Docker only on relevant touched risk. Existing `SEC-MAINT-001` remains separate production blocker.

## Documentation gate

All five SA decisions are recorded in [ADR-0037](DECISION_LOG.md#adr-0037--atomic-lesson-closure-explicit-evidence-and-audited-void).
SA accepted the canonical documentation on 2026-12-13. The [ROADMAP](ROADMAP.md)
records SA approval of the technical gate and full implementation.

### Technical gate

- **TECH-10.5-01 — Transaction ownership.** Standalone Evidence owns its existing
  transaction. Closure and void explicitly pass a caller-owned SQL Server
  `Serializable` transaction with the same scoped DbContext to the common
  Observation and Invalidation operations. The caller owns commit and rollback.
- **TECH-10.5-02 — Projection consistency.** The existing Mastery/Readiness
  recalculation participates in the same unit of work. The gate requires real SQL
  proof of atomic commit, forced rollback, append-only invalidation and
  deterministic concurrent outcomes.
- **TECH-10.5-03 — Idempotency.** The existing LessonSessionOperation identity and
  fingerprint rules govern caller retries. A matching replay returns the original
  committed result. A changed fingerprint conflicts. Evidence source and successor
  uniqueness remain database safeguards.

[The technical gate summary](summaries/PHASE_10.5_EVIDENCE_TRANSACTION_GATE_SUMMARY.md)
records the reported backend and SQL results. SA accepted TECH-10.5-01–03 and
authorized full Phase 10.5 implementation. The
[implementation summary](summaries/PHASE_10.5_LESSON_CLOSURE_SUMMARY.md)
records the targeted evidence for the implementation review.
