import { useCallback, useRef, useState } from 'react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router'
import { CalendarClock, CheckCircle2, Copy, PencilLine, Users } from 'lucide-react'
import { ApiError } from '../api/apiClient.ts'
import { useHistoryRead } from '../history/useHistoryRead.ts'
import { Content, Deadline, DueChanges, Recipients } from './AuthoringFields.tsx'
import {
  explain, refKey, options, preview, readEditor, showDue, write,
  type Choice, type Command, type Draft, type Form, type Preview, type Source, type Version,
} from './editorApi.ts'
import './HomeworkEditor.css'

interface EditorData {
  form: Form | null
  draft: Draft
  students: Choice[]
  source: Source | null
  items: Version[]
}

async function initial(id: string | undefined, source: string | null, student: string | null, signal: AbortSignal): Promise<EditorData> {
  const form = id ? await readEditor(id, signal) : null
  const draft: Draft = form?.draft ?? {
    title: '', goal: null, instructions: null, groupId: null, sourceLessonSessionId: source,
    recipients: student ? [student] : [], items: [], due: null,
  }
  const linked = form?.source ?? (!id && source ? (await options('source', { sourceLessonSessionId: source })).source : null)
  const students = form?.students ?? (student
    ? (await options('students', { students: [student], sourceLessonSessionId: source })).choices : [])
  if (students.length !== draft.recipients.length) throw new Error('recipient')
  const available = draft.items.length ? (await options('pins', { items: draft.items })).content : []
  const items = draft.items.map(i => available.find(v => refKey(v) === refKey(i))
    ?? { ...i, label: 'Nedostupna verzija · ponovno odaberite', prompt: null, taskType: null, components: [] })
  return { form, draft, source: linked, students, items }
}

