import { useEffect, useRef, useState, type FormEvent } from 'react'
import { Link, useLocation, useNavigate, useParams } from 'react-router'
import { ApiError } from '../api/apiClient.ts'
import { historyReturnState, lessonHistoryDetailPath } from '../history/historyNavigation.ts'
import { readClosure, writeClosure, type ClosureCandidate, type LessonClosurePreview, type LessonClosureRecord } from './lessonClosureApi.ts'
import './LiveLessonSummaryPage.css'
import './LessonClosurePage.css'

const outcomes: Record<string, string> = {
  Achieved: 'Ostvaren', PartiallyAchieved: 'Djelomično ostvaren',
  NotAchieved: 'Nije ostvaren', InsufficientlyAssessed: 'Nije dovoljno procijenjeno',
}
const activityStatuses: Record<string, string> = {
  Pending: 'Čeka', InProgress: 'U tijeku', Paused: 'Pauzirano',
  Completed: 'Završeno', Partial: 'Djelomično izvedeno', Skipped: 'Preskočeno',
}
const assistance: Record<string, string> = {
  NotObserved: 'Pomoć nije opažena', Independent: 'Samostalno',
  MinorAssistance: 'Manja pomoć', SignificantAssistance: 'Značajna pomoć',
}
const notes = [
  { field: 'closureSummary', label: 'Bilješke za sat', max: 2000 },
  { field: 'observedDifficulties', label: 'Uočene poteškoće', max: 1000 },
  { field: 'followUpText', label: 'Sljedeći koraci', max: 1000 },
  { field: 'homeworkSuggestionText', label: 'Prijedlog domaće zadaće', max: 1000 },
] as const
const time = new Intl.DateTimeFormat('hr-HR', { dateStyle: 'medium', timeStyle: 'short', timeZone: 'Europe/Zagreb' })
type Choice = { disposition: 'IncludeAsEvidence' | 'ExcludeFromEvidence'; assistanceLevel?: string; exclusionReason?: string }

function message(error: unknown) {
  if (!(error instanceof ApiError)) return 'Zahtjev trenutačno nije moguće potvrditi. Pokušajte ponovno.'
  switch (error.code) {
    case 'lesson_closure_not_found': return 'Zapis sata nije dostupan.'
    case 'lesson_closure_lifecycle_conflict': return 'Stanje sata se promijenilo. Otvorite zapis završetka ili osvježite pregled.'
    case 'lesson_closure_stale_revision': return 'Sat je promijenjen. Osvježite i ponovno pregledajte podatke.'
    case 'lesson_closure_unresolved_activities': return 'Razriješite sve otvorene aktivnosti na Ploči.'
    case 'lesson_closure_evidence_ineligible': return 'Odabrani pokušaj više nije prihvatljiv za Evidence. Osvježite pregled.'
    case 'lesson_closure_calendar_conflict': return 'Povezani termin ne može se potvrditi. Osvježite pregled.'
    case 'lesson_closure_repair_required': return 'Poništavanje traži provjeru Evidence povijesti.'
    case 'lesson_closure_busy': return 'Sat je trenutačno zauzet. Ponovite zahtjev.'
    default: return 'Promjena trenutačno nije spremljena. Provjerite unesene podatke i pokušajte ponovno.'
  }
}

function useClosureRead<T>(id: string, view: 'closure-preview' | 'closure-record') {
  const [page, changePage] = useState(1)
  const [generation, setGeneration] = useState(0)
  const [result, setResult] = useState<{ id: string; page: number; generation: number; value?: T; error?: string }>()
  useEffect(() => {
    const controller = new AbortController()
    void readClosure<T>(id, view, page, controller.signal).then(value => {
      if (!controller.signal.aborted) setResult({ id, page, generation, value })
    }).catch((failure: unknown) => {
      if (!controller.signal.aborted) setResult(previous => ({
        id, page, generation, value: previous?.id === id ? previous.value : undefined, error: message(failure),
      }))
    })
    return () => controller.abort()
  }, [id, view, page, generation])
  const own = result?.id === id ? result : undefined
  const current = own?.page === page && own.generation === generation
  return { data: own?.value, error: current ? own?.error : undefined, loading: !current,
    changePage, reload: () => setGeneration(value => value + 1) }
}

