import { getJson } from '../api/apiClient.ts'
import type { LiveLessonSummary } from '../board/liveLessonSummaryApi.ts'
import type { goalOutcomes } from './lessonHistoryApi.ts'

export interface HistoryDetailScope {
  activityId: string | null
  activityPage: number
  participantPage: number
  historyPage: number
  manifestPage: number
  topicPage: number
  evidenceAttemptId: string | null
  evidencePage: number
}

export interface HistoricalTopic { id: string; name: string; modelCode: string; modelVersion: string }
export interface HistoricalManifestItem {
  attemptId: string; participantName: string; activityName: string; usageId: string; materialVersionId: string;
  materialTitle: string; materialVersionNumber: number; taskVersionId: string; taskPrompt: string; taskVersionNumber: number;
  disposition: 'Included' | 'Excluded'; currentValidity: 'Valid' | 'Invalidated' | 'Unavailable' | 'NotApplicable';
  feedbackVisible: boolean; evidenceRootId?: string; exclusionReason?: string;
}
export interface HistoricalEvidenceEvent {
  id: string; predecessorId: string | null; kind: 'Observation' | 'Correction' | 'Invalidation';
  occurredAtUtc: string; recordedAtUtc: string; reasonCode: string | null; score: number | null; targets: HistoricalTopic[];
}
interface Page<T> { items: T[]; hasNext: boolean }
export interface LessonHistoryDetail {
  summary: LiveLessonSummary
  contextName: string | null
  dossierStudentId: string | null
  goalOutcome: keyof typeof goalOutcomes
  startedAtUtc: string
  completedAtUtc: string
  voidedAtUtc: string | null
  voidReason: string | null
  calendarStatus: string | null
  scheduledStartsAtUtc: string | null
  scheduledEndsAtUtc: string | null
  scheduledTimeZoneId: string | null
  timeZoneId: string
  notes: { summary: string | null; observedDifficulties: string | null; homeworkSuggestion: string | null; followUp: string | null }
  audit: { action: string; occurredAtUtc: string; appliedRevision: number | null }[]
  previousSessionId: string | null
  nextSessionId: string | null
  scope: HistoryDetailScope
  manifest: Page<HistoricalManifestItem>
  topics: Page<HistoricalTopic>
  evidenceHistory: Page<HistoricalEvidenceEvent> | null
}

export function getLessonHistoryDetail(sessionId: string, search: string, signal: AbortSignal) {
  return getJson<LessonHistoryDetail>(`/lesson-sessions/${encodeURIComponent(sessionId)}/history?${search}`, signal)
}
