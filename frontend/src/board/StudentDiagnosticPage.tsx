import { useEffect, useState } from 'react'
import { Link, useParams, useSearchParams } from 'react-router'
import { ApiError } from '../api/apiClient.ts'
import { getStudentDiagnostic, type DiagnosticActivity, type DiagnosticAnswer, type DiagnosticPage,
  type DiagnosticResponse, type DiagnosticSegment, type DiagnosticTask } from './studentDiagnosticApi.ts'
import './StudentDiagnosticPage.css'

const time = new Intl.DateTimeFormat('hr-HR', { dateStyle: 'short', timeStyle: 'short', timeZone: 'Europe/Zagreb' })
const feedbackPending = 'Povratna informacija čeka objavu — rezultati su skriveni'

function boardLink(sessionId: string, activityId?: string | null, task?: string, panel?: string) {
  const query = new URLSearchParams()
  if (activityId) query.set('activity', activityId)
  if (task) query.set('task', task)
  if (panel) query.set('panel', panel)
  return `/board/sessions/${sessionId}${query.size ? `?${query}` : ''}`
}

function participantLink(sessionId: string, id: string, activity: string | null) {
  const query = activity ? `?${new URLSearchParams({ activity })}` : ''
  return `/board/sessions/${sessionId}/participants/${id}/diagnostic${query}`
}

export function StudentDiagnosticPage() {
  const { lessonSessionId = '', participantId = '' } = useParams()
  const [params] = useSearchParams()
  const selectedActivity = params.get('activity')
  return <DiagnosticWorkspace key={`${lessonSessionId}/${participantId}/${selectedActivity ?? ''}`}
    sessionId={lessonSessionId} participantId={participantId} selectedActivity={selectedActivity} />
}

