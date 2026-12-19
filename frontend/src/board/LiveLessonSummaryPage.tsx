import { useEffect, useState } from 'react'
import { Link, useParams, useSearchParams } from 'react-router'
import { ApiError } from '../api/apiClient.ts'
import { getLiveLessonSummary, type LiveLessonSummary, type LiveSummaryAccuracy, type LiveSummaryActivity,
  type LiveSummaryHistory, type LiveSummaryParticipant } from './liveLessonSummaryApi.ts'
import './LiveLessonSummaryPage.css'

const date = new Intl.DateTimeFormat('hr-HR', { dateStyle: 'short', timeStyle: 'short', timeZone: 'Europe/Zagreb' })
const percentage = new Intl.NumberFormat('hr-HR', { style: 'percent', maximumFractionDigits: 1 })
const statuses = {
  pending: 'Čeka', inProgress: 'U tijeku', paused: 'Pauzirano', completed: 'Završeno', partial: 'Djelomično', skipped: 'Preskočeno',
} as const
const activityStatuses = {
  Pending: statuses.pending, InProgress: statuses.inProgress, Paused: statuses.paused,
  Completed: statuses.completed, Partial: statuses.partial, Skipped: statuses.skipped,
}
const transitionActions: Record<string, string> = {
  START: 'Pokrenuto', PAUSE: 'Pauzirano', RESUME: 'Nastavljeno', COMPLETE: 'Završeno',
  PARTIAL: 'Djelomično izvedeno', SKIP: 'Preskočeno',
}
type SearchUpdate = Record<string, string | number | null>

