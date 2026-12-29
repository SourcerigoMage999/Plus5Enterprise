import { getJson } from '../api/apiClient.ts'

export interface HomeworkRow {
  id: string
  title: string
  status: 'Draft' | 'Active' | 'Closed' | 'Cancelled'
  context: string
  linked: boolean
  voided: boolean
  assigned: string | null
  due: string | null
  total: number
  submitted: number
  waiting: number
  late: number
  overdue: boolean
}

export interface Overview {
  rows: HomeworkRow[]
  assignments: number
  submitted: number
  waiting: number
  missing: number
  overdue: number
  upcoming: number
  nextCursor: string | null
}

export function loadHomework(key: string, signal: AbortSignal) {
  return getJson<Overview>(`/homework?${key}`, signal)
}

export function loadOptions(kind: string, search: string, selectedId: string, signal: AbortSignal) {
  const values = new URLSearchParams({ kind })
  if (search) values.set('search', search)
  if (selectedId) values.set('selectedId', selectedId)
  return getJson<readonly { id: string; label: string }[]>(`/homework/options?${values}`, signal)
}