function DiagnosticWorkspace({ sessionId, participantId, selectedActivity }: {
  sessionId: string; participantId: string; selectedActivity: string | null
}) {
  const [scope, setScope] = useState(selectedActivity)
  const [fallbackActivity, setFallbackActivity] = useState(selectedActivity)
  const [cursors, setCursors] = useState<(string | null)[]>([null])
  const [refresh, setRefresh] = useState(0)
  const cursor = cursors.at(-1) ?? null
  const requestKey = JSON.stringify([scope, cursor, refresh])
  const [result, setResult] = useState<{ key: string; data?: DiagnosticResponse; error?: string }>()

  useEffect(() => {
    const controller = new AbortController()
    void getStudentDiagnostic(sessionId, participantId, scope, cursor, controller.signal).then(data => {
      if (controller.signal.aborted) return
      setResult({ key: requestKey, data })
      setFallbackActivity(current => current ?? data.page.currentActivityId)
    }).catch((error: unknown) => {
      if (controller.signal.aborted) return
      setResult({ key: requestKey, error: error instanceof ApiError && error.status === 404
        ? 'Pregled rada učenika nije dostupan.' : 'Pregled trenutačno nije moguće učitati.' })
    })
    return () => controller.abort()
  }, [sessionId, participantId, scope, cursor, requestKey])

  const current = result?.key === requestKey ? result : undefined
  const page = current?.data?.page
  const back = boardLink(sessionId, selectedActivity ?? fallbackActivity)

  function reload() {
    setCursors([null])
    setRefresh(value => value + 1)
  }

  function select(activity: string | null) {
    setScope(activity)
    setCursors([null])
  }

  return <section className="student-diagnostic" aria-labelledby="student-diagnostic-title">
    <nav aria-label="Putanja"><Link to="/board">PLUS 5 Ploča</Link><span aria-hidden="true">›</span>
      <span>Pregled rada učenika</span></nav>
    <header className="student-diagnostic-header">
      <div><p>6.3 Aktivnost na Ploči</p><h1 id="student-diagnostic-title">Pregled rada pojedinog učenika</h1></div>
      <div className="student-diagnostic-actions ds-page-actions--below-global-profile">
        <Link to={back}>← Natrag na Ploču</Link>
        <button type="button" onClick={reload} disabled={!current}>Osvježi pregled</button>
      </div>
    </header>
    {!current && <p role="status">Učitavanje pregleda…</p>}
    {current?.error && <p role="alert">{current.error}</p>}
    {page && <>
      <section className="diagnostic-context" aria-label="Kontekst učenika">
        <div><small>Učenik</small><h2>{page.participantName}</h2></div>
        <div><small>Opseg</small><strong>{scope ? page.activities[0]?.name : 'Sve aktivnosti ovog sata'}</strong></div>
        <div><small>Stanje sata</small><strong>{sessionStatus(page.sessionStatus)}</strong></div>
      </section>
      {page.sessionStatus === 'Voided' && <p role="status">Poništen sat. Povijesni zapis nije aktualni dokaz.</p>}
      <div className="diagnostic-filter" aria-label="Opseg pregleda">
        {fallbackActivity && <button type="button" aria-pressed={scope === fallbackActivity}
          onClick={() => select(fallbackActivity)}>Odabrana aktivnost</button>}
        <button type="button" aria-pressed={scope === null} onClick={() => select(null)}>Sve aktivnosti ovog sata</button>
      </div>
      <div className="diagnostic-layout">
        <section aria-label="Pregled odgovora">
          {page.activities.length === 0 && <p>U ovom satu nema aktivnosti.</p>}
          {page.activities.map(activity => <LessonDiagnosticActivity key={activity.id} page={page} activity={activity} />)}
          {(cursors.length > 1 || current.data?.nextCursor) && <nav className="diagnostic-pagination" aria-label="Stranice pokušaja">
            <button type="button" disabled={cursors.length === 1} onClick={() => setCursors(items => items.slice(0, -1))}>Prethodna stranica</button>
            <span>Stranica {cursors.length}</span>
            <button type="button" disabled={!current.data?.nextCursor} onClick={() => {
              const next = current.data?.nextCursor
              if (next) setCursors(items => [...items, next])
            }}>Sljedeća stranica</button>
          </nav>}
        </section>
        <aside className="diagnostic-aside">
          <section className="diagnostic-card">
            <h2>Sažetak pregleda</h2>
            <dl><div><dt>Predani pokušaji</dt><dd>{page.activities.reduce((sum, activity) => sum + activity.submissionCount, 0)}</dd></div>
              <div><dt>Osvježeno</dt><dd>{time.format(new Date(page.readAtUtc))}</dd></div></dl>
          </section>
          {page.sessionStatus === 'InProgress' && <section className="diagnostic-card">
            <h2>Brze akcije</h2>
            <Link to={boardLink(sessionId, scope ?? page.currentActivityId, undefined, 'knowledge-block')}>Otvori Knowledge Block na Ploči</Link>
            <Link to={boardLink(sessionId, page.currentActivityId)}>Otvori aktivni zadatak na Ploči</Link>
          </section>}
        </aside>
      </div>
      {page.participantCount > 1 && <nav className="diagnostic-pagination" aria-label="Sudionici sata">
        {page.previousParticipantId && <Link to={participantLink(sessionId, page.previousParticipantId, scope)}>← Prethodni učenik</Link>}
        <span>{page.participantPosition} / {page.participantCount}</span>
        {page.nextParticipantId && <Link to={participantLink(sessionId, page.nextParticipantId, scope)}>Sljedeći učenik →</Link>}
      </nav>}
    </>}
  </section>
}

export function LessonDiagnosticActivity({ page, activity }: { page: DiagnosticPage; activity: DiagnosticActivity }) {
  return <article className="diagnostic-card diagnostic-activity">
    <h2>{activity.name}</h2>
    {!activity.feedbackVisible && <p className="diagnostic-notice">{feedbackPending}</p>}
    {activity.submissionCount === 0 && <p>Nema predanih odgovora.</p>}
    {activity.submissionCount > 0 && activity.segments.length === 0 && <p>Nema pokušaja na ovoj stranici.</p>}
    {activity.segments.map(segment =>
      <Segment key={segment.id} page={page} activity={activity} segment={segment} />)}
  </article>
}