function Editor({ data, copy, reload }: {
  readonly data: EditorData
  readonly copy: boolean
  readonly reload: () => void
}) {
  const { form, source } = data
  const navigate = useNavigate()
  const [draft, setDraft] = useState(data.draft)
  const [students, setStudents] = useState(data.students)
  const [group, setGroup] = useState(form?.group ?? null)
  const [items, setItems] = useState(data.items)
  const [review, setReview] = useState<{ request: Command; snapshot: Preview }>()
  const [reason, setReason] = useState('')
  const [timeValid, setTimeValid] = useState(true)
  const [pending, setPending] = useState(false)
  const [dirty, setDirty] = useState(false)
  const [problem, setProblem] = useState('')
  const [retry, setRetry] = useState<Command>()
  const [conflict, setConflict] = useState(false)
  const [refresh, setRefresh] = useState(0)
  const busy = useRef(false)
  const editing = !copy && (!form || form.status === 'Draft')
  const deadline = !copy && form?.status === 'Active'
  const context = { assignmentId: form?.id, expectedRevision: form?.revision ?? 0 }
  const title = copy ? 'Dupliciraj domaću zadaću' : !form ? 'Nova domaća zadaća'
    : editing ? 'Uredi nacrt' : deadline ? 'Promjena roka' : 'Domaća zadaća'
  const active = review?.snapshot
  const displayedStudents = active?.students ?? students
  const displayedContent = active?.content ?? items
  const change = (patch: Partial<Draft>) => {
    setDraft(old => ({ ...old, ...patch }))
    setReview(undefined)
    setProblem('')
    setRetry(undefined)
    setDirty(true)
  }
  function mayLeave() {
    return !busy.current && (!dirty || window.confirm('Imate nespremljene promjene. Odbaciti ih i izaći?'))
  }

  async function send(command: Command, inspect = false) {
    if (busy.current) return
    busy.current = true
    setPending(true)
    setProblem('')
    setConflict(false)
    setRetry(undefined)
    try {
      if (inspect) {
        const snapshot = await preview(command)
        setReview({ request: command, snapshot })
        window.scrollTo(0, 0)
      } else {
        const result = await write(command)
        setDirty(false)
        if (result.action === 'duplicate') void navigate('/homework/' + result.id + '/edit', { replace: true })
        else void navigate('/homework' + (command.action === 'draft' ? '?tab=Draft' : ''), { replace: true })
      }
    } catch (error) {
      setProblem(explain(error))
      if (error instanceof ApiError && error.status < 500) {
        setReview(undefined)
        setConflict(error.status === 409)
        setRefresh(n => n + 1)
      } else if (!inspect) {
        // Keep the entire original intention until the outcome of an interrupted write is known.
        setRetry(command)
      }
    } finally {
      busy.current = false
      setPending(false)
    }
  }

  function run(action: Command['action']) {
    if (action !== 'duplicate' && !timeValid) { setProblem('Odaberite valjani rok ili ga uklonite.'); return }
    if (action === 'activate' && review) {
      void send({ ...review.request, confirmationToken: review.snapshot.confirmationToken })
      return
    }
    const request = { ...context, action, operationId: crypto.randomUUID() }
    if (action === 'duplicate') void send(request)
    else if (action === 'deadline') void send({ ...request, reason, due: draft.due })
    else void send({ ...request, draft }, action === 'activate')
  }

  const operations = <>
    {editing && !review && <button type="button" onClick={() => run('draft')}>Spremi nacrt</button>}
    {review && <button type="button" onClick={() => setReview(undefined)}>Nastavi uređivati</button>}
    {!review && <button type="button" onClick={() => { if (mayLeave()) void navigate('/homework') }}>Odustani</button>}
    {editing && <button className="he-primary" type="button" onClick={() => run('activate')}>
      {review ? 'Potvrdi dodjelu' : 'Pregledaj i dodijeli'}</button>}
    {copy && <button className="he-primary" type="button" onClick={() => run('duplicate')}>Dupliciraj</button>}
    {deadline && <button className="he-primary" type="button" onClick={() => run('deadline')}>Spremi promjenu roka</button>}
  </>
  return <section className="he-page" aria-labelledby="he-title">
    <nav aria-label="Putanja"><Link to="/homework" onClick={e => { if (!mayLeave()) e.preventDefault() }}>Domaće zadaće</Link> › {title}</nav>
    <header className="he-heading">
      <div><h1 id="he-title">8.2 {title}</h1>
        <p>{editing ? 'Provjerite primatelje, sadržaj i rok prije dodjele.' : draft.title}</p></div>
      <fieldset className="he-actions ds-page-actions--below-global-profile" disabled={pending || !!retry}>{operations}</fieldset>
    </header>
    {problem && <div className="he-notice he-problem" role="alert">{problem}
      {retry && <button type="button" disabled={pending} onClick={() => void send(retry)}>Ponovi isti zahtjev</button>}
      {conflict && <button type="button" onClick={() => { if (mayLeave()) reload() }}>Učitaj aktualno stanje</button>}</div>}
    {pending && <p role="status">Provjeravam podatke…</p>}
    <fieldset className="he-body" disabled={pending || !!retry}>
      <div className="he-main">
        {source && !copy && <section className="he-card he-origin"><h2>Izvorni sat</h2>
          {source.voided ? <p role="alert">Izvorni sat je poništen. Za neovisnu dodjelu duplicirajte zadaću.</p>
            : <p>Odabir je ograničen na sudionike održanog sata.</p>}
          {editing && !review && source.suggestion && <details><summary>Prijedlog učitelja · privatno</summary>
            <p>{source.suggestion}</p>
            <button type="button" onClick={() => {
              if (!draft.instructions || window.confirm('Zamijeniti sadašnje upute prijedlogom?')) change({ instructions: source.suggestion })
            }}>Preuzmi prijedlog u upute</button></details>}
        </section>}
        {editing && !review ? <>
          <Recipients key={refresh} draft={draft} lockedContext={!!form} students={students} group={group}
            change={(contextGroup, selected) => {
              setGroup(contextGroup?.label ?? null)
              setStudents(selected)
              change({ groupId: contextGroup?.id ?? null, recipients: selected.map(s => s.id) })
            }} />
          <Content items={items} ready={items.length < 20} change={values => {
            setItems(values)
            change({ items: values.map(({ versionId, taskId }) => ({ versionId, taskId })) })
          }} />
          <section className="he-card">
            <h2>3. Rok i upute</h2>
            <label>Naziv domaće zadaće<input maxLength={200} required value={draft.title}
              placeholder="Npr. Čitanje s razumijevanjem" onChange={event => change({ title: event.target.value })} /></label>
            <label>Cilj (neobvezno)<input maxLength={1000} value={draft.goal ?? ''}
              placeholder="Što učenik uvježbava?" onChange={event => change({ goal: event.target.value })} /></label>
            <label>Upute za učenika<textarea value={draft.instructions ?? ''} maxLength={10000} rows={4}
              placeholder="Napišite što učenik treba napraviti…" onChange={event => change({ instructions: event.target.value })} /></label>
            <Deadline due={draft.due} change={(due, valid) => { setTimeValid(valid); change({ due }) }} />
          </section>
        </> : <section className="he-card he-final">
          <h2>{review ? 'Provjerite prije dodjele' : copy ? 'Nova kopija nacrta' : 'Dodijeljeni sadržaj'}</h2>
          {copy && <p>Kopirat će se naslov, cilj, upute i dostupne verzije. Novi nacrt nema grupu, primatelje, izvor ni rok. Izvornik ostaje sačuvan.</p>}
          <h3>{draft.title}</h3>
          {draft.goal && <p>Cilj: {draft.goal}</p>}
          <p className="he-copy">{draft.instructions}</p>
          {!copy && <p>Rok: {showDue(active?.draft.due ?? form?.draft.due ?? null)} · Zagreb</p>}
          {!copy && <><h3>Primatelji ({displayedStudents.length})</h3>
            <ul>{displayedStudents.map(s => <li key={s.id}>{s.label}</li>)}</ul></>}
          {review && <div className="he-notice"><CheckCircle2 size={20} /> Poslužitelj je provjerio ovaj pregled. Potvrdite dodjelu u roku od 10 minuta.</div>}
        </section>}
        {deadline && <section className="he-card"><h2>Uredi rok aktivne zadaće</h2>
          <p>Sadržaj i primatelji zaključani su. Za promjenu sadržaja duplicirajte zadaću.</p>
          <Deadline due={draft.due} change={(due, valid) => { setTimeValid(valid); change({ due }) }} />
          <label>Razlog promjene<textarea maxLength={1000} value={reason} onChange={event => setReason(event.target.value)} /></label>
        </section>}
        {form && !copy && <DueChanges form={form} />}
      </div>
      <aside className="he-card he-aside">
        <h2>Pregled domaće zadaće</h2>
        <h3><PencilLine size={17} /> {draft.title || 'Bez naslova'}</h3>
        {!copy && <><p><Users size={16}/> {active?.group ?? group ?? 'Pojedinačno'} · {displayedStudents.length}</p>
          <p><CalendarClock size={16} /> {timeValid ? showDue(draft.due) : 'Provjerite rok'} · Zagreb</p></>}
        <h3>Upute za učenika</h3>
        <p className="he-copy">{draft.instructions || 'Upute još nisu unesene.'}</p>
        <h3>Povezano znanje i sadržaj</h3>
        {!displayedContent.length && <small>Bez digitalnih zadataka</small>}
        {displayedContent.map(item => <article key={refKey(item)}><b>{item.label}</b>
          <p>{item.prompt}</p><small>{item.components.join(', ')}</small></article>)}
        {form && !copy && <Link className="he-link" to={`/homework/${form.id}/edit?copy=1`}
          onClick={event => { if (!mayLeave()) event.preventDefault() }}><Copy size={16} />Dupliciraj spremljenu zadaću</Link>}
      </aside>
    </fieldset>
  </section>
}

export function HomeworkEditorPage() {
  const { assignmentId } = useParams()
  const [params] = useSearchParams()
  const source = params.get('source')
  const student = params.get('studentId')
  const copy = params.get('copy') === '1'
  const state = useHistoryRead(useCallback(signal => initial(assignmentId, source, student, signal),
    [assignmentId, source, student]))
  if (state.isPending) return <p role="status">Učitavanje zadaće…</p>
  if (!state.data) return <section className="he-card"><p role="alert">Zadaća ili odabrani kontekst nisu dostupni.</p>
    <button type="button" onClick={() => void state.refetch()}>Pokušaj ponovno</button> <Link to="/homework">Natrag na pregled</Link></section>
  return <Editor key={assignmentId ?? source ?? student ?? 'new'} data={state.data} copy={copy}
    reload={() => void state.refetch()} />
}