export function LiveLessonSummaryPage() {
  const { lessonSessionId = '' } = useParams()
  const [params, setParams] = useSearchParams()
  const [revision, setRevision] = useState(0)
  const query = new URLSearchParams(params)
  query.delete('returnActivity')
  const search = query.toString()
  const key = JSON.stringify([lessonSessionId, search, revision])
  const [result, setResult] = useState<{ key: string; data?: LiveLessonSummary; error?: string }>()

  useEffect(() => {
    const controller = new AbortController()
    void getLiveLessonSummary(lessonSessionId, search, controller.signal).then(data => {
      if (!controller.signal.aborted) setResult({ key, data })
    }).catch((error: unknown) => {
      if (!controller.signal.aborted) setResult({ key, error: error instanceof ApiError && error.status === 404
        ? 'Sažetak sata nije dostupan.' : 'Sažetak trenutačno nije moguće učitati.' })
    })
    return () => controller.abort()
  }, [key, lessonSessionId, search])

  const current = result?.key === key ? result : undefined
  const summary = current?.data
  const board = `/board/sessions/${lessonSessionId}`
  const boardActivity = summary?.scope.activityId ?? params.get('returnActivity')
  const back = boardActivity ? `${board}?${new URLSearchParams({ activity: boardActivity })}` : board

  function update(values: SearchUpdate) {
    setParams(previous => {
      const next = new URLSearchParams(previous)
      for (const [name, value] of Object.entries(values)) {
        if (value === null || value === 1) next.delete(name)
        else next.set(name, String(value))
      }
      return next
    })
  }

  return <section className="live-summary" aria-labelledby="live-summary-title">
    <nav aria-label="Putanja"><Link to="/board">PLUS 5 Ploča</Link><span aria-hidden="true">›</span><span>Sažetak sata</span></nav>
    <header className="live-summary-header">
      <div>
        <h1 id="live-summary-title">Sažetak sata tijekom izvođenja</h1>
        {summary && <><p>{summary.goal}</p><small>Plan · verzija {summary.baselineVersionNumber} · Revizija sata {summary.lessonSessionRevision}</small></>}
      </div>
      <div className="live-summary-actions ds-page-actions--below-global-profile">
        <Link to={back}>← Natrag na Ploču</Link>
        {summary && <Link to={`${board}/${summary.sessionStatus === 'InProgress' ? 'closure' : 'closure-record'}`}>
          {summary.sessionStatus === 'InProgress' ? 'Završi sat' : 'Zapis završetka'}</Link>}
        <button type="button" onClick={() => setRevision(value => value + 1)} disabled={!current}>Osvježi sažetak</button>
      </div>
    </header>
    {!current && <p role="status">Učitavanje sažetka…</p>}
    {current?.error && <p role="alert">{current.error}</p>}
    {summary && <>
      <div className="live-summary-stamp"><strong>{{ InProgress: 'Sat u tijeku', Completed: 'Završen sat', Voided: 'Poništen sat' }[summary.sessionStatus]}</strong>
        <span>Osvježeno {date.format(new Date(summary.readAtUtc))}</span></div>
      <SummaryTime summary={summary} />
      <div className="live-summary-layout">
        <div className="live-summary-timeline">
          <section className="live-summary-panel">
            <h2>Planirano i izvedeno</h2>
            <dl className="live-summary-statuses">
              <div><dt>Status aktivnosti</dt><dd>Planirane</dd><dd>Ad-hoc</dd></div>
              {Object.entries(statuses).map(([status, label]) => {
                const statusKey = status as keyof typeof statuses
                return <div key={status}><dt>{label}</dt><dd>{summary.progress.planned[statusKey]}</dd>
                  <dd>{summary.progress.adHoc[statusKey]}</dd></div>
              })}
            </dl>
            {summary.scope.activityId && <button type="button" onClick={() => update({ activityId: null, activityPage: 1, historyPage: 1,
              participantPage: 1 })}>Sve aktivnosti</button>}
            <ol className="live-summary-activities" aria-label="Runtime redoslijed aktivnosti">
              {summary.activities.items.map(activity => <Activity key={activity.id} activity={activity} board={board}
                selected={activity.id === summary.scope.activityId}
                inspect={() => update({ activityId: activity.id, activityPage: 1, historyPage: 1, participantPage: 1 })} />)}
            </ol>
            {summary.activities.items.length === 0 && <p>Nema aktivnosti na ovoj stranici.</p>}
            <Pager label="Stranice aktivnosti" page={summary.scope.activityPage} next={summary.activities.hasNext}
              change={page => update({ activityPage: page })} />
          </section>
          {summary.history && <LessonActivityHistoryPanel history={summary.history} page={summary.scope.historyPage}
            change={page => update({ historyPage: page })} />}
        </div>
        <section className="live-summary-panel" aria-label="Rezultati dosadašnjeg rada">
          <h2>Rezultati dosadašnjeg rada</h2>
          <p>{summary.scope.activityId ? 'Odabrana aktivnost' : 'Sve aktivnosti sata'}</p>
          {summary.scope.participantId && <button type="button"
            onClick={() => update({ participantId: null, participantPage: 1 })}>Svi sudionici</button>}
          <dl className="live-summary-result">
            <div><dt>Operativna točnost</dt><dd><LessonAccuracy accuracy={summary.accuracy} /></dd></div>
            <div><dt>Predani pokušaji</dt><dd>{summary.coverage.submittedAttemptCount}</dd></div>
            <div><dt>Sudionici s predajom</dt><dd>{summary.coverage.participantsWithSubmissionCount} / {summary.coverage.participantCount}</dd></div>
            <div><dt>Bez predaje</dt><dd>{summary.coverage.participantsWithoutSubmissionCount}</dd></div>
          </dl>
          <h3>{summary.isGroup ? 'Sudionici grupe' : 'Sudionik sata'}</h3>
          {summary.participants.items.length === 0 && <p>Nema sudionika na ovoj stranici.</p>}
          <ul className="live-summary-participants">{summary.participants.items.map(participant =>
            <Participant key={participant.id} participant={participant} board={board} activity={summary.scope.activityId}
              select={summary.scope.participantId ? undefined
                : () => update({ participantId: participant.id, participantPage: 1 })} />)}</ul>
          <Pager label="Stranice sudionika" page={summary.scope.participantPage} next={summary.participants.hasNext}
            change={page => update({ participantPage: page })} />
        </section>
      </div>
    </>}
  </section>
}

