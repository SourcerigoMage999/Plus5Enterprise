import { apiRequest } from '../api/apiClient.ts'

export interface DiagnosticAnswer {
  option: string
  text: string | null
  isCorrect?: boolean | null
  earnedPoints?: number | null
  maxPoints?: number | null
}

export interface DiagnosticAttempt {
  id: string
  number: number
  submittedAtUtc: string
  original: DiagnosticAnswer
  effective: DiagnosticAnswer
  corrections: {
    id: string; actorId: string; correctedAtUtc: string; reason: string
    previous: DiagnosticAnswer; revised: DiagnosticAnswer
  }[]
}

export interface DiagnosticTask {
  id: string
  version: number
  prompt: string
  knowledgeComponents: string[]
  possibleDifficulty?: boolean | null
  attempts: DiagnosticAttempt[]
}

export interface DiagnosticSegment {
  id: string
  materialVersionId: string
  title: string
  version: number
  startedAtUtc: string
  endedAtUtc: string | null
  eligibleTasks: number
  submittedTasks: number
  submissionCount: number
  correctTasks?: number | null
  tasks: DiagnosticTask[]
}

export interface DiagnosticActivity {
  id: string
  name: string
  status: string
  feedbackVisible: boolean
  submissionCount: number
  segments: DiagnosticSegment[]
}

export interface DiagnosticPage {
  sessionId: string
  sessionStatus: string
  revision: number
  readAtUtc: string
  participantId: string
  participantName: string
  activityId: string | null
  currentActivityId: string | null
  previousParticipantId: string | null
  nextParticipantId: string | null
  participantPosition: number
  participantCount: number
  activities: DiagnosticActivity[]
}

export interface DiagnosticResponse {
  page: DiagnosticPage
  nextCursor: string | null
}

export async function getStudentDiagnostic(sessionId: string, participantId: string,
  activityId: string | null, cursor: string | null, signal: AbortSignal) {
  const search = new URLSearchParams()
  if (activityId) search.set('activityId', activityId)
  if (cursor) search.set('cursor', cursor)
  const response = await apiRequest(`/lesson-sessions/${sessionId}/participants/${participantId}/diagnostic?${search}`,
    { signal, cache: 'no-store' })
  return await response.json() as DiagnosticResponse
}