function Segment({ page, activity, segment }: {
  page: DiagnosticPage; activity: DiagnosticActivity; segment: DiagnosticSegment
}) {
  return <section className="diagnostic-segment" aria-label={`${segment.title}, verzija ${segment.version}`}>
    <div className="diagnostic-segment-header">
      <div><h3>{segment.title}</h3><small>Verzija {segment.version} · {segment.endedAtUtc ? 'Raniji segment' : 'Trenutačni segment'}</small></div>
      <dl>
        <div><dt>Predani zadaci</dt><dd>{segment.submittedTasks} / {segment.eligibleTasks}</dd></div>
        <div><dt>Pokušaji</dt><dd>{segment.submissionCount}</dd></div>
        {activity.feedbackVisible && typeof segment.correctTasks === 'number' && segment.submittedTasks > 0 &&
          <div><dt>Točno</dt><dd>{segment.correctTasks} / {segment.submittedTasks}</dd></div>}
      </dl>
    </div>
    {segment.tasks.map(task => <Task key={task.id} page={page} activity={activity}
      task={task} currentSegment={segment.endedAtUtc === null} />)}
  </section>
}

function Task({ page, activity, task, currentSegment }: {
  page: DiagnosticPage; activity: DiagnosticActivity; task: DiagnosticTask; currentSegment: boolean
}) {
  return <details className="diagnostic-task">
    <summary><strong>{task.prompt}</strong><small>Zadatak · v{task.version}</small>
      {activity.feedbackVisible && task.possibleDifficulty && <span className="diagnostic-notice">Moguća poteškoća — provjeriti</span>}</summary>
    {task.knowledgeComponents.length > 0 && <ul className="diagnostic-components" aria-label="Knowledge Components">
      {task.knowledgeComponents.map((component, index) => <li key={`${component}-${index}`}>{component}</li>)}</ul>}
    {task.attempts.map(attempt => <section className="diagnostic-attempt" key={attempt.id}>
      <h4>Pokušaj {attempt.number}</h4><time dateTime={attempt.submittedAtUtc}>{time.format(new Date(attempt.submittedAtUtc))}</time>
      <dl>
        <div><dt>Izvorni odgovor</dt><dd><Answer value={attempt.original} visible={activity.feedbackVisible} /></dd></div>
        <div><dt>Efektivni odgovor</dt><dd><Answer value={attempt.effective} visible={activity.feedbackVisible} /></dd></div>
      </dl>
      {attempt.corrections.length > 0 && <section aria-label="Povijest ispravaka">
        <h5>Povijest ispravaka</h5><ol>{attempt.corrections.map(correction => <li key={correction.id}>
          <time dateTime={correction.correctedAtUtc}>{time.format(new Date(correction.correctedAtUtc))}</time> · Učitelj
          <p>{correction.reason}</p>
          <div><Answer value={correction.previous} visible={activity.feedbackVisible} /> → <Answer value={correction.revised} visible={activity.feedbackVisible} /></div>
        </li>)}</ol>
      </section>}
    </section>)}
    {page.sessionStatus === 'InProgress' && currentSegment &&
      (activity.status === 'InProgress' || activity.status === 'Paused') &&
      <Link to={boardLink(page.sessionId, activity.id, task.id)}>Otvori zadatak na Ploči</Link>}
  </details>
}

function Answer({ value, visible }: { value: DiagnosticAnswer; visible: boolean }) {
  return <span>{value.option}{value.text && ` · ${value.text}`}
    {visible && typeof value.isCorrect === 'boolean' && <span className={value.isCorrect ? 'diagnostic-correct' : 'diagnostic-incorrect'}>
      {value.isCorrect ? ' · Točno' : ' · Netočno'}
      {typeof value.earnedPoints === 'number' && typeof value.maxPoints === 'number' && ` (${value.earnedPoints}/${value.maxPoints})`}
    </span>}
  </span>
}

function sessionStatus(status: string) {
  if (status === 'Voided') return 'Poništen'
  if (status === 'Completed') return 'Završen'
  return 'U tijeku'
}
