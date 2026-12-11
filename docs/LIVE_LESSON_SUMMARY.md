# PLUS 5 — Phase 10.4 Live Lesson Summary / Plan-vs-Executed

**Status: FINAL LOCKED — SA accepted 2026-12-11.**

**Documentation gate: PASSED — SA review 2026-12-11.**

**SA decision date:** 2026-12-11. **Decision record:** ADR-0036.

The approved SA contract is based on the 2026-12-11 documentation package and screen
6.4, *Sažetak sata tijekom izvođenja*, including its original DOCX and canonical PNG.
Its direct dependencies are [Phase 9.5 timeline and balance](LESSON_BUILDER_TIMELINE_BALANCE.md),
[Phase 9.9 confirmed Ready plan](LESSON_PLAN_CONFIRMATION_READY.md),
[Phase 10.1 LessonSession runtime](LESSON_SESSION_RUNTIME.md),
[Phase 10.2 activity and Attempt runtime](UNIVERSAL_ACTIVITY_RUNTIME.md),
[Phase 10.3 student diagnostic](LIVE_STUDENT_DIAGNOSTIC.md) and
[the screen 6.4 source spec](source_specs/6.4_Sazetak_sata_live.md).

The Phase 0–10.3 contracts retain their authority. LessonSession, calendar Session
and LessonPlanVersion remain distinct. The projection preserves runtime revision
and leaves Evidence, Mastery and lesson closure under their respective contracts.

## 1. Scope and authority

Phase 10.4 adds an **owner-scoped, read-only** summary for one LessonSession, including planned-versus-executed activity ordering, explicitly labeled time measures, outcomes for participating Students, and immutable material provenance. The source 6.4 describes a live decision dashboard; only metrics supported by data actually persisted in 10.1–10.3 are calculated. Source requests for feasibility predictions, recommendations, notes, self-paced refresh, transferring work to next lesson and lesson closure are **out of v1** until dedicated contracts. Refresh and switching tabs never writes or finishes a lesson.

## 2. SA-10.4-01 — Baseline, ordering and time

**Baseline:** exact `LessonSession.LessonPlanVersionId` established at session start. Compare against its immutable `LessonActivity` sequence, `DurationMinutes`, exact planned MaterialVersion attachments and `TargetDurationMinutes`. Do **not** substitute a newer Ready version, current calendar schedule, current catalog version or changed LessonPlan. Historical Superseded/archived state does not change baseline.

**Plan order:** original `LessonActivity.SortOrder`. **Current execution order:** current contiguous `LessonSessionActivity.SortOrder`, including ad-hoc. This reflects teacher-arranged timeline, **not automatically proven chronological start order**; show separately `StartedAtUtc`/completed timestamps and committed audit event order for actual starts, pauses, resumes and transitions. Pending activities have no executed start. Distinguish *planned*, *runtime order* and *actually started chronology* in labels.

**Time:** three independent measures:

1. `PlannedTotalMinutes` = immutable `LessonPlanVersion.TargetDurationMinutes`. `PlannedActivitiesMinutes` = sum of immutable planned activity `DurationMinutes`, displayed separately if different. Ad-hoc activities do not retroactively change the baseline.
2. `LessonElapsedMinutes` = server as-of UTC minus `LessonSession.StartedAtUtc` while `InProgress`, and terminal timestamp minus start after a future terminal transition. This **includes breaks, inactivity, tab closure and disconnection** and must be labeled **Proteklo od početka**, never `active teaching minutes`.
3. `MeasuredActivityActiveSeconds` only where complete, committed start/resume/pause/terminal audit intervals exist. Calculate union of non-overlapping InProgress intervals for each activity, ending open interval at server as-of UTC. Missing or ambiguous boundaries => `NotAvailable`, no approximation. Display separately from elapsed time, not as measured response time. No backfill inferred from client clock.

**Remaining time:** `PlannedRemainingMinutes` is a *baseline workload indicator*, not a forecast of finish time: sum planned durations for Pending and Paused planned activities; for InProgress planned activity use `max(0, plannedDuration - measuredActiveDuration)` **only if activity intervals complete**; otherwise show estimate unavailable. Completed/Partial/Skipped planned activities contribute 0 to this specific *remaining planned workload* measure, but Partial residual work is separately labeled **unresolved/not fully executed**, never silently treated as fully completed. Ad-hoc Pending/Paused durations (if persisted) are shown in a separate workload figure; otherwise Unknown. No predicted finish time or automatic feasibility recommendation. Display `Overrun = max(0, LessonElapsedMinutes - PlannedTotalMinutes)` as elapsed-vs-target comparison only, not failure to meet pedagogy. Never subtract wall-clock elapsed time from planned workload and claim it is task time.

