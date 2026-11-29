import { getJson, postJson } from '../api/apiClient.ts'

export interface LessonSessionActivity {
  readonly id: string
  readonly sourceLessonActivityId: string | null
  readonly sortOrder: number
  readonly origin: 'Planned' | 'AdHoc'
  readonly status: 'Pending' | 'InProgress' | 'Paused' | 'Completed' | 'Partial' | 'Skipped'
  readonly name: string
  readonly purpose: string
  readonly durationMinutes: number
  readonly workMode: string
  readonly description: string | null
  readonly studentInstructions: string | null
  readonly showStudentInstructionsOnBoard: boolean
  readonly showProgressOnBoard: boolean
  readonly materialVersionIds: string[]
  readonly assessableTaskVersionIds: string[]
  readonly feedbackMode: 'Immediate' | 'Deferred'
  readonly feedbackReleasedAtUtc: string | null
  readonly currentMaterialVersionId: string | null
  readonly currentAssessableTaskVersionId: string | null
  readonly statusReason: string | null
  readonly materialUsages: { id: string; materialVersionId: string; title: string; versionNumber: number; endedAtUtc: string | null }[]
  readonly plannedMaterials: { id: string; title: string; versionNumber: number }[]
  readonly progress: { participantId: string; completedTasks: number; availableTasks: number; correctTasks: number | null }[]
  readonly tasks: { id: string; materialVersionId: string; prompt: string; options: { key: string; text: string }[] }[]
  readonly attempts: { id: string; lessonSessionParticipantId: string; assessableTaskVersionId: string
    attemptNumber: number; selectedOptionKey: string; isCorrect: boolean | null }[]
}

export interface LessonSession {
  readonly id: string
  readonly lessonPlanId: string
  readonly lessonPlanVersionId: string
  readonly lessonPlanVersionNumber: number
  readonly calendarSessionId: string | null
  readonly participantType: 'student' | 'group'
  readonly participantName: string
  readonly goal: string
  readonly status: 'InProgress' | 'Completed' | 'Voided'
  readonly startedAtUtc: string
  readonly scheduledStartsAtUtc: string | null
  readonly scheduledEndsAtUtc: string | null
  readonly scheduledTimeZoneId: string | null
  readonly lastCommittedAtUtc: string
  readonly revision: number
  readonly rowVersion: string
  readonly participants: { id: string; studentId: string; name: string }[]
  readonly activities: LessonSessionActivity[]
}

export interface ActiveLessonSession {
  readonly id: string
  readonly lessonPlanId: string
  readonly lessonPlanVersionId: string
  readonly calendarSessionId: string | null
  readonly participantType: 'student' | 'group'
  readonly participantName: string
  readonly goal: string
  readonly startedAtUtc: string
  readonly lastCommittedAtUtc: string
  readonly revision: number
  readonly activityCount: number
}

export function startLessonSession(lessonPlanId: string, lessonPlanVersionId: string,
  calendarSessionId: string | null, startOperationId: string) {
  return postJson<LessonSession>(`/lesson-plans/${lessonPlanId}/lesson-sessions/start`, {
    lessonPlanVersionId, calendarSessionId, startOperationId,
  })
}

export function getActiveLessonSessions(signal?: AbortSignal) {
  return getJson<ActiveLessonSession[]>('/lesson-sessions/active', signal)
}

export function getLessonSession(id: string, signal?: AbortSignal) {
  return getJson<LessonSession>(`/lesson-sessions/${id}`, signal)
}

export interface RuntimeKnowledgeBlock { id: string; name: string; durationMinutes: number }

export function getRuntimeKnowledgeBlocks(id: string) {
  return getJson<RuntimeKnowledgeBlock[]>(`/lesson-sessions/${id}/knowledge-blocks`)
}

export interface RuntimeInstruction {
  title: string
  description: string | null
  slideCount: number
  slideNumber: number
  elements: { kind: string; text: string | null; rows: string[][] }[]
}

export function getRuntimeInstruction(id: string, activityId: string, slide: number) {
  return getJson<RuntimeInstruction>(`/lesson-sessions/${id}/activities/${activityId}/instruction?slide=${slide}`)
}

export function reorderLessonSessionTimeline(id: string, expectedRevision: number,
  activityIds: string[], operationId: string) {
  return postJson<LessonSession>(`/lesson-sessions/${id}/mutations`, {
    type: 'ReorderTimeline', operationId, expectedRevision, activityIds,
  })
}

export function writeActivityRuntime(
  sessionId: string,
  path: string,
  command: Readonly<Record<string, string | number | null>>,
  expectedRevision: number,
  operationId: string,
) {
  return postJson<{ revision: number; committedAtUtc: string }>(
    `/lesson-sessions/${sessionId}/${path}`,
    { ...command, expectedRevision, operationId },
  )
}
