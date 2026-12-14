import { apiRequest, postJson } from '../api/apiClient.ts'

export interface ClosureCandidate {
  attemptId: string
  participantName: string
  activityName: string
  materialTitle: string
  materialVersionNumber: number
  taskVersionNumber: number
  taskPrompt: string
  eligibility: 'Eligible' | 'DeferredPending' | 'NotEligible'
  effectiveScore?: number
}

export interface LessonClosurePreview {
  revision: number
  versionNumber: number
  goal: string
  plannedTargetMinutes: number
  activities: { id: string; name: string; plannedOrder: number | null; plannedMinutes: number | null;
    runtimeOrder: number; status: string; statusReason: string | null }[]
  unresolvedActivities: number
  unpublishedDeferredCandidates: number
  candidateCount: number
  page: number
  hasNext: boolean
  candidates: ClosureCandidate[]
}

export interface LessonClosureRecord {
  revision: number
  status: 'Completed' | 'Voided'
  goalOutcome: string
  completedAtUtc: string
  voidedAtUtc: string | null
  voidReason: string | null
  closureSummary: string | null
  observedDifficulties: string | null
  followUpText: string | null
  homeworkSuggestionText: string | null
  page: number
  hasNext: boolean
  evidenceManifest: { attemptId: string; evidenceRootId: string | null; exclusionReason: string | null }[]
}

export async function readClosure<T>(sessionId: string, view: 'closure-preview' | 'closure-record', page: number, signal: AbortSignal) {
  const response = await apiRequest(`/lesson-sessions/${sessionId}/${view}?page=${page}`, { signal, cache: 'no-store' })
  return await response.json() as T
}

export async function writeClosure(sessionId: string, command: 'complete' | 'void', payload: object) {
  await postJson(`/lesson-sessions/${sessionId}/${command}`, payload)
}
