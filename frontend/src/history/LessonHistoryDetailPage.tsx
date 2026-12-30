import { useCallback, useState } from 'react'
import { Link, useLocation, useParams } from 'react-router'
import { ApiError } from '../api/apiClient.ts'
import { LessonAccuracy, LessonActivityHistoryPanel } from '../board/LiveLessonSummaryPage.tsx'
import { HistoricalAttemptPanel } from './HistoricalAttemptPanel.tsx'
import { HistoryEvidencePanel, HistoryPager } from './LessonHistoryEvidencePanel.tsx'
import { historyDate } from './historyDate.ts'
import { historyReturnState, lessonHistoryDetailPath } from './historyNavigation.ts'
import { goalOutcomes } from './lessonHistoryApi.ts'
import { getLessonHistoryDetail, type HistoryDetailScope, type LessonHistoryDetail } from './lessonHistoryDetailApi.ts'
import { useHistoryRead } from './useHistoryRead.ts'
import './LessonHistoryPage.css'
import './LessonHistoryDetailPage.css'

const statuses = { Pending: 'Čeka', InProgress: 'U tijeku', Paused: 'Pauzirano', Completed: 'Završeno',
  Partial: 'Djelomično izvedeno', Skipped: 'Preskočeno' } as const
type DetailChange = (values: Partial<HistoryDetailScope>) => void

export function LessonHistoryDetailPage() {
  const { lessonSessionId = '' } = useParams()
  return <HistoryDetailWorkspace key={lessonSessionId} sessionId={lessonSessionId} />
}

function HistoryDetailWorkspace({ sessionId }: { sessionId: string }) {
  const navigation = historyReturnState(useLocation().state)
  const back = navigation?.historyReturn ?? '/history'
  const filters = new URLSearchParams(back.split('?')[1] ?? '')
  filters.delete('cursor')
  if (navigation?.listState?.search) filters.set('search', navigation.listState.search)
  const [scope, setScope] = useState<Partial<HistoryDetailScope>>({})
  const [participant, setParticipant] = useState<string>()
  for (const [key, value] of Object.entries(scope)) if (value !== null && value !== 1) filters.set(key, String(value))
  const requestKey = filters.toString()
  const request = useHistoryRead(useCallback(signal => getLessonHistoryDetail(sessionId, requestKey, signal), [sessionId, requestKey]), true)
  const detail = request.data
  const change: DetailChange = values => setScope(current => ({ ...current, ...values }))

  return <section className="history-page history-detail" aria-labelledby="history-detail-title">
    <nav aria-label="Putanja"><Link to="/board">PLUS 5 Ploča</Link><span aria-hidden="true">›</span>
      <Link to={back} state={navigation?.listState}>Povijest sati</Link><span aria-hidden="true">›</span><span>Detalj održanog sata</span></nav>
    <header className="history-heading">
      <div><h1 id="history-detail-title">Detalj održanog sata</h1>{detail && <>
        <span className={`history-status history-status--${detail.voidedAtUtc ? 'voided' : 'completed'}`}>
          {detail.voidedAtUtc ? 'Poništen sat' : 'Održan sat'}</span>
        <p>{detail.summary.goal}{detail.contextName ? ` · ${detail.contextName}` : ''}</p>
        <small>{historyDate(detail.startedAtUtc, detail.timeZoneId)} – {historyDate(detail.completedAtUtc, detail.timeZoneId)}</small>
      </>}</div>
      <div className="history-actions ds-page-actions--below-global-profile">
        <Link className="ds-action ds-action--secondary" to={back} state={navigation?.listState}>Natrag na povijest</Link>
      </div>
    </header>
    {request.isPending && <p role="status" className={detail ? 'history-sr-only' : 'history-message'}>Učitavanje povijesnog zapisa…</p>}
    {request.isError && <div role="alert" className="history-message">
      <p>{request.error instanceof ApiError && request.error.status === 404
        ? 'Povijesni zapis nije dostupan u ovom kontekstu.' : 'Povijesni zapis trenutačno nije moguće učitati.'}</p>
      <button type="button" onClick={request.refetch}>Pokušaj ponovno</button>
    </div>}
    {detail && <>
      <HistoryHeaderDetails detail={detail} />
      <div className="history-detail-grid">
        <div className="history-detail-main">
          <HistoryTimeline detail={detail} change={change} />
          {detail.summary.history && <LessonActivityHistoryPanel history={detail.summary.history}
            page={detail.scope.historyPage} change={historyPage => change({ historyPage })} />}
          <HistoryParticipants detail={detail} change={change} participant={participant} selectParticipant={setParticipant} />
        </div>
        <aside className="history-detail-main">
          <HistoryEvidencePanel detail={detail} change={change} />
          <HistoryNotes detail={detail} />
          {!detail.voidedAtUtc && <Link className="ds-action ds-action--secondary"
            to={`/homework/new?source=${sessionId}`}>Izradi domaću zadaću iz sata</Link>}
          {detail.dossierStudentId && <section className="history-panel">
            <h2>Povezani linkovi</h2><ul><li><Link to={`/students/${detail.dossierStudentId}`}>Digitalni dosje učenika</Link></li>
              <li><Link to={`/students/${detail.dossierStudentId}/knowledge`}>Trenutačno stanje znanja</Link></li></ul>
          </section>}
        </aside>
      </div>
      <footer className="history-detail-footer">
        <nav aria-label="Susjedni sati">
          {detail.previousSessionId ? <Link className="ds-action ds-action--secondary" state={navigation}
            to={lessonHistoryDetailPath(detail.previousSessionId)}>← Prethodni sat</Link> : <button type="button" disabled>← Prethodni sat</button>}
          {detail.nextSessionId ? <Link className="ds-action ds-action--secondary" state={navigation}
            to={lessonHistoryDetailPath(detail.nextSessionId)}>Sljedeći sat →</Link> : <button type="button" disabled>Sljedeći sat →</button>}
        </nav>
        <Link className="ds-action ds-action--primary" to="/lesson-plans">Pripremi sljedeći sat</Link>
      </footer>
    </>}
  </section>
}

