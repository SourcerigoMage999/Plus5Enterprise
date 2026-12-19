import { fireEvent, render, screen, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router'
import { describe, expect, it, vi } from 'vitest'
import { LessonHistoryDetailPage } from '../src/history/LessonHistoryDetailPage.tsx'
import type { LessonHistoryDetail } from '../src/history/lessonHistoryDetailApi.ts'

const timestamp = '2026-12-14T11:00:00Z'
const statusCounts = { pending: 0, inProgress: 0, paused: 0, completed: 1, partial: 0, skipped: 0, total: 1 }
const hidden = { status: 'HiddenPendingFeedback' } as const
const component = { id: 'component', name: 'Razlomci', modelCode: 'MAT', modelVersion: '2026' }
const record: LessonHistoryDetail = {
  summary: {
    sessionId: 'original', sessionStatus: 'Voided', lessonSessionRevision: 7, readAtUtc: timestamp, baselinePlanVersionId: 'plan-v1',
    baselineVersionNumber: 1, goal: 'Računanje razlomaka', isGroup: true, accuracy: hidden,
    time: { plannedTotalMinutes: 45, plannedActivitiesMinutes: 45, elapsedSeconds: 2400, overrunSeconds: null,
      plannedRemainingSeconds: 0, adHocRemainingMinutes: 0, measuredActiveSeconds: null },
    scope: { activityId: null, participantId: null, activityPage: 1, participantPage: 1, historyPage: 1 },
    progress: { planned: statusCounts, adHoc: statusCounts, fullyCompletedPercent: null, plannedFullyCompletedPercent: null },
    coverage: { participantCount: 1, participantsWithSubmissionCount: 1, participantsWithoutSubmissionCount: 0, submittedAttemptCount: 1 },
    activities: { hasNext: false, items: [{ id: 'activity', name: 'Vježba s razlomcima', origin: 'Planned', status: 'Partial', statusReason: 'Nastaviti poslije',
      runtimeSortOrder: 1, plannedSortOrder: 0, plannedDurationMinutes: 30, adHocDurationMinutes: null, actualStartOrder: 2,
      startedAtUtc: timestamp, completedAtUtc: timestamp, measuredActiveSeconds: null }] },
    participants: { hasNext: false, items: [{ id: 'iva', name: 'Iva', submissionStatus: 'Submitted', submittedAttemptCount: 1, accuracy: hidden }] },
    history: null,
  },
  contextName: 'Grupa B1', dossierStudentId: 'student', goalOutcome: 'PartiallyAchieved', startedAtUtc: timestamp, completedAtUtc: timestamp,
  voidedAtUtc: timestamp, voidReason: 'Pogrešno evidentiran sat', calendarStatus: 'Held', scheduledStartsAtUtc: null,
  scheduledEndsAtUtc: null, scheduledTimeZoneId: null, timeZoneId: 'Europe/Zagreb',
  notes: { summary: 'Završna bilješka', observedDifficulties: null, homeworkSuggestion: 'Riješiti dva zadatka', followUp: 'Ponoviti temu' },
  audit: [{ action: 'LESSON_COMPLETED', occurredAtUtc: timestamp, appliedRevision: 6 },
    { action: 'LESSON_VOIDED', occurredAtUtc: timestamp, appliedRevision: 7 }],
  previousSessionId: 'previous', nextSessionId: null,
  scope: { activityId: null, activityPage: 1, participantPage: 1, historyPage: 1, manifestPage: 1, topicPage: 1,
    evidenceAttemptId: null, evidencePage: 1 },
  manifest: { hasNext: false, items: [{ attemptId: 'attempt', participantName: 'Iva', activityName: 'Provjera', usageId: 'usage',
    materialVersionId: 'material', materialTitle: 'Zbirka', materialVersionNumber: 2, taskVersionId: 'task', taskPrompt: 'Razlomak',
    taskVersionNumber: 3, disposition: 'Included', currentValidity: 'Invalidated', feedbackVisible: true, evidenceRootId: 'root' }] },
  topics: { hasNext: false, items: [component] }, evidenceHistory: null,
}

function reply(value: unknown, status = 200) { return new Response(JSON.stringify(value), { status }) }

function renderDetail(context = false) {
  render(<MemoryRouter initialEntries={[{ pathname: '/history/original', state: context ? {
    historyReturn: '/history?studentId=student&kind=Group&cursor=obsolete', listState: { search: 'razlomci' },
  } : null }]}><Routes><Route path="/history/:lessonSessionId" element={<LessonHistoryDetailPage />} /></Routes></MemoryRouter>)
}

describe('Historical lesson detail', () => {
  it('preserves filtered neighbor navigation and renders a read-only audit and lineage', async () => {
    vi.mocked(fetch).mockImplementation(async (input, init) => {
      expect(init?.method).toBeUndefined()
      const url = new URL(String(input), 'http://localhost')
      expect(url.searchParams.get('studentId')).toBe('student')
      expect(url.searchParams.get('search')).toBe('razlomci')
      expect(url.searchParams.get('cursor')).toBeNull()
      if (url.pathname.endsWith('/previous/history')) return reply({ ...record, contextName: 'Prethodna grupa' })
      if (url.searchParams.get('evidenceAttemptId') === 'attempt') return reply({ ...record,
        scope: { ...record.scope, evidenceAttemptId: 'attempt' }, evidenceHistory: { hasNext: false, items: [
          { id: 'root', predecessorId: null, kind: 'Observation', occurredAtUtc: timestamp, recordedAtUtc: timestamp,
            reasonCode: null, score: 1, targets: [component] },
          { id: 'void', predecessorId: 'root', kind: 'Invalidation', occurredAtUtc: timestamp, recordedAtUtc: timestamp,
            reasonCode: 'LESSON_VOIDED', score: null, targets: [] },
        ] } })
      return reply(record)
    })
    renderDetail(true)
    await screen.findByRole('heading', { name: 'Audit poništavanja' })
    expect(screen.getByText('Uključen pri završetku · Invalidiran')).toBeInTheDocument()
    expect(screen.getByText('Riješiti dva zadatka')).toBeInTheDocument()
    expect(screen.getByText('Mastery prije sata')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Sljedeći sat →' })).toBeDisabled()
    expect(screen.queryByRole('button', { name: /poništi|spremi/i })).not.toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Povijest Evidencea' }))
    await screen.findByText('Invalidacija')
    fireEvent.click(screen.getByRole('link', { name: /Prethodni sat/ }))
    await screen.findByText('Računanje razlomaka · Prethodna grupa')
  })

  it('opens the selected participant diagnostic with original and corrected options and server-redacted scores', async () => {
    vi.mocked(fetch).mockImplementation(async input => {
      if (!String(input).includes('/participants/iva/diagnostic')) return reply(record)
      return reply({ nextCursor: null, page: { participantName: 'Iva', sessionStatus: 'Voided', activities: [{ id: 'activity',
        name: 'Quick Check', feedbackVisible: false, submissionCount: 1, segments: [{ id: 'segment', title: 'Vježba', version: 2,
          eligibleTasks: 1, submittedTasks: 1, submissionCount: 1, tasks: [{ id: 'task', prompt: 'Odaberi razlomak', version: 3,
            knowledgeComponents: [], attempts: [{ id: 'attempt', number: 1, submittedAtUtc: timestamp,
              original: { option: 'A', text: '1/3' }, effective: { option: 'B', text: '2/3' }, corrections: [] }] }] }] }] } })
    })
    renderDetail()
    fireEvent.click(await screen.findByRole('button', { name: 'Pokušaji učenika' }))
    const attempts = await screen.findByRole('region', { name: 'Povijest pokušaja odabranog sudionika' })
    expect(await within(attempts).findByText('Izvorni odgovor')).toBeInTheDocument()
    expect(within(attempts).getByText('Efektivni odgovor')).toBeInTheDocument()
    expect(within(attempts).queryByText(/· Točno|· Netočno/)).not.toBeInTheDocument()
  })
})