function SummaryTime({ summary }: { summary: LiveLessonSummary }) {
  const { time, progress } = summary
  return <dl className="live-summary-metrics" aria-label="Vrijeme i dovršenost sata">
    <div><dt>Proteklo od početka</dt><dd>{duration(time.elapsedSeconds)}</dd>
      {time.overrunSeconds !== null && time.overrunSeconds > 0 && <small>{duration(time.overrunSeconds)} iznad ciljanog trajanja</small>}</div>
    <div><dt>Planirano trajanje</dt><dd>{time.plannedTotalMinutes} min</dd>
      {time.plannedActivitiesMinutes !== time.plannedTotalMinutes && <small>Aktivnosti ukupno {time.plannedActivitiesMinutes} min</small>}</div>
    <div><dt>Preostalo planirano opterećenje</dt><dd>{duration(time.plannedRemainingSeconds)}</dd>
      {time.adHocRemainingMinutes > 0 && <small>Ad-hoc na čekanju ili pauzi · {time.adHocRemainingMinutes} min</small>}</div>
    <div><dt>Izmjereno aktivno trajanje</dt><dd>{duration(time.measuredActiveSeconds)}</dd></div>
    <div><dt>Potpuno dovršene aktivnosti</dt><dd>{progress.planned.completed + progress.adHoc.completed} od {progress.planned.total + progress.adHoc.total}</dd>
      <small>Ukupno {percent(progress.fullyCompletedPercent)} · planirane {percent(progress.plannedFullyCompletedPercent)}</small></div>
  </dl>
}

function Activity({ activity, board, selected, inspect }: {
  activity: LiveSummaryActivity; board: string; selected: boolean; inspect: () => void
}) {
  const query = new URLSearchParams({ activity: activity.id })
  return <li className="live-summary-activity" data-selected={selected}>
    <div className="live-summary-activity-title"><div><strong>{activity.runtimeSortOrder + 1}. {activity.name}</strong>
      <small>{activity.origin === 'AdHoc' ? 'Ad-hoc' : `Planirano mjesto ${activity.plannedSortOrder === null ? '—' : activity.plannedSortOrder + 1}`}</small></div>
      <span className="live-summary-status" data-status={activity.status}>{activityStatuses[activity.status]}</span></div>
    <dl><div><dt>{activity.origin === 'AdHoc' ? 'Trajanje ad-hoc' : 'Planirano'}</dt>
      <dd>{activity.plannedDurationMinutes ?? activity.adHocDurationMinutes} min</dd></div>
      <div><dt>Izmjereno aktivno</dt><dd>{duration(activity.measuredActiveSeconds)}</dd></div>
      <div><dt>Redoslijed starta</dt><dd>{activity.actualStartOrder ?? '—'}</dd></div>
      {activity.startedAtUtc && <div><dt>Početak</dt><dd>{date.format(new Date(activity.startedAtUtc))}</dd></div>}
      {activity.completedAtUtc && <div><dt>Zaključeno</dt><dd>{date.format(new Date(activity.completedAtUtc))}</dd></div>}
    </dl>
    {activity.status === 'Partial' && <p>Preostali rad nije potpuno izveden.</p>}
    {activity.statusReason && <p>{activity.statusReason}</p>}
    <div className="live-summary-row-actions">
      {!selected && <button type="button" onClick={inspect} aria-label={`Povijest aktivnosti ${activity.name}`}>Povijest aktivnosti</button>}
      <Link to={`${board}?${query}`} aria-label={`Otvori na Ploči ${activity.name}`}>Otvori na Ploči</Link>
    </div>
  </li>
}

function Participant({ participant, board, activity, select }: {
  participant: LiveSummaryParticipant; board: string; activity: string | null; select?: () => void
}) {
  const query = activity ? `?${new URLSearchParams({ activity })}` : ''
  return <li><div><Link to={`${board}/participants/${participant.id}/diagnostic${query}`}>{participant.name}</Link>
    <small>{participant.submissionStatus === 'NoSubmission' ? 'Bez predaje' : `Predani pokušaji · ${participant.submittedAttemptCount}`}</small></div>
    <LessonAccuracy accuracy={participant.accuracy} />
    {select && <button type="button" onClick={select}>Prikaži samo {participant.name}</button>}</li>
}