function HistoryHeaderDetails({ detail }: { detail: LessonHistoryDetail }) {
  const { summary, voidedAtUtc } = detail
  return <>
    {voidedAtUtc && <section className="history-panel history-void" aria-label="Poništavanje sata">
      <h2>Audit poništavanja</h2><p>{historyDate(voidedAtUtc, detail.timeZoneId)} · {detail.voidReason}</p>
      <p>Izvorni završetak i povijesni rezultati ostaju vidljivi za pregled poništenog zapisa.</p>
      {detail.audit.length > 0 && <ol>{detail.audit.map(item => <li key={item.action}>
        {item.action === 'LESSON_COMPLETED' ? 'Završetak' : 'Poništavanje'} · {historyDate(item.occurredAtUtc, detail.timeZoneId)}
      </li>)}</ol>}
    </section>}
    <dl className="history-panel history-detail-overview">
      <div><dt>Cilj sata</dt><dd>{goalOutcomes[detail.goalOutcome]}</dd></div>
      <div><dt>Ready plan</dt><dd>Verzija {summary.baselineVersionNumber}</dd></div>
      <div><dt>Vrsta sata</dt><dd>{summary.isGroup ? 'Grupni' : 'Individualni'}</dd></div>
      <div><dt>Planirano trajanje</dt><dd>{summary.time.plannedTotalMinutes} min</dd></div>
      <div><dt>Proteklo od početka</dt><dd>{elapsed(summary.time.elapsedSeconds)}</dd></div>
      <div><dt>Izmjereno aktivno</dt><dd>{elapsed(summary.time.measuredActiveSeconds)}</dd></div>
      {detail.calendarStatus === 'Held' && <div><dt>Kalendarski termin</dt><dd>Održan</dd></div>}
      {detail.scheduledStartsAtUtc && detail.scheduledEndsAtUtc && detail.scheduledTimeZoneId && <div>
        <dt>Zakazani interval</dt><dd>{historyDate(detail.scheduledStartsAtUtc, detail.scheduledTimeZoneId)} –
          {' '}{historyDate(detail.scheduledEndsAtUtc, detail.scheduledTimeZoneId)}</dd></div>}
    </dl>
  </>
}