No new runtime writes just to measure time. If current audit cannot reconstruct complete intervals, use elapsed time and explicit NotAvailable on active durations; no mandatory schema change.

## 3. SA-10.4-02 — Partial and progress

The unit is **one runtime LessonSessionActivity**. Return separate counts for Planned and AdHoc and exact status distribution: `Pending`, `InProgress`, `Paused`, `Completed`, `Partial`, `Skipped`.

- `CompletedCount`: only `Completed`.
- `PartialCount`: only `Partial`, shown explicitly as partially executed, **not full completion and not an arbitrary fractional credit**.
- `SkippedCount`: distinct and not counted as completed.
- `NotStartedCount`: Pending; `ActiveCount`: InProgress + Paused, separately.
- `FullyCompletedPercent = 100 * CompletedCount / TotalRuntimeActivities` where `TotalRuntimeActivities > 0`; otherwise N/A. For comparison with original baseline, also return `PlannedFullyCompletedPercent` with denominator only materialized Planned activities. No percentages masquerading as mastery or knowledge coverage.
- `TouchedCount = Completed + Partial + InProgress + Paused + Skipped` is *handled status* (not completed); if shown, label accordingly. `Partial` requires existing bounded 1–500 char reason; `Skipped` likewise. Use existing stored reason; do not make a new optional bypass.

Chronological actual starts and runtime rearrangements do not mutate original plan. All figures reflect a consistent server snapshot and include an as-of timestamp.

## 4. SA-10.4-03 — Operational accuracy

Accuracy is an **operational snapshot of submitted Quick Check results**, not mastery/readiness/evidence. One assessable observation key is `(LessonSessionParticipantId, LessonSessionActivityId, MaterialUsageId, AssessableTaskVersionId)`. This prevents a repeated or replaced usage segment from silently overwriting historical Task performance. For each key with >=1 submitted Attempt, take its highest `AttemptNumber` and apply its latest authorized append-only correction to obtain the **effective last result**. Earlier attempts and all correction records remain historical, available via 10.3; they are not separately counted in the default accuracy denominator.

`EvaluatedCount = distinct observation keys with at least one committed submitted Attempt and a visible effective correctness result`; `CorrectCount = those with effective IsCorrect=true`; `AccuracyPercent = 100 * CorrectCount / EvaluatedCount` when denominator >0; otherwise **N/A**. Weight all observation keys equally (not by points, answer time, attempts, or KBs). Do not blend `MaxPoints` or unrelated task types into this rate. Provide `SubmittedAttemptCount` separately and `RetriedObservationCount` separately if safely visible; these are not denominator units.

**Deferred privacy:** if any observation key in the selected aggregation scope has **unpublished Deferred** feedback, return `AccuracyStatus=HiddenPendingFeedback` and **do not return correctness totals, per-task correctness, accuracy percentage, status/rank/color, success proxies or an indirectly decodable numerator/denominator** for that scope. Only non-evaluative counts such as total submissions and explicitly labeled participating Students may be shown if they cannot reveal outcome; do not show retry eligibility or remaining attempts. Mixed Immediate/Deferred scopes are **not** summarized as visible-only accuracy: avoid misleading partial denominators and inference. On explicit publication, recompute from committed state. This applies at lesson, activity, group and participant scopes. Aggregating hidden child scopes may never leak a hidden result through parent totals.

Correction after a submission changes only the effective result projection; immutable originals and append-only correction records remain unchanged. No Evidence emission or score persistence.

## 5. SA-10.4-04 — Group and non-submitters

Participant population is exactly the **LessonSessionParticipant snapshot** taken at start. Never derive participants from current group membership or count a non-member. For group summaries show:

- `ParticipantCount`, `ParticipantsWithSubmissionCount`, `ParticipantsWithoutSubmissionCount` (zero attempts in the selected scope), and per-participant submission status `NoSubmission | Submitted`.
- Optional participant-specific operational accuracy only under the same Deferred suppression rule as §4. Per-participant identity is visible solely to the authorized owning Teacher; no data from other lessons/students.
- Group accuracy uses all submitted observation keys in selected scope, **not an average of per-student percentages** and **not an imputed zero for absent students**. Students without attempts appear in coverage counts with `Accuracy=N/A`.
- Empty group snapshot and zero submissions yield explicit empty/insufficient-data states, not 0% accuracy or false “all finished”.

Do not infer attendance, absence, participation quality or mastery from missing Attempts. `Teacher-led` remains the only Phase 10.2 mode; no self-paced or live remote Student channel is added.

## 6. SA-10.4-05 — Planned vs used materials

