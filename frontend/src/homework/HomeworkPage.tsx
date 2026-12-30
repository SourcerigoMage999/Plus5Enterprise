import { useCallback, useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { BookOpen, CalendarDays, ClipboardCheck, FileText, PenLine, Search, SlidersHorizontal, Star } from 'lucide-react'
import { HistoryOptionPicker } from '../history/HistoryOptionPicker.tsx'
import { useHistoryRead } from '../history/useHistoryRead.ts'
import { loadHomework, loadOptions, type HomeworkRow, type Overview } from './homeworkApi.ts'
import '../history/LessonHistoryPage.css'
import './HomeworkPage.css'
import './HomeworkEditor.css'

const tabs = { All: 'Sve', Active: 'Aktivne', Waiting: 'Za pregled', Reviewed: 'Pregledane', Overdue: 'Kasne', Draft: 'Nacrti' }
const states = { Active: 'Aktivna', Closed: 'Zatvorena', Cancelled: 'Otkazana', Draft: 'Nacrt' }
const dates = new Intl.DateTimeFormat('hr-HR', { timeZone: 'Europe/Zagreb', dateStyle: 'medium' })
const times = new Intl.DateTimeFormat('hr-HR', { timeZone: 'Europe/Zagreb', timeStyle: 'short' })
const icons = [BookOpen, PenLine, Star, ClipboardCheck, FileText]
const filters = [
  ['due', 'Rok', { None: 'Bez roka', Upcoming: 'Sljedećih 168 sati', Past: 'Prošao' }],
  ['source', 'Izvor', { Manual: 'Ručno', Lesson: 'Povezano sa satom' }],
] as const

function Assignment({ row, index }: { readonly row: HomeworkRow; readonly index: number }) {
  const Icon = icons[index % icons.length] ?? FileText
  return <li className="hw-row">
    <div className="hw-title">
      <span className="hw-icon"><Icon size={20} aria-hidden /></span>
      <div><h2><Link to={`/homework/${row.id}/edit`}>{row.title}</Link></h2><small>{row.voided ? 'Izvorni sat poništen' : row.linked ? 'Povezano sa satom' : 'Ručno'}</small>
        <p>{row.context}</p>
        <div className="hw-links">
          {row.status === 'Draft' && <Link to={`/homework/${row.id}/edit`}>Uredi nacrt</Link>}
          {row.status === 'Active' && <Link to={`/homework/${row.id}/edit`}>Uredi rok</Link>}
          <Link to={`/homework/${row.id}/edit?copy=1`}>Dupliciraj</Link>
        </div></div>
    </div>
    <div><small>Dodijeljeno</small>{row.assigned ? dates.format(new Date(row.assigned)) : '—'}</div>
    <div className={row.overdue ? 'hw-danger' : ''}><small>Rok predaje</small>
      {row.due ? <>{dates.format(new Date(row.due))}<small>{times.format(new Date(row.due))}</small></> : 'Bez roka'}
      {row.overdue && <strong>Kasni</strong>}</div>
    <div><span className={`hw-state hw-${row.status}`}>{states[row.status]}</span>
      {row.waiting > 0 && row.status !== 'Cancelled' && <small>Za pregled · {row.waiting}</small>}</div>
    <div><small>Predano</small>{row.assigned && row.total > 0
      ? <><b>{row.submitted} / {row.total}</b><progress aria-label="Predano" value={row.submitted} max={row.total} />
        {row.late > 0 && <small className="hw-danger">Sa zakašnjenjem · {row.late}</small>}</> : '—'}</div>
  </li>
}

function Summary({ data, select }: { readonly data: Overview; readonly select: (due: string) => void }) {
  return <aside className="history-sidebar">
    <section className="history-panel"><h2>Brzi pregled</h2>
      <dl className="hw-counts">{Object.entries({ Dodjele: data.assignments, 'Kasne dodjele': data.overdue,
        'Predani radovi': data.submitted, 'Za pregled': data.waiting, 'Nedostaju radovi': data.missing }).map(([label, count]) =>
        <div key={label}><dt>{label}</dt><dd>{count}</dd></div>)}</dl>
    </section>
    <section className="history-panel"><h2><CalendarDays size={18} aria-hidden /> Rokovi</h2>
      <p>Aktivne dodjele u sljedećih 168 sati</p>
      <button type="button" onClick={() => select('Upcoming')}>Prikaži rokove ({data.upcoming}) →</button>
    </section>
  </aside>
}

export function HomeworkPage() {
  const [params, setParams] = useSearchParams()
  const [open, setOpen] = useState(false)
  const [input, setInput] = useState('')
  const [search, setSearch] = useState('')
  const [previous, setPrevious] = useState<string[]>([])
  const query = new URLSearchParams(params)
  if (search) query.set('search', search)
  const key = query.toString()
  const result = useHistoryRead(useCallback(signal => loadHomework(key, signal), [key]))
  const data = result.data
  const student = params.get('studentId') ?? ''
  const tab = params.get('tab') ?? 'All'

  function change(values: Record<string, string>, stack: string[] = []) {
    const next = new URLSearchParams(params)
    next.delete('cursor')
    for (const [name, value] of Object.entries(values)) {
      if (value) next.set(name, value)
      else next.delete(name)
    }
    setPrevious(stack)
    setParams(next, { replace: true })
  }

  return <section className="history-page hw-page" aria-labelledby="hw-heading">
    <nav aria-label="Putanja"><a href="/">PLUS 5 Ploča</a> › Domaće zadaće</nav>
    <header className="history-heading">
      <div><h1 id="hw-heading">8.1 Domaće zadaće</h1><p>Pregled i upravljanje domaćim zadaćama</p></div>
      <div className="history-actions ds-page-actions--below-global-profile">
        <form onSubmit={event => { event.preventDefault(); setSearch(input.trim()); change({}) }}>
          <input type="search" aria-label="Pretraži po naslovu" placeholder="Pretraži domaće…" maxLength={120}
            value={input} onChange={event => setInput(event.target.value)} />
          <button aria-label="Pretraži"><Search size={18} /></button>
        </form>
        <button type="button" aria-expanded={open} onClick={() => setOpen(!open)}><SlidersHorizontal size={17} /> Filteri</button>
        <Link className="ds-action ds-action--primary" to={student ? '/homework/new?studentId=' + encodeURIComponent(student) : '/homework/new'}>+ Nova domaća zadaća</Link>
      </div>
    </header>
    {open && <div className="history-filters">
      <HistoryOptionPicker kind="Student" label="Učenik" value={student} loadOptions={loadOptions} change={studentId => change({ studentId })} />
      <HistoryOptionPicker kind="Group" label="Grupa" value={params.get('groupId') ?? ''} loadOptions={loadOptions} change={groupId => change({ groupId })} />
      {filters.map(([name, label, values]) => <label key={name}>{label}
        <select value={params.get(name) ?? ''} onChange={event => change({ [name]: event.target.value })}>
          <option value="">Sve</option>{Object.entries(values).map(([id, title]) => <option value={id} key={id}>{title}</option>)}
        </select></label>)}
      <label>Dodijeljeno od<input type="date" value={params.get('from') ?? ''} onChange={event => change({ from: event.target.value })} /></label>
      <label>Dodijeljeno do<input type="date" value={params.get('through') ?? ''} onChange={event => change({ through: event.target.value })} /></label>
      <button type="button" onClick={() => { setInput(''); setSearch(''); setPrevious([]); setParams({}) }}>Očisti filtre</button>
    </div>}
    {student && <div>Osobni pregled · <button type="button" onClick={() => change({ studentId: '' })}>Ukloni filtar učenika</button></div>}
    <div className="history-grid">
      <div className="history-main">
        <nav className="hw-tabs" aria-label="Status zadaće">{Object.entries(tabs).map(([value, name]) =>
          <button type="button" key={value} aria-pressed={tab === value} onClick={() => change({ tab: value })}>{name}</button>)}</nav>
        {result.isPending && <p role="status">Učitavanje domaćih zadaća…</p>}
        {result.isError && <div role="alert">Provjerite filtre i pokušajte ponovno. <button type="button" onClick={() => void result.refetch()}>Pokušaj ponovno</button></div>}
        {data && <>
          <div className="history-list">
            <div className="history-toolbar"><strong>{data.assignments} dodjela</strong>
              <select aria-label="Poredak" value={params.get('sort') ?? 'Newest'} onChange={event => change({ sort: event.target.value })}>
                <option value="Newest">Najnovije dodjele</option><option value="Due">Najbliži rok</option>
              </select>
            </div>
            {data.rows.length === 0 ? <p className="history-message">{params.size || search ? 'Nema zadaća za odabrane filtre.' : 'Još nema domaćih zadaća.'}</p>
              : <ul>{data.rows.map((row, index) => <Assignment key={row.id} row={row} index={index} />)}</ul>}
            {(previous.length > 0 || data.nextCursor) && <div className="history-toolbar">
              <button type="button" disabled={!previous.length} onClick={() => change({ cursor: previous.at(-1) ?? '' }, previous.slice(0, -1))}>Prethodna</button>
              <span>{previous.length + 1}</span>
              <button type="button" disabled={!data.nextCursor} onClick={() => change({ cursor: data.nextCursor ?? '' }, [...previous, params.get('cursor') ?? ''])}>Sljedeća</button>
            </div>}
          </div>
        </>}
      </div>
      {data && <Summary data={data} select={due => change({ tab: 'Active', due })} />}
    </div>
  </section>
}