function HistoryTimeline({ detail, change }: { detail: LessonHistoryDetail; change: DetailChange }) {
  const { summary, scope } = detail
  return <section className="history-panel">
    <h2>Planirano i izvedeno</h2>
    {scope.activityId && <button type="button" onClick={() => change({ activityId: null, historyPage: 1, activityPage: 1 })}>Sve aktivnosti</button>}
    {summary.activities.items.length === 0 && <p>Nema aktivnosti na ovoj stranici.</p>}
    <ol className="history-detail-timeline">{summary.activities.items.map(item => <li key={item.id}>
      <div><strong>{item.name}</strong><small>{item.origin === 'AdHoc' ? 'Ad-hoc' : `Planirano mjesto ${(item.plannedSortOrder ?? 0) + 1}`}
        {' · '}Izvedbeno mjesto {item.runtimeSortOrder + 1}</small></div>
      <dl><div><dt>Planirano</dt><dd>{item.plannedDurationMinutes === null ? '—' : `${item.plannedDurationMinutes} min`}</dd></div>
        <div><dt>Aktivno</dt><dd>{elapsed(item.measuredActiveSeconds)}</dd></div>
        <div><dt>Stvarni start</dt><dd>{item.startedAtUtc ? `${item.actualStartOrder ?? '—'} · ${historyDate(item.startedAtUtc, detail.timeZoneId)}` : '—'}</dd></div>
        <div><dt>Status</dt><dd>{statuses[item.status]}</dd></div></dl>
      {item.statusReason && <p>{item.statusReason}</p>}
      {item.id !== scope.activityId && <button type="button"
        onClick={() => change({ activityId: item.id, activityPage: 1, historyPage: 1 })}>Povijest aktivnosti</button>}
    </li>)}</ol>
    <HistoryPager label="Stranice aktivnosti" page={scope.activityPage} next={summary.activities.hasNext} change={activityPage => change({ activityPage })} />
  </section>
}

function HistoryParticipants({ detail, change, participant, selectParticipant }: {
  detail: LessonHistoryDetail; change: DetailChange; participant?: string; selectParticipant: (id: string) => void
}) {
  const { summary, scope } = detail
  const selected = participant ?? (!summary.isGroup ? summary.participants.items[0]?.id : undefined)
  return <>
    <section className="history-panel">
      <h2>{summary.isGroup ? 'Rezultati sudionika' : 'Rezultat učenika'}</h2>
      <div className="history-detail-result"><strong>{scope.activityId ? 'Točnost aktivnosti' : 'Točnost u aktivnostima'}</strong>
        <LessonAccuracy accuracy={summary.accuracy} /></div>
      <p>Predani pokušaji {summary.coverage.submittedAttemptCount} · Sudionici bez predaje {summary.coverage.participantsWithoutSubmissionCount}</p>
      {summary.participants.items.length === 0 && <p>Nema sudionika na ovoj stranici.</p>}
      <ul className="history-detail-roster">{summary.participants.items.map(item => <li key={item.id}>
        <div><strong>{item.name}</strong><small>{item.submissionStatus === 'NoSubmission' ? 'Bez predaje' : `Pokušaji ${item.submittedAttemptCount}`}</small></div>
        <LessonAccuracy accuracy={item.accuracy} />
        <button type="button" aria-pressed={selected === item.id} onClick={() => selectParticipant(item.id)}>Pokušaji učenika</button>
      </li>)}</ul>
      <HistoryPager label="Stranice sudionika" page={scope.participantPage} next={summary.participants.hasNext}
        change={participantPage => change({ participantPage })} />
    </section>
    {selected && <HistoricalAttemptPanel key={`${selected}/${scope.activityId ?? ''}`} sessionId={summary.sessionId}
      participantId={selected} activityId={scope.activityId} />}
  </>
}

function HistoryNotes({ detail }: { detail: LessonHistoryDetail }) {
  const { notes } = detail
  return <section className="history-panel history-notes"><h2>Bilješke učitelja</h2>
    <p>{notes.summary ?? 'Nema završne bilješke.'}</p>
    {notes.observedDifficulties && <><h3>Evidentirane poteškoće</h3><p>{notes.observedDifficulties}</p></>}
    <h3>Prijedlog domaće zadaće</h3><p>{notes.homeworkSuggestion ?? 'Nema prijedloga.'}</p>
    <h3>Sljedeći korak</h3><p>{notes.followUp ?? 'Nema zabilježenog koraka.'}</p>
  </section>
}

function elapsed(seconds: number | null) {
  if (seconds === null) return 'Nije dostupno'
  return `${Math.floor(seconds / 60)} min ${seconds % 60} s`
}
