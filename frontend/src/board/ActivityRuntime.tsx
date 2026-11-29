import { useRef, useState } from 'react'
import { ApiError } from '../api/apiClient.ts'
import { getMaterials, type MaterialLibraryItem } from '../materials/materialsApi.ts'
import { getLessonSession, getRuntimeInstruction, getRuntimeKnowledgeBlocks, writeActivityRuntime, type LessonSession, type LessonSessionActivity, type RuntimeInstruction, type RuntimeKnowledgeBlock } from './boardApi.ts'
import './ActivityRuntime.css'

type Command = Readonly<Record<string, string | number | null>>
type Operation = { path: string; command: Command; revision: number; id: string; selectActive: boolean }

interface RuntimeProps {
  view: LessonSession
  activity?: LessonSessionActivity
  requestedTaskId?: string | null
  showAdd: boolean
  onCloseAdd: () => void
  onUpdated: (view: LessonSession) => void
  onSelectActive: () => void
}

export function ActivityRuntime(props: RuntimeProps) {
  const { view, activity, onUpdated, onSelectActive } = props
  const inFlight = useRef(false)
  const [retry, setRetry] = useState<Operation | null>(null)
  const [saving, setSaving] = useState(false)
  const [message, setMessage] = useState<string | null>(null)

  async function send(operation: Operation) {
    if (inFlight.current) return
    inFlight.current = true
    setSaving(true)
    setMessage(null)
    try {
      await writeActivityRuntime(view.id, operation.path, operation.command, operation.revision, operation.id)
      onUpdated(await getLessonSession(view.id))
      if (operation.selectActive) {
        onSelectActive()
        props.onCloseAdd()
      }
      setRetry(null)
    } catch (error) {
      if (error instanceof ApiError && error.status >= 400 && error.status < 500) {
        setRetry(null)
        setMessage(error.status === 409 ? 'Stanje sata se promijenilo. Pregledajte aktualnu reviziju.' : error.message)
        if (error.status === 409) {
          try { onUpdated(await getLessonSession(view.id)) } catch { setMessage('Osvježite ploču prije sljedeće promjene.') }
        }
      } else {
        setRetry(operation)
        setMessage('Spremanje nije potvrđeno. Možete sigurno ponovno poslati istu radnju.')
      }
    } finally {
      inFlight.current = false
      setSaving(false)
    }
  }

  function run(path: string, command: Command, selectActive = false) {
    if (!retry) void send({ path, command, revision: view.revision, id: crypto.randomUUID(), selectActive })
  }

  const locked = saving || retry !== null || view.status !== 'InProgress'
  return <main className="teacher-board-workspace activity-runtime">
    {saving && <p role="status">Spremanje…</p>}
    {message && <p role="alert">{message}</p>}
    {retry && <button type="button" disabled={saving} onClick={() => void send(retry)}>Ponovi spremanje</button>}
    {props.showAdd && <AddActivity view={view} locked={locked} run={run} />}
    {activity && <ActivityWorkspace key={activity.id} view={view} activity={activity} locked={locked} run={run}
      requestedTaskId={props.requestedTaskId} />}
  </main>
}

type Run = (path: string, command: Command, selectActive?: boolean) => void

