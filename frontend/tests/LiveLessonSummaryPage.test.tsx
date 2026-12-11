import { fireEvent, render, screen, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router'
import { describe, expect, it, vi } from 'vitest'
import { LiveLessonSummaryPage } from '../src/board/LiveLessonSummaryPage.tsx'
import type { LiveLessonSummary } from '../src/board/liveLessonSummaryApi.ts'

const now = '2026-12-11T09:00:00Z'
const counts = { pending: 1, inProgress: 0, paused: 0, completed: 0, partial: 1, skipped: 0, total: 2 }
const visible = { status: 'Available', evaluatedCount: 3, correctCount: 2, percent: 66.7 } as const
const awaiting = { status: 'HiddenPendingFeedback', evaluatedCount: 2, correctCount: 2, percent: 100 } as const

function summary(activity: string | null, published: boolean): LiveLessonSummary {
  return {
    sessionId: 'session', sessionStatus: 'InProgress', lessonSessionRevision: 7, readAtUtc: now,
    baselinePlanVersionId: 'ready', baselineVersionNumber: 1, goal: 'Vježbati vremena.', isGroup: true,
    scope: { activityId: activity, participantId: null, activityPage: 1, participantPage: 1, historyPage: 1 },
    time: { plannedTotalMinutes: 45, plannedActivitiesMinutes: 40, elapsedSeconds: 826,
      plannedRemainingSeconds: 600, adHocRemainingMinutes: 0, measuredActiveSeconds: null, overrunSeconds: 0 },
    progress: { planned: counts, adHoc: { ...counts, partial: 0, pending: 0, total: 0 },
      fullyCompletedPercent: 0, plannedFullyCompletedPercent: 0 },
    coverage: { participantCount: 2, participantsWithSubmissionCount: 1, participantsWithoutSubmissionCount: 1, submittedAttemptCount: 4 },
    accuracy: published ? visible : awaiting,
    activities: { hasNext: false, items: [{ id: 'check', name: 'Provjera', origin: 'Planned', status: 'Partial',
      statusReason: 'Nastaviti poslije.', runtimeSortOrder: 0, plannedSortOrder: 1, actualStartOrder: 2,
      plannedDurationMinutes: 15, adHocDurationMinutes: null, measuredActiveSeconds: null,
      startedAtUtc: now, completedAtUtc: now }] },
    participants: { hasNext: false, items: [
      { id: 'lana', name: 'Lana Kovač', submissionStatus: 'Submitted', submittedAttemptCount: 4,
        accuracy: published ? visible : awaiting },
      { id: 'iva', name: 'Iva Jurić', submissionStatus: 'NoSubmission', submittedAttemptCount: 0,
        accuracy: { status: 'NotAvailable' } },
    ] },
    history: activity ? {
      activityId: activity, transitions: { items: [{ revision: 4, occurredAtUtc: now, action: 'START' }], hasNext: false },
      plannedMaterials: { items: [{ materialVersionId: 'a', title: 'Vježba A', version: 1, wasUsed: true }], hasNext: false },
      materialUsages: { items: ['a', 'b', 'a'].map((materialVersionId, index) => ({
        usageId: String(index), materialVersionId, title: materialVersionId === 'a' ? 'Vježba A' : 'Vježba B',
        version: 1, startedAtUtc: now, endedAtUtc: now,
        classification: materialVersionId === 'a' ? 'MatchesPlannedExactVersion' : 'AdditionalOrReplacementVersion',
      })), hasNext: false },
      taskVersions: { items: [], hasNext: false },
    } : null,
  }
}

function json(body: LiveLessonSummary) {
  return new Response(JSON.stringify(body), { status: 200, headers: { 'Content-Type': 'application/json' } })
}

function renderSummary() {
  return render(<MemoryRouter initialEntries={['/board/sessions/session/live-summary?returnActivity=warmup']}>
    <Routes><Route path="/board/sessions/:lessonSessionId/live-summary" element={<LiveLessonSummaryPage />} /></Routes>
  </MemoryRouter>)
}

describe('Live Lesson Summary', () => {
  it('displays the server accuracy decision, partial work and non-submitters', async () => {
    let published = false
    vi.mocked(fetch).mockImplementation(async () => json(summary(null, published)))
    renderSummary()
    const region = await screen.findByRole('region', { name: 'Rezultati dosadašnjeg rada' })
    expect(within(region).getAllByText('Povratna informacija čeka objavu')).toHaveLength(2)
    expect(within(region).queryByText(/100|2 \/ 2/)).not.toBeInTheDocument()
    const nonSubmitter = within(region).getByRole('link', { name: 'Iva Jurić' }).closest('li')
    expect(nonSubmitter).not.toBeNull()
    expect(within(nonSubmitter!).getByText('Nedovoljno podataka')).toBeInTheDocument()
    expect(screen.getByText('Preostali rad nije potpuno izveden.')).toBeInTheDocument()
    expect(screen.getAllByText('Nije dostupno').length).toBeGreaterThan(0)
    expect(screen.getByRole('link', { name: /Natrag na Ploču/ })).toHaveAttribute('href', '/board/sessions/session?activity=warmup')

    published = true
    fireEvent.click(screen.getByRole('button', { name: 'Osvježi sažetak' }))
    const refreshed = await screen.findByRole('region', { name: 'Rezultati dosadašnjeg rada' })
    expect(within(refreshed).getAllByText(/66,7/)).toHaveLength(2)
  })

  it('loads exact material history and preserves the scoped diagnostic links through read requests', async () => {
    vi.mocked(fetch).mockImplementation(async input => json(summary(String(input).includes('activityId=check') ? 'check' : null, false)))
    renderSummary()
    fireEvent.click(await screen.findByRole('button', { name: 'Povijest aktivnosti Provjera' }))
    await screen.findByRole('heading', { name: 'Stvarno korišteni materijali' })
    expect(screen.getAllByText('Vježba A · v1', { exact: true })).toHaveLength(2)
    expect(screen.getByText(/Dodatna ili zamjenska verzija/)).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Lana Kovač' })).toHaveAttribute('href',
      '/board/sessions/session/participants/lana/diagnostic?activity=check')
    expect(vi.mocked(fetch).mock.calls.every(([, options]) => options?.cache === 'no-store'
      && (!options.method || options.method === 'GET'))).toBe(true)
  })
})
