import { getJson } from '../api/apiClient.ts'

export const goalOutcomes = {
  Achieved: 'Ostvaren', PartiallyAchieved: 'Djelomično ostvaren',
  NotAchieved: 'Nije ostvaren', InsufficientlyAssessed: 'Nije dovoljno procijenjen',
} as const

export interface LessonHistoryRow {
  readonly lessonSessionId: string
  readonly planGoal: string
  readonly lessonPlanVersionId: string
  readonly contextName: string | null
  readonly isGroup: boolean
  readonly topic: string | null
  readonly materialProgram: string | null
  readonly materialGrade: string | null
  readonly status: 'Completed' | 'Voided'
  readonly goalOutcome: keyof typeof goalOutcomes
  readonly startedAtUtc: string
  readonly completedAtUtc: string
  readonly elapsedSeconds: number
  readonly scheduledStartsAtUtc: string | null
  readonly scheduledEndsAtUtc: string | null
  readonly scheduledTimeZoneId: string | null
  readonly accuracy: {
    readonly status: 'Available' | 'HiddenPendingFeedback' | 'NotAvailable' | 'NotApplicable'
    readonly percent?: number
  }
  readonly participantAccuracy: boolean
}

export interface LessonHistoryOverview {
  readonly from: string
  readonly through: string
  readonly completed: number
  readonly achieved: number
  readonly partiallyAchieved: number
  readonly notAchieved: number
  readonly insufficientlyAssessed: number
  readonly averageElapsedSeconds: number | null
}

export interface LessonHistoryPageData {
  readonly items: readonly LessonHistoryRow[]
  readonly totalCount: number
  readonly nextCursor: string | null
  readonly contextName: string | null
  readonly timeZoneId: string
  readonly overview: LessonHistoryOverview
}

export interface HistoryOption { readonly id: string; readonly label: string }
export type HistoryOptionKind = 'Student' | 'Group' | 'Program' | 'Grade' | 'Topic' | 'Material'

const endpoint = '/lesson-sessions/history'

export function getLessonHistory(parameters: URLSearchParams, signal: AbortSignal) {
  return getJson<LessonHistoryPageData>(`${endpoint}?${parameters}`, signal)
}

export function getHistoryOptions(kind: HistoryOptionKind, search: string, selectedId: string, signal: AbortSignal) {
  const parameters = new URLSearchParams({ kind })
  if (search) parameters.set('search', search)
  if (selectedId) parameters.set('selectedId', selectedId)
  return getJson<readonly HistoryOption[]>(`${endpoint}/options?${parameters}`, signal)
}