function AddActivity({ view, locked, run }: { view: LessonSession; locked: boolean; run: Run }) {
  const [blocks, setBlocks] = useState<RuntimeKnowledgeBlock[]>([])
  const [blockStatus, setBlockStatus] = useState('')
  const [blockId, setBlockId] = useState('')
  const selected = blocks.find(item => item.id === blockId)
  return <form className="runtime-card" onSubmit={event => {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    run('activities/ad-hoc', {
      name: String(form.get('activityName')).trim() || selected?.name || '',
      durationMinutes: Number(form.get('duration') || selected?.durationMinutes || 5),
      studentInstructions: String(form.get('instructions')).trim() || null,
      knowledgeBlockVersionId: selected?.id ?? null,
    }, true)
  }}>
    <h2>Dodaj aktivnost</h2>
    <button type="button" disabled={locked} onClick={() => {
      setBlockStatus('Učitavanje…')
      void getRuntimeKnowledgeBlocks(view.id).then(items => {
        setBlocks(items)
        setBlockStatus(items.length ? '' : 'Nema dostupnih blokova za ovaj plan.')
      }).catch(() => setBlockStatus('Katalog nije dostupan. Pokušajte ponovno.'))
    }}>Učitaj Knowledge Blockove</button>
    {blockStatus && <p role="status">{blockStatus}</p>}
    {blocks.length > 0 && <label>Knowledge Block<select value={blockId} onChange={event => setBlockId(event.target.value)}>
      <option value="">Bez Knowledge Blocka</option>
      {blocks.map(block => <option key={block.id} value={block.id}>{block.name}</option>)}
    </select></label>}
    <label>Naziv <input name="activityName" maxLength={160} required={!selected} /></label>
    <label>Trajanje u minutama <input name="duration" type="number" min={1} max={480} placeholder={String(selected?.durationMinutes ?? 5)} /></label>
    <label>Upute za učenika <textarea name="instructions" maxLength={1000} /></label>
    <button type="submit" disabled={locked}>{selected ? 'Pokreni intervenciju' : 'Dodaj u tijek sata'}</button>
  </form>
}

