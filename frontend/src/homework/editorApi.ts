import { ApiError, getJson, postJson } from '../api/apiClient.ts'
import type { HomeworkRow } from './homeworkApi.ts'

export interface Choice { id: string; label: string }
export interface Reference { versionId: string; taskId: string | null }
export const refKey = (item: Reference) => item.versionId + ':' + (item.taskId ?? 'material')
export interface Version extends Reference {
  label: string
  prompt: string | null
  taskType: string | null
  components: string[]
}
export interface Source { suggestion: string | null; voided: boolean; revision: number }
export interface Draft {
  title: string
  goal: string | null
  instructions: string | null
  groupId: string | null
  sourceLessonSessionId: string | null
  recipients: string[]
  items: Reference[]
  due: string | null
}
export interface Form {
  id: string
  revision: number
  status: HomeworkRow['status']
  draft: Draft
  students: Choice[]
  group: string | null
  source: Source | null
  changes: { at: string; previous: string | null; due: string | null; reason: string; revision: number }[]
  assigned: string | null
}
interface Options { choices: Choice[]; content: Version[]; source: Source | null; hasMore: boolean }
export interface Preview {
  revision: number
  draft: Draft
  students: Choice[]
  content: Version[]
  group: string | null
  confirmationToken: string
}
export interface Command {
  action: 'draft' | 'duplicate' | 'activate' | 'deadline'
  operationId: string
  expectedRevision: number
  assignmentId?: string
  draft?: Draft
  due?: string | null
  reason?: string
  confirmationToken?: string
}
export function readEditor(id: string, signal: AbortSignal) {
  return getJson<Form>(`/homework/editor/${id}`, signal)
}

export function options(kind: 'students' | 'groups' | 'materials' | 'tasks' | 'source' | 'pins', values: {
  search?: string; groupId?: string | null; sourceLessonSessionId?: string | null; students?: string[]; versionId?: string; items?: Reference[]
}) {
  return postJson<Options>('/homework/editor/options', { kind, ...values })
}

export function preview(command: Command) {
  return postJson<Preview>('/homework/editor/preview', command)
}

export function write(command: Command) {
  return postJson<{ id: string; revision: number; action: string }>('/homework/editor/commands', command)
}

const errors: Record<string, string> = {
  homework_changed: 'Podaci su promijenjeni. Osvježite odabir i ponovno pregledajte zadaću.',
  homework_unavailable: 'Odabrana verzija više nije dostupna. Uklonite je ili odaberite drugu verziju.',
  homework_confirmation: 'Potvrda je istekla ili se pregled promijenio. Ponovno provjerite primatelje i sadržaj.',
  homework_badtime: 'Provjerite rok. Mora biti nakon trenutka dodjele.',
  homework_empty: 'Odaberite primatelja i dodajte upute za učenika ili sadržaj.',
  homework_operationmismatch: 'Zahtjev je izmijenjen. Učitajte spremljeno stanje prije nastavka.',
  homework_invalid: 'Provjerite obvezna polja i odabrane vrijednosti.',
}

export function explain(error: unknown) {
  if (error instanceof ApiError) {
    if (error.status === 404) return 'Zadaća, primatelj ili izvor nisu dostupni. Provjerite odabir.'
    return errors[error.code] ?? error.message
  }
  return 'Odgovor nije primljen. Ponovite isti zahtjev kako biste provjerili rezultat.'
}

const localFormat = new Intl.DateTimeFormat('sv-SE', {
  timeZone: 'Europe/Zagreb', year: 'numeric', month: '2-digit', day: '2-digit', hour: '2-digit', minute: '2-digit',
})
export const asLocal = (utc: string | null) => utc ? localFormat.format(new Date(utc)).replace(' ', 'T') : ''
export const showDue = (utc: string | null) => utc ? asLocal(utc).split('T').reverse().join(' · ') : 'Bez roka'

// Round-trip each possible Zagreb offset so a gap cannot be shifted by the browser's local zone.
export function possibleInstants(local: string) {
  if (!/^\d{4}-\d\d-\d\dT\d\d:\d\d$/.test(local)) return []
  return ['+02:00', '+01:00'].flatMap(offset => {
    const instant = new Date(local + offset)
    if (!Number.isFinite(instant.getTime()) || asLocal(instant.toISOString()) !== local) return []
    return [{ offset, utc: instant.toISOString() }]
  })
}
