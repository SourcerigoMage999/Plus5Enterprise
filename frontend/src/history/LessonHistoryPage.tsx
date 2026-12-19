import { useCallback, useState, type FormEvent } from 'react'
import { Link, useLocation, useSearchParams } from 'react-router'
import { CalendarDays, Clock3, Search, SlidersHorizontal, Target } from 'lucide-react'
import { ApiError } from '../api/apiClient.ts'
import { HistoryOptionPicker } from './HistoryOptionPicker.tsx'
import { getLessonHistory, goalOutcomes, type LessonHistoryOverview, type LessonHistoryRow } from './lessonHistoryApi.ts'
import { lessonHistoryDetailPath, type HistoryListState, type HistoryReturnState } from './historyNavigation.ts'
import { useHistoryRead } from './useHistoryRead.ts'
import './LessonHistoryPage.css'

const boolFilters = [
  ['hasDifficulty', 'Zabilježena poteškoća'], ['hasHomeworkSuggestion', 'Prijedlog domaće zadaće'],
  ['hasFollowUp', 'Zabilježeni sljedeći korak'],
] as const
const optionFilters = [
  ['programId', 'Program', 'Program materijala'], ['schoolGradeId', 'Grade', 'Razred materijala'],
  ['knowledgeComponentId', 'Topic', 'Tema / Knowledge Component'], ['materialVersionId', 'Material', 'Korišteni materijal'],
] as const