For each original planned activity, display the immutable set of planned exact `MaterialVersionId` references and the ordered, append-only `LessonSessionActivityMaterialUsage` segments actually opened. Preserve each segment's exact version, start/end timestamps and sequence; also preserve exact TaskVersion provenance from Attempts. A planned attachment is **not proof it was used**. An opened usage segment is **recorded use**, not proof of pedagogical completion.

Classify each actual segment as `MatchesPlannedExactVersion` or `AdditionalOrReplacementVersion` based on exact version ID membership in that activity's planned set; retain full chronological segment history. Return/rollback to an earlier version creates another distinct usage segment; **do not deduplicate by MaterialVersionId**. Ad-hoc activities have no Ready-plan attachment baseline and are labeled `AdHoc`, not falsely `UnplannedModification` to an existing planned item.

Historical catalog retirement, archive, ownership changes or asset unavailability never rewrite historical references. Server displays safe historical metadata through authorized runtime reference or `HistoricalResourceUnavailable` placeholder, with IDs retained internally; never silently upgrade version or expose private storage details. New material-use permissions remain as required by Phase 10.2; read scope stays owner/session scoped.

## 7. API and technical design

Suggested typed read endpoint: `GET /api/v1/lesson-sessions/{sessionId}/live-summary` with optional bounded `activityId` and `participantId` filters where permitted. Do **not** add generic PATCH or new write commands. API returns: immutable `baselinePlanVersionId`; as-of `readAtUtc`, `lessonSessionRevision`; counts/statuses and ordered activity records; distinct time measures with availability states; material version usage history; coverage and privacy-safe operational accuracy objects. DTOs never include solution keys, other Teachers' Students or raw unredacted answer payloads. Deep attempt detail links to existing 10.3 Diagnostic rather than replicating the full response history.

Authorization: existing Teacher cookie-auth + owner scope; session/participant/activity foreign IDs return privacy-safe 404, `Cache-Control: no-store`; no raw response text in logs, URL or telemetry; no CSRF needed for GET but no writes on GET. Use a single consistent DB read snapshot for activities, participant population, attempt effective corrections, feedback release and material use. Avoid N+1, bound collection sizes or paginate if necessary. Refresh is explicit or safely polled read; no new WebSocket or background worker requirement. Avoid migrations unless profiling/test shows concrete need for read index; derive from existing tables/audit first.

**Future terminal states:** same read-only projection should be capable of working for `Completed` and `Voided` after 10.5, with a clear lifecycle badge; it must not itself close/void a lesson, invalidate Evidence or compute Mastery.

## 8. Out of scope

No lesson finish/void, Evidence finalization, teacher-assessed Evidence, Mastery/Readiness mutation, Student accounts, note-taking, homework/follow-up, next-lesson transfer, AI recommendations, predicted remaining session duration, feasibility scoring, attendance or billing. The source screenshot's optional skip reason does **not** override the mandatory reason locked in 10.2.

## 9. Targeted acceptance / STRICT VALIDATION BUDGET

1. Baseline remains the originally started exact Ready plan despite later newer Ready versions; planned order and durations remain immutable.
2. Reordering, ad-hoc inserts, pause/resume and Partial/Skipped produce truthful separate plan-vs-runtime status counts; Partial is never silently completed.
3. Elapsed includes downtime; active timing is derived only from complete audit intervals or N/A; planned remaining workload is not falsely labeled estimated time to finish.
4. Multiple Attempts collapse to effective last per **participant/activity/material usage/task version**; corrections update projection without mutating source Attempt.
5. All Deferred hidden or mixed feedback scopes return no correctness summaries or leak via aggregate; after publication correct results appear; N/A on zero submissions.
6. Group participant snapshot remains stable despite membership changes; no-submitters counted separately; group score is pooled evaluated keys, not averaged participant rates.
7. A→B→A usage appears as three distinct historical segments; retired versions remain historically referenced; planned attached-but-not-used identified.
8. Owner-only API, privacy-safe 404, no-store, same-snapshot projections, no Evidence/Mastery writes, no session revision mutation.
9. Targeted backend auth/projection tests + one real SQL mixed-status/group/correction/Deferred/history test; focused frontend tests and desktop/mobile visual acceptance. Run EF drift/migration only if schema touched; full regression/dependency/Docker audits only when their established triggers apply. Existing SEC-MAINT-001 remains a separate production deployment blocker.

## 10. Documentation gate

All five SA decisions are recorded in [ADR-0036](DECISION_LOG.md#adr-0036--read-only-live-lesson-summary-and-plan-vs-executed-metrics).
The SA documentation review on 2026-12-11 confirmed compatibility with the locked contracts.
The [implementation summary](summaries/PHASE_10.4_LIVE_LESSON_SUMMARY.md) records targeted
validation and visual acceptance. SA approved final lock on 2026-12-11.