function useClosureWrite(id: string) {
  const intent = useRef<{ key: string; operationId: string } | null>(null)
  const running = useRef(false)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string>()
  async function save(command: 'complete' | 'void', body: object) {
    if (running.current) return false
    const key = JSON.stringify([command, body])
    if (intent.current?.key !== key) intent.current = { key, operationId: crypto.randomUUID() }
    running.current = true
    setSaving(true)
    setError(undefined)
    try {
      await writeClosure(id, command, { ...body, operationId: intent.current.operationId })
      return true
    } catch (failure: unknown) {
      setError(message(failure))
      return false
    } finally {
      running.current = false
      setSaving(false)
    }
  }
  return { save, saving, error }
}

export function LessonClosurePage() {
  const { lessonSessionId = '' } = useParams()
  return <ClosureWorkspace key={lessonSessionId} id={lessonSessionId} />
}

function ClosureWorkspace({ id }: { id: string }) {
  const source = useClosureRead<LessonClosurePreview>(id, 'closure-preview')
  const board = `/board/sessions/${id}`
  return <section className="live-summary lesson-closure" aria-labelledby="lesson-closure-title">
    <nav aria-label="Putanja"><Link to={board}>PLUS 5 Ploča</Link><span aria-hidden="true">›</span>
      <Link to={`${board}/live-summary`}>Sažetak sata</Link><span aria-hidden="true">›</span><span>Završetak sata</span></nav>
    <header className="live-summary-header">
      <div><h1 id="lesson-closure-title">Završetak sata</h1>{source.data && <p>{source.data.goal}</p>}</div>
      <div className="live-summary-actions ds-page-actions--below-global-profile">
        <Link to={board}>Nastavi sat</Link><button type="button" disabled={source.loading} onClick={source.reload}>Osvježi pregled</button>
      </div>
    </header>
    {source.loading && <p role="status">Učitavanje pregleda…</p>}
    {source.error && <p role="alert">{source.error} <Link to={`${board}/closure-record`}>Otvori zapis završetka</Link></p>}
    {source.data && <ClosureForm key={source.data.revision} id={id} source={source} preview={source.data} />}
  </section>
}

function ClosureForm({ id, source, preview }: {
  id: string; source: ReturnType<typeof useClosureRead<LessonClosurePreview>>; preview: LessonClosurePreview
}) {
  const [goal, setGoal] = useState('')
  const [confirmed, setConfirmed] = useState(false)
  const [excludeUnselected, setExcludeUnselected] = useState(false)
  const [choices, setChoices] = useState<Record<string, Choice>>({})
  const navigate = useNavigate()
  const write = useClosureWrite(id)
  const locked = source.loading || Boolean(source.error) || write.saving
  const hasUnselected = Object.keys(choices).length < preview.candidateCount
  const board = `/board/sessions/${id}`

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (locked || !goal || !confirmed || preview.unresolvedActivities || (hasUnselected && !excludeUnselected)) return
    const form = new FormData(event.currentTarget)
    const evidenceChoices = Object.entries(choices).map(([attemptId, choice]) => ({ attemptId, ...choice }))
      .sort((left, right) => left.attemptId.localeCompare(right.attemptId))
    if (await write.save('complete', { expectedRevision: preview.revision, confirmed, goalOutcome: goal,
      evidenceChoices, excludeUnselected, ...Object.fromEntries(notes.map(({ field }) => [field, form.get(field)])) })) {
      void navigate(lessonHistoryDetailPath(id))
    }
  }

  return <form onSubmit={event => void submit(event)}>
    <p className="lesson-closure-notice"><strong>Sat je još u tijeku.</strong> Završetak zaključava izvođenje i sprema potvrđene podatke.</p>
    {preview.unresolvedActivities > 0 && <p className="lesson-closure-notice" role="status">
      Otvorene aktivnosti: {preview.unresolvedActivities}. <Link to={board}>Razriješi aktivnosti na Ploči</Link>.
    </p>}
    <div className="lesson-closure-grid">
      <div className="lesson-closure-column">
        <section className="live-summary-panel">
          <h2>Sažetak izvedbe sata</h2>
          <p>Ready plan · verzija {preview.versionNumber} · {preview.plannedTargetMinutes} min</p>
          <table className="lesson-closure-activity-table">
            <thead><tr><th>Aktivnost</th><th>Planirano</th><th>Izvedba</th></tr></thead>
            <tbody>{preview.activities.map(item => <tr key={item.id}>
              <th scope="row">{item.runtimeOrder + 1}. {item.name}</th>
              <td>{item.plannedOrder === null ? 'Ad-hoc' : `#${item.plannedOrder + 1} · ${item.plannedMinutes} min`}</td>
              <td>{activityStatuses[item.status]}{item.statusReason && <small>{item.statusReason}</small>}</td>
            </tr>)}</tbody>
          </table>
          <Link to={`${board}/live-summary`}>Otvori detaljni sažetak sata</Link>
        </section>
        <section className="live-summary-panel">
          <h2>Cilj sata i završne bilješke</h2>
          <fieldset disabled={locked}>
            <label>Status cilja
              <select value={goal} onChange={event => setGoal(event.target.value)} required>
                <option value="">Odaberi status</option>
                {Object.entries(outcomes).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
              </select>
            </label>
            {notes.map(({ field, label, max }) => <label key={field}>{label}<textarea name={field} maxLength={max} rows={2} /></label>)}
          </fieldset>
        </section>
      </div>
      <section className="live-summary-panel" aria-label="Evidence za završetak">
        <h2>Evidence za završetak</h2>
        <p>{preview.candidateCount} kandidata · {preview.unpublishedDeferredCandidates} čeka objavu povratne informacije</p>
        {preview.candidates.length === 0 && <p>Nema kandidata za prikaz.</p>}
        <ul className="lesson-closure-candidates">{preview.candidates.map(item => <Candidate key={item.attemptId} item={item}
          choice={choices[item.attemptId]} locked={locked} change={choice => setChoices(previous => ({ ...previous, [item.attemptId]: choice }))} />)}</ul>
        <ClosurePager page={preview.page} next={preview.hasNext} locked={locked} change={source.changePage} />
      </section>
    </div>
    <div className="live-summary-panel lesson-closure-confirm">
      {hasUnselected && <label><input type="checkbox" checked={excludeUnselected} disabled={locked}
        onChange={event => setExcludeUnselected(event.target.checked)} /> Potvrđujem izostavljanje svih kandidata koje nisam uključio/la.</label>}
      <label><input type="checkbox" checked={confirmed} disabled={locked}
        onChange={event => setConfirmed(event.target.checked)} /> Potvrđujem pregled aktivnosti i završetak sata.</label>
      {write.error && <p role="alert">{write.error}</p>}
      <button className="lesson-closure-primary" type="submit"
        disabled={locked || !confirmed || !goal || preview.unresolvedActivities > 0 || (hasUnselected && !excludeUnselected)}>
        {write.saving ? 'Spremanje…' : 'Spremi i završi'}
      </button>
    </div>
  </form>
}