export function LessonAccuracy({ accuracy }: { accuracy: LiveSummaryAccuracy }) {
  if (accuracy.status === 'HiddenPendingFeedback') return <span>Povratna informacija čeka objavu</span>
  if (accuracy.status === 'NotAvailable' || typeof accuracy.percent !== 'number') return <span>Nedovoljno podataka</span>
  return <span>{percent(accuracy.percent)} <small>({accuracy.correctCount} / {accuracy.evaluatedCount})</small></span>
}

export function LessonActivityHistoryPanel({ history, page, change }: {
  history: LiveSummaryHistory; page: number; change: (page: number) => void
}) {
  const { plannedMaterials, materialUsages, transitions, taskVersions } = history
  return <section className="live-summary-panel live-summary-history">
    <h2>Povijest aktivnosti</h2>
    <h3>Planirani materijali</h3>
    {plannedMaterials.items.length === 0 && <p>Nema planiranih materijala na ovoj stranici.</p>}
    <ul>{plannedMaterials.items.map(item => <li key={item.materialVersionId}>
      {materialTitle(item)} · {item.wasUsed ? 'Zabilježena uporaba' : 'Uporaba nije zabilježena'}</li>)}</ul>
    <h3>Stvarno korišteni materijali</h3>
    {materialUsages.items.length === 0 && <p>Nema uporabe materijala na ovoj stranici.</p>}
    <ol start={(page - 1) * 25 + 1}>{materialUsages.items.map(item => <li key={item.usageId}>
      <strong>{materialTitle(item)}</strong> · {{
        AdHoc: 'Ad-hoc', MatchesPlannedExactVersion: 'Planirana verzija',
        AdditionalOrReplacementVersion: 'Dodatna ili zamjenska verzija',
      }[item.classification]}
      <small>{date.format(new Date(item.startedAtUtc))} → {item.endedAtUtc ? date.format(new Date(item.endedAtUtc)) : 'Otvoren segment'}</small>
    </li>)}</ol>
    {taskVersions.items.length > 0 && <details><summary>Verzije predanih zadataka</summary><ul>
      {taskVersions.items.map(item => <li key={`${item.usageId}/${item.taskVersionId}`}>
        Zadatak {item.taskVersionId.slice(0, 8)} · v{item.versionNumber} · segment {item.usageId.slice(0, 8)}</li>)}
    </ul></details>}
    <h3>Kronologija prijelaza</h3>
    {transitions.items.length === 0 && <p>Nema prijelaza na ovoj stranici.</p>}
    <ol>{transitions.items.map(item => <li key={item.revision}>
      {transitionActions[item.action] ?? item.action} · {date.format(new Date(item.occurredAtUtc))} · rev. {item.revision}</li>)}</ol>
    <Pager label="Stranice povijesti" page={page}
      next={plannedMaterials.hasNext || materialUsages.hasNext || transitions.hasNext || taskVersions.hasNext} change={change} />
  </section>
}

function Pager({ label, page, next, change }: { label: string; page: number; next: boolean; change: (page: number) => void }) {
  return page > 1 || next ? <nav className="live-summary-pages" aria-label={label}>
    <button type="button" disabled={page === 1} onClick={() => change(page - 1)}>Prethodna</button>
    <span>Stranica {page}</span>
    <button type="button" disabled={!next} onClick={() => change(page + 1)}>Sljedeća</button>
  </nav> : null
}

function materialTitle(item: { title: string | null; version: number | null }) {
  return item.title === null ? 'Povijesna verzija nije dostupna' : `${item.title} · v${item.version}`
}

function duration(seconds: number | null) {
  return seconds === null ? 'Nije dostupno' : `${Math.floor(seconds / 60)} min ${seconds % 60} s`
}

function percent(value: number | null) {
  return value === null ? '—' : percentage.format(value / 100)
}
