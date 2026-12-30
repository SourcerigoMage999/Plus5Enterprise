import { useCallback, useState } from 'react'
import { BookOpen, Check, ChevronDown, ChevronUp, ListChecks, Search, X } from 'lucide-react'
import { useHistoryRead } from '../history/useHistoryRead.ts'
import { asLocal, refKey, options, possibleInstants, showDue, type Choice, type Draft, type Version } from './editorApi.ts'

export function Deadline({ due, change }: { readonly due: string | null; readonly change: (utc: string | null, valid: boolean) => void }) {
  const [stamp, setStamp] = useState(asLocal(due))
  const candidates = possibleInstants(stamp)
  return <div className="hw-date">
    <label>Rok predaje · Zagreb
      <input type="datetime-local" value={stamp} onChange={event => {
        const value = event.target.value
        const utc = possibleInstants(value)
        setStamp(value)
        change(utc.length === 1 ? utc[0].utc : null, !value || utc.length === 1)
      }} />
    </label>
    {stamp && candidates.length === 0 && <p role="alert">To vrijeme ne postoji u Zagrebu. Promijenite unos.</p>}
    {candidates.length === 2 && <label>Odaberite UTC pomak
      <select value={due ?? ''} onChange={event => change(event.target.value || null, Boolean(event.target.value))}>
        <option value="">Odaberite pomak…</option>
        {candidates.map(i => <option value={i.utc} key={i.offset}>{i.offset} · {i.utc.slice(11, 16)} UTC</option>)}
      </select>
    </label>}
    {stamp && <button type="button" onClick={() => { setStamp(''); change(null, true) }}>Ukloni rok</button>}
  </div>
}

interface PeopleProps {
  readonly draft: Draft
  readonly lockedContext: boolean
  readonly group: string | null
  readonly students: Choice[]
  readonly change: (group: Choice | null, selected: Choice[]) => void
}

export function Recipients({ draft, lockedContext, group, students, change }: PeopleProps) {
  const [mode, setMode] = useState(draft.groupId ? 'group' : 'individual')
  const [input, setInput] = useState('')
  const [term, setTerm] = useState('')
  const { groupId, sourceLessonSessionId } = draft
  const whole = mode === 'group' && !!groupId
  const read = useHistoryRead(useCallback(() => options(mode === 'group' && !groupId ? 'groups' : 'students',
    { groupId, sourceLessonSessionId, search: term }), [mode, groupId, sourceLessonSessionId, term]))
  const selected = groupId ? { id: groupId, label: group ?? 'Grupa' } : null
  const list = read.data?.choices ?? []
  const mayChooseAll = whole && !read.data?.hasMore && !term && list.length > 0
  function reset(next: string, context: Choice | null) {
    setMode(next)
    setInput('')
    setTerm('')
    change(context, [])
  }
  return <section className="he-card">
    <h2>1. Kome dodjeljujete?</h2>
    <div className="he-modes">
      {['individual', 'group'].map(key => <label key={key}><input type="radio" name="scope" value={key}
        checked={key === mode} disabled={lockedContext} onChange={() => reset(key, null)} />
        {key === 'individual' ? 'Jednom učeniku' : 'Grupi ili dijelu grupe'}</label>)}
    </div>
    {selected && <p><b>{selected.label}</b> {lockedContext ? '· spremljena grupa' :
      <button type="button" onClick={() => reset('group', null)}>Promijeni grupu</button>}</p>}
    <div className="he-chips">{students.map(s => <button type="button" key={s.id}
      aria-label={`Ukloni: ${s.label}`} onClick={() => change(selected, students.filter(item => item.id !== s.id))}>
      {s.label}<X size={14} /></button>)}</div>
    <div className="he-search"><input type="search" maxLength={120} value={input} placeholder={mode === 'group' && !groupId ? 'Pronađi grupu' : 'Pronađi učenika'}
      aria-label="Pretraži primatelje" onChange={e => setInput(e.target.value)}
      onKeyDown={e => { if (e.key === 'Enter') { e.preventDefault(); setTerm(input) } }} />
      <button type="button" onClick={() => { if (term === input) void read.refetch(); else setTerm(input) }}><Search size={16}/>Traži</button>
      {mayChooseAll && <button type="button" onClick={() => change(selected, list)}>Cijela grupa ({list.length})</button>}</div>
    {read.isPending && <p role="status">Učitavanje primatelja…</p>}
    {read.isError && <p role="alert">Odabir nije dostupan. <button type="button" onClick={() => void read.refetch()}>Ponovi dohvat</button></p>}
    {read.data && !list.length && <p>Nema dostupnih primatelja za ovaj odabir.</p>}
    {read.data?.hasMore && <small>Suzite pretragu kako biste vidjeli ostale rezultate.</small>}
    <div className="he-people">{list.map(s => {
      const included = students.some(person => person.id === s.id)
      return <button type="button" key={s.id} aria-pressed={included} onClick={() => {
        if (mode === 'group' && !groupId) reset('group', s)
        else change(selected, included ? students.filter(person => person.id !== s.id) : whole ? [...students, s] : [s])
      }}>{included && <Check size={14} aria-hidden />}{s.label}</button>
    })}</div>
    {whole && <small>Odabrano: {students.length}. Popis se zaključava pri dodjeli.</small>}
  </section>
}


