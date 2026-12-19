import { fireEvent, render, screen, within } from '@testing-library/react'
import { Link, MemoryRouter, Route, Routes, useLocation } from 'react-router'
import { describe, expect, it, vi } from 'vitest'
import { LessonHistoryPage } from '../src/history/LessonHistoryPage.tsx'
import { historyReturnState } from '../src/history/historyNavigation.ts'
import type { LessonHistoryPageData, LessonHistoryRow } from '../src/history/lessonHistoryApi.ts'

const row: LessonHistoryRow = {
  lessonSessionId: 'original', planGoal: 'Računanje razlomaka', lessonPlanVersionId: 'ready-v1',
  contextName: 'Grupa B1', isGroup: true, topic: 'Razlomci', materialProgram: null, materialGrade: null,
  status: 'Completed', goalOutcome: 'PartiallyAchieved', startedAtUtc: '2026-03-29T00:50:00Z',
  completedAtUtc: '2026-03-29T01:20:00Z', elapsedSeconds: 1800, scheduledStartsAtUtc: null,
  scheduledEndsAtUtc: null, scheduledTimeZoneId: null, accuracy: { status: 'HiddenPendingFeedback' }, participantAccuracy: true,
}
const page: LessonHistoryPageData = {
  items: [row], totalCount: 2, nextCursor: 'next=', contextName: 'Iva Jurić', timeZoneId: 'Europe/Zagreb',
  overview: { from: '2026-03-23', through: '2026-03-29', completed: 1, achieved: 0, partiallyAchieved: 1,
    notAchieved: 0, insufficientlyAssessed: 0, averageElapsedSeconds: 1800 },
}

function reply(value: unknown, status = 200) {
  return new Response(JSON.stringify(value), { status, headers: { 'Content-Type': 'application/json' } })
}

function renderHistory(path = '/history') {
  return render(<MemoryRouter initialEntries={[path]}><Routes>
    <Route path="/history" element={<LessonHistoryPage />} />
    <Route path="/history/:lessonSessionId" element={<HistoricalDetailDestination />} />
  </Routes></MemoryRouter>)
}

function HistoricalDetailDestination() {
  const history = historyReturnState(useLocation().state)
  return <section><h1>Detalj održanog sata</h1><Link to={history?.historyReturn ?? '/history'} state={history?.listState}>Povijest sati</Link></section>
}

describe('Lesson History', () => {
  it('uses the dossier filter, displays redaction, and returns with the same cursor and search from historical detail', async () => {
    vi.mocked(fetch).mockImplementation(async input => {
      const url = new URL(String(input), 'http://localhost')
      expect(url.pathname).toBe('/api/v1/lesson-sessions/history')
      expect(url.searchParams.get('studentId')).toBe('student-1')
      return reply(url.searchParams.has('cursor') ? { ...page, nextCursor: null,
        items: [{ ...row, lessonSessionId: 'voided', planGoal: 'Ponoviti razlomke', status: 'Voided', accuracy: { status: 'NotApplicable' } }] } : page)
    })
    renderHistory('/history?studentId=student-1')
    await screen.findByText('Skriveno do objave')
    expect(screen.getByText('Točnost učenika')).toBeInTheDocument()
    expect(screen.getByText('01:50 – 03:20')).toBeInTheDocument()
    fireEvent.change(screen.getByRole('searchbox', { name: 'Pretraži sate' }), { target: { value: 'razlomke' } })
    fireEvent.click(screen.getByRole('button', { name: 'Pokreni pretragu' }))
    fireEvent.click(await screen.findByRole('button', { name: 'Sljedeća' }))
    await screen.findByText('Ponoviti razlomke')
    expect(screen.queryByText('Točnost učenika')).not.toBeInTheDocument()
    fireEvent.click(screen.getByRole('link', { name: 'Otvori detalj sata' }))
    await screen.findByRole('heading', { name: 'Detalj održanog sata' })
    fireEvent.click(screen.getByRole('link', { name: 'Povijest sati' }))
    await screen.findByText('Ponoviti razlomke')
    expect(screen.getByRole('searchbox', { name: 'Pretraži sate' })).toHaveValue('razlomke')
    expect(screen.getByRole('button', { name: 'Prethodna' })).toBeEnabled()
  })

  it('retries an API error and applies exact filters with empty results', async () => {
    vi.mocked(fetch).mockResolvedValueOnce(reply({ title: 'Busy' }, 503)).mockImplementation(async input => {
      const url = new URL(String(input), 'http://localhost')
      if (url.pathname.endsWith('/options')) return reply(url.searchParams.get('kind') === 'Topic'
        ? [{ id: 'component-v2', label: 'Razlomci · MAT / 2' }] : [])
      return reply(url.searchParams.get('knowledgeComponentId') === 'component-v2' ? { ...page, items: [], totalCount: 0 } : page)
    })
    renderHistory()
    expect(await screen.findByRole('alert')).toHaveTextContent('Povijest sati trenutačno nije dostupna')
    fireEvent.click(screen.getByRole('button', { name: 'Pokušaj ponovno' }))
    expect(await screen.findByRole('heading', { name: 'Računanje razlomaka' })).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Filteri' }))
    const topic = screen.getByRole('combobox', { name: 'Tema / Knowledge Component' })
    await within(topic).findByRole('option', { name: 'Razlomci · MAT / 2' })
    fireEvent.change(topic, { target: { value: 'component-v2' } })
    await screen.findByRole('heading', { name: 'Nema rezultata za odabrane filtre' })
  })
})