function ActivityWorkspace({ view, activity, locked, run, requestedTaskId }: {
  view: LessonSession; activity: LessonSessionActivity; locked: boolean; run: Run; requestedTaskId?: string | null
}) {
  const [participantId, setParticipantId] = useState('')
  const [materialId, setMaterialId] = useState('')
  const studentView = useRef<HTMLDialogElement>(null)
  const [correcting, setCorrecting] = useState(false)
  const [reason, setReason] = useState('')
  const [materials, setMaterials] = useState<readonly MaterialLibraryItem[]>([])
  const [searchStatus, setSearchStatus] = useState('')
  const path = `activities/${activity.id}`
  const active = activity.status === 'InProgress'
  const paused = activity.status === 'Paused'
  const pending = activity.status === 'Pending'
  const tasks = (activity.tasks ?? []).filter(task => task.materialVersionId === activity.currentMaterialVersionId)
  const task = tasks.find(item => item.id === activity.currentAssessableTaskVersionId)
  const requestedTask = tasks.find(item => item.id === requestedTaskId && item.id !== task?.id)
  const attempts = activity.attempts ?? []
  const participants = view.participants ?? []
  const participant = participants.find(item => item.id === participantId)
  const studentAttempts = attempts.filter(item => item.lessonSessionParticipantId === participantId && item.assessableTaskVersionId === task?.id)
  const last = studentAttempts.at(-1)
  const usage = (activity.materialUsages ?? []).find(item => !item.endedAtUtc)
  const anotherActive = view.activities.some(item => item.id !== activity.id && item.status === 'InProgress')
  const transition = (action: string, extra: Command = {}) => run(`${path}/transition`, { action, ...extra })

  return <>
    <p>Aktivnost {view.activities.findIndex(item => item.id === activity.id) + 1} / {view.activities.length}
      {activity.origin === 'AdHoc' && ' · Neplanirano'}</p>
    <h2>{activity.name}</h2>
    {requestedTask && (active || paused) && <section className="runtime-card">
      <h3>Zadatak iz pregleda učenika</h3>
      <p>{requestedTask.prompt}</p>
      <button type="button" disabled={locked}
        onClick={() => run(`${path}/task`, { assessableTaskVersionId: requestedTask.id })}>Odaberi zadatak na Ploči</button>
    </section>}
    {activity.description && <p>{activity.description}</p>}
    {activity.showStudentInstructionsOnBoard && activity.studentInstructions && <section className="runtime-card">
      <h3>Upute za učenika</h3><p>{activity.studentInstructions}</p>
    </section>}
    {activity.statusReason && <p>{activity.statusReason}</p>}
    {pending && <form className="runtime-card" onSubmit={event => {
      event.preventDefault()
      const form = new FormData(event.currentTarget)
      transition('Start', { feedbackMode: String(form.get('feedbackMode')), materialVersionId: materialId || null })
    }}>
      {activity.materialVersionIds.length > 1 && <label>Planirani materijal<select value={materialId} required onChange={event => setMaterialId(event.target.value)}>
        <option value="">Odaberite materijal</option>
        {(activity.plannedMaterials ?? []).map(item => <option key={item.id} value={item.id}>{item.title} · v{item.versionNumber}</option>)}
      </select></label>}
      <label>Povratna informacija<select name="feedbackMode"><option value="Immediate">Odmah</option><option value="Deferred">Na zahtjev učitelja</option></select></label>
      <button type="submit" disabled={locked || anotherActive}>Pokreni aktivnost</button>
    </form>}
    {(active || paused) && <section className="runtime-card">
      <h3>Povezani materijal</h3>
      <p>{usage ? `${usage.title} · verzija ${usage.versionNumber}` : 'Materijal nije odabran.'}</p>
      {usage && <InstructionViewer key={usage.id} sessionId={view.id} activityId={activity.id} />}
      <details><summary>Promijeni materijal</summary>
        <form onSubmit={event => {
          event.preventDefault()
          const form = new FormData(event.currentTarget)
          const search = String(form.get('search')).trim()
          setSearchStatus('Pretraživanje…')
          void Promise.all((['mine', 'shared'] as const).map(ownership => getMaterials({
            ownership, search, sort: 'title', page: 1, pageSize: 10, subject: '', programId: '',
            schoolGradeId: '', materialTypeCode: '', tag: '',
          }))).then(pages => {
            const items = pages.flatMap(page => page.items).filter(item => item.isOwner || item.shareAccess === 'use')
            setMaterials(items)
            setSearchStatus(items.length ? '' : 'Nema dostupnih materijala.')
          }).catch(() => setSearchStatus('Materijale nije moguće učitati.'))
        }}><label>Pretraži materijale<input name="search" maxLength={100} /></label>
          <button type="submit" disabled={locked}>Pretraži</button></form>
        {searchStatus && <p role="status">{searchStatus}</p>}
        {materials.map(item => <button type="button" disabled={locked} key={item.versionId}
          onClick={() => run(`${path}/material`, { materialVersionId: item.versionId })}>{item.title}</button>)}
      </details>
    </section>}
    {task && <section className="runtime-card">
      <div className="runtime-row"><h3>Pitanje {tasks.indexOf(task) + 1} / {tasks.length}</h3>
        <button type="button" onClick={() => studentView.current?.showModal()}>
          Prikaži kako učenik vidi
        </button></div>
      <dialog ref={studentView} className="runtime-preview" aria-label="Lokalni prikaz učenika">
        <h3>{activity.name}</h3>
        {activity.showStudentInstructionsOnBoard && <p>{activity.studentInstructions}</p>}
        <p className="runtime-prompt">{task.prompt}</p>
        <ol>{task.options.map(option => <li key={option.key}>{option.text}</li>)}</ol>
        <form method="dialog"><button type="submit">Vrati prikaz učitelja</button></form>
      </dialog>
      <p className="runtime-prompt">{task.prompt}</p>
      {participants.length > 0 && <label>Spremi odgovor za učenika<select value={participantId} onChange={event => {
        setParticipantId(event.target.value)
        setCorrecting(false)
      }}>
        <option value="">Odaberite učenika</option>
        {participants.map(item => <option key={item.id} value={item.id}>{item.name}</option>)}
      </select></label>}
      {participants.length === 0 && <p>Za ovaj sat nema zabilježenih učenika.</p>}
      <ul className="runtime-options">{task.options.map(option => <li key={option.key}>
        <button type="button"
          disabled={locked || !active || !participant || studentAttempts.length >= 3 || studentAttempts.some(item => item.isCorrect === true)}
          onClick={() => run(`${path}/attempts`, {
            participantId, assessableTaskVersionId: task.id, selectedOptionKey: option.key,
          })}>{option.text}</button>
      </li>)}</ul>
      {last && <><p role="status">Pokušaj {last.attemptNumber} · {last.isCorrect === null ? 'Odgovor spremljen' : last.isCorrect ? 'Točno' : 'Netočno'}</p>
        <button type="button" aria-expanded={correcting} disabled={locked} onClick={() => setCorrecting(current => !current)}>Ispravi zadnji unos</button>
        {correcting && <form key={last.id} onSubmit={event => {
          event.preventDefault()
          const form = new FormData(event.currentTarget)
          run(`attempts/${last.id}/corrections`, {
            selectedOptionKey: String(form.get('option')),
            reason: String(form.get('correctionReason')).trim(),
          })
          setCorrecting(false)
        }}>
          <label>Ispravna opcija unosa<select name="option" defaultValue={last.selectedOptionKey}>
            {task.options.map(option => <option key={option.key} value={option.key}>{option.text}</option>)}
          </select></label>
          <label>Razlog ispravka<input name="correctionReason" required maxLength={500} /></label>
          <button type="submit" disabled={locked}>Zabilježi ispravak</button>
        </form>}
      </>}
      <div className="runtime-row">
        {([-1, 1] as const).map(offset => {
          const target = tasks[tasks.indexOf(task) + offset]
          return <button key={offset} type="button" disabled={locked || !target || !(active || paused)}
            onClick={() => run(`${path}/task`, { assessableTaskVersionId: target.id })}>{offset < 0 ? 'Prethodni' : 'Sljedeći'}</button>
        })}
      </div>
    </section>}
    {(pending || active || paused) && <section className="runtime-card">
      <div className="runtime-row">
        {active && <button type="button" disabled={locked} onClick={() => transition('Pause')}>Pauziraj aktivnost</button>}
        {paused && <button type="button" disabled={locked || anotherActive} onClick={() => transition('Resume')}>Nastavi aktivnost</button>}
        {(active || paused) && <button type="button" disabled={locked} onClick={() => transition('Complete')}>Završi aktivnost</button>}
        {activity.feedbackMode === 'Deferred' && !activity.feedbackReleasedAtUtc && attempts.length > 0 &&
          <button type="button" disabled={locked} onClick={() => run(`${path}/feedback/release`, {})}>Objavi povratnu informaciju</button>}
      </div>
      <label>Razlog za djelomično izvođenje ili preskakanje<input maxLength={500} value={reason} onChange={event => setReason(event.target.value)} /></label>
      <div className="runtime-row">
        {!pending && <button type="button" disabled={locked || !reason.trim()} onClick={() => transition('Partial', { reason })}>Djelomično završi</button>}
        <button type="button" disabled={locked || !reason.trim()} onClick={() => transition('Skip', { reason })}>Preskoči aktivnost</button>
      </div>
    </section>}
  </>
}