export function Content({ items, change, ready }: {
  readonly items: Version[]
  readonly change: (items: Version[]) => void
  readonly ready: boolean
}) {
  const [material, setMaterial] = useState<Version>()
  const [search, setSearch] = useState('')
  const [term, setTerm] = useState('')
  const [library, setLibrary] = useState(false)
  const [selected, setSelected] = useState<Version>()
  const read = useHistoryRead(useCallback(() => library
    ? options(material ? 'tasks' : 'materials', { search: term, versionId: material?.versionId })
    : Promise.resolve(null), [material, term, library]))

  function focus(value?: Version) {
    setMaterial(value)
    setSelected(undefined)
    setSearch('')
    setTerm('')
  }
  function move(index: number, target: number) {
    const next = [...items]
    const [item] = next.splice(index, 1)
    if (item) next.splice(target, 0, item)
    change(next)
  }

  return <section className="he-card">
    <h2>2. Što zadajete?</h2>
    <div className="he-modes">
      <button type="button" aria-pressed={!library} onClick={() => setLibrary(false)}>Tekst / rad izvan mreže</button>
      <button type="button" aria-pressed={library} onClick={() => setLibrary(true)}><BookOpen size={16} />Odaberi iz biblioteke</button>
    </div>
    {!library && <p>Za vježbu u bilježnici dovoljne su jasne upute. Ne morate odabrati materijal ili KC.</p>}
    {library && <>
      {material && <button type="button" onClick={() => focus()}>← Svi materijali</button>}
      <div className="he-search">
        <input aria-label="Pretraži sadržaj" type="search" maxLength={120} placeholder={material ? 'Tekst zadatka' : 'Naslov materijala'}
          value={search} onChange={e => setSearch(e.target.value)}
          onKeyDown={e => { if (e.key === 'Enter') { e.preventDefault(); setTerm(search.trim()) } }} />
        <button type="button" onClick={() => setTerm(search.trim())}>Pretraži</button>
      </div>
      {read.isPending && <p role="status">Tražim sadržaj…</p>}
      {read.isError && <p role="alert">Materijal nije dostupan. <button type="button" onClick={() => void read.refetch()}>Ponovi</button></p>}
      {read.data?.content.length === 0 && <p>{material ? 'Nema dostupnih zadataka u ovoj verziji.' : 'Nema dostupnih vlastitih materijala za ovaj upit.'}</p>}
      {read.data?.hasMore && <p>Suzite pretragu za ostale rezultate.</p>}
      <div className="he-library">{read.data?.content.map(item => <article key={refKey(item)}>
        <span><b>{item.label}</b><small>{item.prompt ?? 'Materijal'}</small></span>
        {!item.taskId && <button type="button" onClick={() => focus(item)}>Zadaci</button>}
        <button type="button" onClick={() => setSelected(item)}>Pregled</button>
      </article>)}</div>
      {selected && <section className="he-version">
        <h3>{selected.label}</h3>
        <p>{selected.prompt ?? 'Cijeli materijal u odabranoj verziji'}</p>
        {selected.taskType && <p>{selected.taskType} · KC: {selected.components.join(', ')}</p>}
        <button type="button" disabled={!ready || items.length >= 20 || items.some(i => refKey(i) === refKey(selected))}
          onClick={() => { change([...items, selected]); setSelected(undefined) }}>Dodaj u zadaću</button>
      </section>}
    </>}
    {items.length > 0 && <ol className="he-items">{items.map((item, index) => <li key={refKey(item)}>
      <span>{item.label}<small>{item.prompt}</small></span>
      <button type="button" disabled={index === 0} aria-label={`Pomakni gore ${index + 1}`} onClick={() => move(index, index - 1)}><ChevronUp size={15} /></button>
      <button type="button" disabled={index === items.length - 1} aria-label={`Pomakni dolje ${index + 1}`} onClick={() => move(index, index + 1)}><ChevronDown size={15} /></button>
      <button type="button" aria-label={`Ukloni sadržaj ${index + 1}`} onClick={() => change(items.filter(i => i !== item))}><X size={15} /></button>
    </li>)}</ol>}
    <small><ListChecks size={15} aria-hidden /> Stavke: {items.length} / 20</small>
  </section>
}

export function DueChanges({ form }: { readonly form: import('./editorApi.ts').Form }) {
  return <section className="he-card"><h2>Povijest promjena roka</h2>
    {form.changes.length === 0 && <p>Rok dosad nije mijenjan.</p>}
    {form.changes.map(h => <article key={h.revision}>
      <strong>{showDue(h.previous)} → {showDue(h.due)}</strong>
      <p>{h.reason}</p><small>{showDue(h.at)} · Revizija {h.revision}</small>
    </article>)}
  </section>
}