export function LessonHistoryPage() {
  const [parameters, setParameters] = useSearchParams()
  const location = useLocation()
  const listState = location.state as HistoryListState | null
  const search = listState?.search ?? ''
  const request = new URLSearchParams(parameters)
  if (search) request.set('search', search)
  const key = request.toString()
  const query = useHistoryRead(useCallback(signal => getLessonHistory(new URLSearchParams(key), signal), [key]))
  const [showFilters, setShowFilters] = useState(false)
  const [showContext, setShowContext] = useState(false)
  const result = query.data

  function apply(values: Readonly<Record<string, string>>, nextSearch = search) {
    const updated = new URLSearchParams(parameters)
    updated.delete('cursor')
    Object.entries(values).forEach(([name, value]) => { if (value) updated.set(name, value); else updated.delete(name) })
    setParameters(updated, { state: { search: nextSearch } satisfies HistoryListState })
  }

  function paginate(direction: 'next' | 'previous') {
    const updated = new URLSearchParams(parameters)
    const stack = [...(listState?.previousCursors ?? [])]
    const cursor = direction === 'next' ? result?.nextCursor : stack.pop()
    if (direction === 'next') stack.push(parameters.get('cursor') ?? '')
    if (cursor) updated.set('cursor', cursor); else updated.delete('cursor')
    setParameters(updated, { state: { search, previousCursors: stack } satisfies HistoryListState })
  }

  function submitSearch(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const term = new FormData(event.currentTarget).get('search')?.toString().trim() ?? ''
    apply({}, term)
  }

  const returnState: HistoryReturnState = { historyReturn: `/history${location.search}`, listState }
  const filtered = Boolean(search) || [...parameters.keys()].some(field => field !== 'cursor' && field !== 'pageSize' && field !== 'oldestFirst')

  return <section className="history-page" aria-labelledby="history-title">
    <nav aria-label="Putanja"><Link to="/board">PLUS 5 Ploča</Link><span aria-hidden="true">›</span><span>Povijest sati</span></nav>
    <header className="history-heading">
      <div><h1 id="history-title">Povijest sati</h1><p>Pregled održanih i poništenih sati</p></div>
      <div className="history-actions ds-page-actions--below-global-profile">
        <form role="search" onSubmit={submitSearch} key={search}>
          <label className="history-sr-only" htmlFor="history-search">Pretraži sate</label>
          <input id="history-search" type="search" name="search" placeholder="Pretraži sate…" maxLength={120} defaultValue={search} />
          <button type="submit" aria-label="Pokreni pretragu"><Search size={18} /></button>
        </form>
        <button type="button" aria-expanded={showFilters} onClick={() => setShowFilters(value => !value)}>
          <SlidersHorizontal size={17} /> Filteri
        </button>
      </div>
    </header>
    <div className="history-grid">
      <div className="history-main">
        <div className="history-toolbar">
          <button type="button" aria-expanded={showContext} onClick={() => setShowContext(value => !value)}>
            {result?.contextName ?? 'Svi učenici i grupe'} <span aria-hidden="true">⌄</span>
          </button>
          {filtered && <button type="button" onClick={() => setParameters({}, { state: null })}>Očisti filtre</button>}
          {result && <p>Ukupno sati <strong>{result.totalCount}</strong></p>}
        </div>
        {showContext && <div className="history-filters">
          <HistoryOptionPicker kind="Student" label="Učenik" value={parameters.get('studentId') ?? ''}
            change={id => { apply({ studentId: id, groupId: '' }); setShowContext(false) }} />
          <HistoryOptionPicker kind="Group" label="Grupa" value={parameters.get('groupId') ?? ''}
            change={id => { apply({ groupId: id, studentId: '' }); setShowContext(false) }} />
        </div>}
        {showFilters && <div className="history-filters">
          <label>Od datuma<input type="date" value={parameters.get('from') ?? ''} onChange={event => apply({ from: event.target.value })} /></label>
          <label>Do datuma<input type="date" value={parameters.get('through') ?? ''} onChange={event => apply({ through: event.target.value })} /></label>
          <FilterSelect name="kind" label="Vrsta sata" parameters={parameters} apply={apply}
            options={{ Individual: 'Individualni', Group: 'Grupni' }} />
          <FilterSelect name="status" label="Status sata" parameters={parameters} apply={apply}
            options={{ Completed: 'Održan', Voided: 'Poništen' }} />
          <FilterSelect name="goalOutcome" label="Cilj sata" parameters={parameters} apply={apply} options={goalOutcomes} />
          {boolFilters.map(([name, label]) => <FilterSelect key={name} name={name} label={label} parameters={parameters}
            apply={apply} options={{ true: 'Da', false: 'Ne' }} />)}
          {optionFilters.map(([name, kind, label]) => <HistoryOptionPicker key={name} kind={kind} label={label}
            value={parameters.get(name) ?? ''} change={id => apply({ [name]: id })} />)}
        </div>}
        {query.isPending && <p className="history-message" role="status">Učitavanje povijesti sati…</p>}
        {query.isError && <div className="history-message" role="alert">
          <p>{query.error instanceof ApiError && query.error.status === 404 ? 'Odabrani kontekst nije dostupan.'
            : query.error instanceof ApiError && query.error.status === 400 ? 'Provjerite filtre ili se vratite na prvu stranicu.'
            : 'Povijest sati trenutačno nije dostupna.'}</p>
          <button type="button" onClick={() => void query.refetch()}>Pokušaj ponovno</button>
        </div>}
        {result && <>
          {result.items.length === 0 && <div className="history-message">
            <h2>{filtered ? 'Nema rezultata za odabrane filtre' : 'Nema održanih sati'}</h2>
            <p>{filtered ? 'Promijenite pretragu ili očistite filtre.' : 'Sat će se pojaviti ovdje nakon potvrđenog završetka.'}</p>
          </div>}
          <ul className="history-list">
            {result.items.map(row => <HistoryItem row={row} timeZone={result.timeZoneId} returnState={returnState} key={row.lessonSessionId} />)}
          </ul>
          <div className="history-pagination" aria-label="Paginacija i redoslijed povijesti">
            <div>
              <button type="button" disabled={!listState?.previousCursors?.length} onClick={() => paginate('previous')}>Prethodna</button>
              <button type="button" disabled={!result.nextCursor} onClick={() => paginate('next')}>Sljedeća</button>
            </div>
            <label>Redoslijed<select value={parameters.get('oldestFirst') ?? ''} onChange={event => apply({ oldestFirst: event.target.value })}>
              <option value="">Najnoviji prvo</option><option value="true">Najstariji prvo</option>
            </select></label>
            <label>Prikaži<select value={parameters.get('pageSize') ?? '25'} onChange={event => apply({ pageSize: event.target.value })}>
              {[5, 10, 25, 50].map(size => <option key={size}>{size}</option>)}
            </select></label>
          </div>
        </>}
      </div>
      <aside className="history-sidebar">
        {result && <QuickOverview overview={result.overview} />}
        {parameters.has('studentId') && result?.contextName && <section className="history-panel"><h2>Korisni linkovi</h2><ul>
          <li><Link to={`/students/${parameters.get('studentId')}`}>Digitalni dosje učenika</Link></li>
          <li><Link to={`/students/${parameters.get('studentId')}/knowledge`}>Analiza znanja učenika</Link></li>
        </ul></section>}
      </aside>
    </div>
  </section>
}

function FilterSelect({ name, label, parameters, apply, options }: {
  name: string; label: string; parameters: URLSearchParams; apply: (entries: Record<string, string>) => void;
  options: Readonly<Record<string, string>>
}) {
  return <label>{label}<select value={parameters.get(name) ?? ''} onChange={event => apply({ [name]: event.target.value })}>
    <option value="">Sve</option>{Object.entries(options).map(([value, text]) => <option key={value} value={value}>{text}</option>)}
  </select></label>
}