function InstructionViewer({ sessionId, activityId }: { sessionId: string; activityId: string }) {
  const [content, setContent] = useState<RuntimeInstruction | null>(null)
  const [state, setState] = useState<'idle' | 'loading' | 'error'>('idle')
  async function open(slide: number) {
    setState('loading')
    try {
      setContent(await getRuntimeInstruction(sessionId, activityId, slide))
      setState('idle')
    } catch {
      setState('error')
    }
  }
  return <section className="runtime-instruction">
    {!content && <button type="button" disabled={state === 'loading'} onClick={() => void open(1)}>Prikaži sadržaj materijala</button>}
    {state === 'loading' && <p role="status">Učitavanje sadržaja…</p>}
    {state === 'error' && <p role="alert">Sadržaj trenutačno nije dostupan.</p>}
    {content && <>
      {content.description && <p>{content.description}</p>}
      {content.slideCount === 0 && !content.description && <p>Materijal nema tekstualni prikaz na Ploči.</p>}
      {content.slideCount > 0 && <>
        <h4>Slajd {content.slideNumber} / {content.slideCount}</h4>
        {content.elements.length === 0 && <p>Ovaj slajd nema nastavnog teksta.</p>}
        {content.elements.map((element, index) => element.rows.length > 0
          ? <div className="runtime-instruction-table" key={index}><table><tbody>
            {element.rows.map((row, rowIndex) => <tr key={rowIndex}>
              {row.map((cell, cellIndex) => <td key={cellIndex}>{cell}</td>)}
            </tr>)}
          </tbody></table></div> : <p key={index}>{element.text}</p>)}
        <div className="runtime-row">
          <button type="button" disabled={state === 'loading' || content.slideNumber <= 1}
            onClick={() => void open(content.slideNumber - 1)}>Prethodni slajd</button>
          <button type="button" disabled={state === 'loading' || content.slideNumber >= content.slideCount}
            onClick={() => void open(content.slideNumber + 1)}>Sljedeći slajd</button>
        </div>
      </>}
    </>}
  </section>
}
