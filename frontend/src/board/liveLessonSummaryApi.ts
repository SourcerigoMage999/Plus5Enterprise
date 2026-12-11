import { apiRequest } from '../api/apiClient.ts'

export type LiveActivityStatus = 'Pending' | 'InProgress' | 'Paused' | 'Completed' | 'Partial' | 'Skipped'

export interface LiveSummaryAccuracy {
  status: 'Available' | 'NotAvailable' | 'HiddenPendingFeedback'
  evaluatedCount?: number
  correctCount?: number
  percent?: number
}

interface Page<T> { items: T[]; hasNext: boolean }
type StatusCounts = Record<Uncapitalize<LiveActivityStatus> | 'total', number>

export interface LiveSummaryActivity {
  id: string
  name: string
  origin: 'Planned' | 'AdHoc'
  status: LiveActivityStatus
  statusReason: string | null
  runtimeSortOrder: number
  plannedSortOrder: number | null
  plannedDurationMinutes: number | null
  adHocDurationMinutes: number | null
  actualStartOrder: number | null
  startedAtUtc: string | null
  completedAtUtc: string | null
  measuredActiveSeconds: number | null
}

export interface LiveSummaryParticipant {
  id: string
  name: string
  submissionStatus: 'NoSubmission' | 'Submitted'
  submittedAttemptCount: number
  accuracy: LiveSummaryAccuracy
}

export interface LiveSummaryHistory {
  activityId: string
  transitions: Page<{ revision: number; occurredAtUtc: string; action: string }>
  plannedMaterials: Page<{ materialVersionId: string; title: string | null; version: number | null; wasUsed: boolean }>
  materialUsages: Page<{ usageId: string; materialVersionId: string; title: string | null; version: number | null;
    startedAtUtc: string; endedAtUtc: string | null; classification: 'AdHoc' | 'MatchesPlannedExactVersion' | 'AdditionalOrReplacementVersion' }>
  taskVersions: Page<{ usageId: string; taskVersionId: string; versionNumber: number }>
}

export interface LiveLessonSummary {
  sessionId: string
  sessionStatus: 'InProgress' | 'Completed' | 'Voided'
  lessonSessionRevision: number
  readAtUtc: string
  baselinePlanVersionId: string
  baselineVersionNumber: number
  goal: string
  isGroup: boolean
  scope: { activityId: string | null; participantId: string | null; activityPage: number; participantPage: number; historyPage: number }
  time: { plannedTotalMinutes: number; plannedActivitiesMinutes: number; elapsedSeconds: number | null;
    overrunSeconds: number | null; plannedRemainingSeconds: number | null; adHocRemainingMinutes: number; measuredActiveSeconds: number | null }
  progress: { planned: StatusCounts; adHoc: StatusCounts; fullyCompletedPercent: number | null; plannedFullyCompletedPercent: number | null }
  coverage: { participantCount: number; participantsWithSubmissionCount: number;
    participantsWithoutSubmissionCount: number; submittedAttemptCount: number }
  accuracy: LiveSummaryAccuracy
  activities: Page<LiveSummaryActivity>
  participants: Page<LiveSummaryParticipant>
  history: LiveSummaryHistory | null
}

export async function getLiveLessonSummary(sessionId: string, search: string, signal: AbortSignal) {
  const response = await apiRequest(`/lesson-sessions/${sessionId}/live-summary${search ? `?${search}` : ''}`,
    { signal, cache: 'no-store' })
  return await response.json() as LiveLessonSummary
}