function HistoryItem({ row, timeZone, returnState }: { row: LessonHistoryRow; timeZone: string; returnState: HistoryReturnState }) {
  const start = new Date(row.startedAtUtc)
  const date = new Intl.DateTimeFormat('hr-HR', { timeZone, weekday: 'short', day: 'numeric', month: 'short', year: 'numeric' })
  const parts = date.formatToParts(start)
  const part = (type: Intl.DateTimeFormatPartTypes) => parts.find(item => item.type === type)?.value
  const formatRange = (from: string, to: string, zone: string) => {
    const formatter = new Intl.DateTimeFormat('hr-HR', { timeZone: zone, hour: '2-digit', minute: '2-digit' })
    return `${formatter.format(new Date(from))} – ${formatter.format(new Date(to))}`
  }
  const schedule = scheduledInterval(row, formatRange)
  const accuracy = row.accuracy.status === 'Available' && row.accuracy.percent !== undefined
    ? new Intl.NumberFormat('hr-HR', { style: 'percent', maximumFractionDigits: 1 }).format(row.accuracy.percent / 100)
    : row.accuracy.status === 'HiddenPendingFeedback' ? 'Skriveno do objave' : 'Nije dostupno'

  return <li className="history-row">
    <time className="history-date" dateTime={row.startedAtUtc} aria-label={date.format(start)}>
      <span>{part('weekday')}</span><strong>{part('day')}</strong><span>{part('month')} {part('year')}</span>
      <small>{formatRange(row.startedAtUtc, row.completedAtUtc, timeZone)}</small>
    </time>
    <div className="history-row-title"><h2>{row.planGoal}</h2><small>Cilj plana</small>
      <p>{row.contextName ?? (row.isGroup ? 'Grupni sat' : 'Individualni sat')}{row.isGroup && row.contextName ? ' · Grupni sat' : ''}</p>
      {row.topic && <span className="history-topic">{row.topic}</span>}
      {(row.materialProgram || row.materialGrade) && <small>Materijali · {[row.materialProgram, row.materialGrade].filter(Boolean).join(' · ')}</small>}
      {schedule && <small>{schedule}</small>}
    </div>
    <dl className="history-metrics">
      <div><dt>Proteklo</dt><dd>{duration(row.elapsedSeconds)}</dd></div>
      <div><dt>Cilj sata</dt><dd>{goalOutcomes[row.goalOutcome]}</dd></div>
      {row.status === 'Completed' && <div><dt>{row.participantAccuracy ? 'Točnost učenika' : 'Točnost u aktivnostima'}</dt><dd>{accuracy}</dd></div>}
    </dl>
    <div className="history-row-action">
      <span className={`history-status history-status--${row.status.toLowerCase()}`}>{row.status === 'Voided' ? 'Poništen' : 'Održan'}</span>
      <Link to={lessonHistoryDetailPath(row.lessonSessionId)} state={returnState}>Otvori detalj sata</Link>
    </div>
  </li>
}

function scheduledInterval(row: LessonHistoryRow, format: (from: string, to: string, zone: string) => string) {
  if (!row.scheduledStartsAtUtc || !row.scheduledEndsAtUtc) return null
  if (!row.scheduledTimeZoneId) return 'Vremenska zona termina nije dostupna'
  try {
    return `Zakazano ${format(row.scheduledStartsAtUtc, row.scheduledEndsAtUtc, row.scheduledTimeZoneId)} (${row.scheduledTimeZoneId})`
  } catch (error) {
    if (!(error instanceof RangeError)) throw error
    return 'Vremenska zona termina nije dostupna'
  }
}

function QuickOverview({ overview }: { overview: LessonHistoryOverview }) {
  const period = new Intl.DateTimeFormat('hr-HR', { dateStyle: 'medium', timeZone: 'UTC' }).formatRange(
    new Date(`${overview.from}T00:00:00Z`), new Date(`${overview.through}T00:00:00Z`))
  return <section className="history-panel" aria-labelledby="history-overview-title">
    <header className="history-overview-heading"><div><h2 id="history-overview-title">Brzi pregled</h2><p>{period}</p></div>
      <Link to="/lesson-plans" className="history-prepare">Pripremi novi sat</Link></header>
    <dl className="history-overview">
      <div><dt><CalendarDays size={15} /> Održani sati</dt><dd>{overview.completed}</dd></div>
      <div><dt><Clock3 size={15} /> Prosječno proteklo</dt><dd>{overview.averageElapsedSeconds === null ? '—' : duration(overview.averageElapsedSeconds)}</dd></div>
      <div><dt><Target size={15} /> Ostvareni</dt><dd>{overview.achieved}</dd></div>
      <div><dt>Djelomično ostvareni</dt><dd>{overview.partiallyAchieved}</dd></div>
      <div><dt>Neostvareni</dt><dd>{overview.notAchieved}</dd></div>
      <div><dt>Nedovoljno procijenjeni</dt><dd>{overview.insufficientlyAssessed}</dd></div>
    </dl>
  </section>
}

function duration(total: number) {
  const seconds = Math.floor(total)
  return [Math.floor(seconds / 3600), Math.floor(seconds / 60) % 60, seconds % 60].map(value => String(value).padStart(2, '0')).join(':')
}