function Candidate({ item, choice, locked, change }: {
  item: ClosureCandidate; choice?: Choice; locked: boolean; change: (choice: Choice) => void
}) {
  const include = choice?.disposition === 'IncludeAsEvidence'
  return <li>
    <strong>{item.participantName}</strong>
    <small>{item.activityName} · {item.materialTitle} v{item.materialVersionNumber}</small>
    <p>{item.taskPrompt} <small>v{item.taskVersionNumber}</small></p>
    {item.eligibility === 'DeferredPending' ? <p>Povratna informacija čeka objavu. Izostavljeno iz Evidencea.</p>
      : <><p>{typeof item.effectiveScore === 'number' && <>Efektivni rezultat {item.effectiveScore} / 1</>}
        {item.eligibility === 'NotEligible' && <> · Kandidat nije prihvatljiv za Evidence.</>}</p>
      {item.eligibility === 'Eligible' && <label><input type="checkbox" checked={include} disabled={locked}
        onChange={event => change(event.target.checked ? { disposition: 'IncludeAsEvidence', assistanceLevel: 'NotObserved' }
          : { disposition: 'ExcludeFromEvidence' })} /> Uključi u Evidence</label>}
      {include ? <label>Opažena pomoć<select value={choice?.assistanceLevel ?? 'NotObserved'} disabled={locked}
        onChange={event => change({ disposition: 'IncludeAsEvidence', assistanceLevel: event.target.value })}>
        {Object.entries(assistance).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
      </select></label> : <label>Razlog izostavljanja (neobavezno)<input type="text" maxLength={500}
        value={choice?.exclusionReason ?? ''} disabled={locked}
        onChange={event => change({ disposition: 'ExcludeFromEvidence', exclusionReason: event.target.value })} /></label>}
      </>}
  </li>
}

function ClosurePager({ page, next, locked, change }: { page: number; next: boolean; locked: boolean; change: (page: number) => void }) {
  return page > 1 || next ? <nav className="live-summary-pages" aria-label="Stranice Evidence zapisa">
    <button type="button" disabled={locked || page === 1} onClick={() => change(page - 1)}>Prethodna</button>
    <span>Stranica {page}</span>
    <button type="button" disabled={locked || !next} onClick={() => change(page + 1)}>Sljedeća</button>
  </nav> : null
}

export function LessonClosureRecordPage() {
  const { lessonSessionId = '' } = useParams()
  return <RecordWorkspace key={lessonSessionId} id={lessonSessionId} />
}

function RecordWorkspace({ id }: { id: string }) {
  const source = useClosureRead<LessonClosureRecord>(id, 'closure-record')
  const record = source.data
  const history = historyReturnState(useLocation().state)
  const [confirm, setConfirm] = useState(false)
  const [invalidate, setInvalidate] = useState(false)
  const write = useClosureWrite(id)
  const board = `/board/sessions/${id}`
  const locked = source.loading || Boolean(source.error) || write.saving
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!record || record.status !== 'Completed' || !confirm || !invalidate || locked) return
    const form = new FormData(event.currentTarget)
    if (await write.save('void', { expectedRevision: record.revision, voidReason: form.get('reason'),
      confirmed: confirm, confirmedEvidenceInvalidation: invalidate })) {
      setConfirm(false)
      setInvalidate(false)
      source.reload()
    }
  }
  return <section className="live-summary lesson-closure" aria-labelledby="lesson-closure-title">
    <nav aria-label="Putanja"><Link to={board}>PLUS 5 Ploča</Link><span aria-hidden="true">›</span><span>Zapis završetka</span></nav>
    <header className="live-summary-header"><h1 id="lesson-closure-title">Zapis završetka sata</h1>
      <div className="live-summary-actions ds-page-actions--below-global-profile">
        {record && <Link to={history?.historyReturn ?? '/history'} state={history?.listState}>Povijest sati</Link>}
        <Link to={`${board}/live-summary`}>Sažetak sata</Link><button type="button" disabled={locked} onClick={source.reload}>Osvježi zapis</button>
      </div></header>
    {source.loading && <p role="status">Učitavanje zapisa…</p>}
    {source.error && <p role="alert">{source.error}</p>}
    {record && <div className="lesson-closure-grid">
      <section className="live-summary-panel">
        <h2>{record.status === 'Voided' ? 'Poništen sat' : 'Završen sat'}</h2>
        <p>Završen {time.format(new Date(record.completedAtUtc))}</p>
        <p>Status cilja: {outcomes[record.goalOutcome]}</p>
        {record.voidedAtUtc && <><p>Poništen {time.format(new Date(record.voidedAtUtc))}</p><p>{record.voidReason}</p></>}
        {notes.map(({ field, label }) => record[field] && <div key={field}><h3>{label}</h3><p className="lesson-closure-text">{record[field]}</p></div>)}
        <h3>Potvrđeni Evidence odabiri</h3>
        {record.evidenceManifest.length === 0 && <p>Nema zapisa na ovoj stranici.</p>}
        <ul>{record.evidenceManifest.map(item => <li key={item.attemptId}>
          {item.evidenceRootId ? 'Uključen pri završetku' : 'Izostavljen pri završetku'}
          {item.exclusionReason && <> · {item.exclusionReason}</>}</li>)}</ul>
        <ClosurePager page={record.page} next={record.hasNext} locked={locked} change={source.changePage} />
      </section>
      {record.status === 'Completed' && <Link className="ds-action ds-action--secondary"
        to={`/homework/new?source=${id}`}>Izradi domaću zadaću iz sata</Link>}
      {record.status === 'Completed' && <form className="live-summary-panel" onSubmit={event => void submit(event)}>
        <h2>Poništavanje završenog sata</h2>
        <p>Poništavanje invalidira pripadajući aktivni Evidence i čuva povijest sata.</p>
        <fieldset disabled={locked}>
          <label>Razlog poništavanja<textarea name="reason" minLength={10} maxLength={500} required /></label>
          <label><input type="checkbox" checked={confirm} onChange={event => setConfirm(event.target.checked)} /> Potvrđujem poništavanje sata.</label>
          <label><input type="checkbox" checked={invalidate} onChange={event => setInvalidate(event.target.checked)} /> Potvrđujem invalidaciju Evidencea ovog sata.</label>
          <button type="submit" disabled={!confirm || !invalidate}>{write.saving ? 'Spremanje…' : 'Poništi sat'}</button>
          {write.error && <p role="alert">{write.error}</p>}
        </fieldset>
      </form>}
    </div>}
  </section>
}
