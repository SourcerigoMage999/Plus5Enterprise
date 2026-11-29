import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router'
import { describe, expect, it, vi } from 'vitest'
import { StudentDiagnosticPage } from '../src/board/StudentDiagnosticPage.tsx'
import type { DiagnosticResponse } from '../src/board/studentDiagnosticApi.ts'

const date = '2026-11-29T12:00:00Z'
const wrong = { option: 'B', text: 'Ever', isCorrect: false, earnedPoints: 0, maxPoints: 1 }
const corrected = { option: 'A', text: 'Already', isCorrect: true, earnedPoints: 1, maxPoints: 1 }

function response(participantId: string, visible: boolean, all = false): DiagnosticResponse {
  const correction = { id: 'correction', actorId: 'teacher', correctedAtUtc: date,
    reason: 'Ispravak unosa', previous: wrong, revised: corrected }
  return { nextCursor: 'page-two', page: {
    sessionId: 'session', sessionStatus: 'InProgress', revision: 7, readAtUtc: date,
    participantId, participantName: participantId === 'first' ? 'Petar Horvat' : 'Sara Kovač',
    activityId: all ? null : 'activity', currentActivityId: 'activity',
    previousParticipantId: participantId === 'first' ? null : 'first',
    nextParticipantId: participantId === 'first' ? 'second' : null,
    participantPosition: participantId === 'first' ? 1 : 2, participantCount: 2,
    activities: [...(all ? [{ id: 'warmup', name: 'Uvod', status: 'Completed',
      feedbackVisible: true, submissionCount: 0, segments: [] }] : []),
    { id: 'activity', name: 'Present Perfect', status: 'InProgress', feedbackVisible: visible,
      submissionCount: 2, segments: [{
        id: 'segment', materialVersionId: 'material', title: 'Vježba', version: 2,
        startedAtUtc: date, endedAtUtc: null, eligibleTasks: 1, submittedTasks: 1,
        submissionCount: 2, correctTasks: 0,
        tasks: [{ id: 'task', version: 1, prompt: 'Odaberi izraz.', knowledgeComponents: ['Tenses'],
          possibleDifficulty: true, attempts: [{ id: 'attempt', number: 2, submittedAtUtc: date,
            original: wrong, effective: visible ? wrong : corrected, corrections: [correction] }] }],
      }] }],
  } }
}

function json(body: DiagnosticResponse) {
  return new Response(JSON.stringify(body), { status: 200, headers: { 'Content-Type': 'application/json' } })
}

function renderDiagnostic() {
  return render(<MemoryRouter initialEntries={['/board/sessions/session/participants/first/diagnostic?activity=activity']}>
    <Routes><Route path="/board/sessions/:lessonSessionId/participants/:participantId/diagnostic" element={<StudentDiagnosticPage />} /></Routes>
  </MemoryRouter>)
}

describe('Live Student Diagnostic', () => {
  it('keeps Deferred outcomes out of answers, metrics, correction and difficulty views', async () => {
    vi.mocked(fetch).mockImplementation(async () => json(response('first', false)))
    renderDiagnostic()
    await screen.findByRole('heading', { name: 'Petar Horvat' })
    fireEvent.click(screen.getByText('Odaberi izraz.'))
    expect(screen.getByText(/Povratna informacija čeka objavu/)).toBeInTheDocument()
    expect(screen.getByText('Izvorni odgovor')).toBeInTheDocument()
    expect(screen.getByText('Efektivni odgovor')).toBeInTheDocument()
    expect(screen.getByText('Ispravak unosa')).toBeInTheDocument()
    expect(screen.queryByText(/Netočno|Moguća poteškoća|0 \/ 1/)).not.toBeInTheDocument()
    expect(screen.queryByText('Točno')).not.toBeInTheDocument()
    expect(vi.mocked(fetch).mock.calls[0]?.[1]?.cache).toBe('no-store')
  })

  it('opens selected activity, paginates, refreshes and switches participant with GET-only requests', async () => {
    vi.mocked(fetch).mockImplementation(async input => {
      const url = String(input)
      return json(response(url.includes('/second/') ? 'second' : 'first', true, !url.includes('activityId=')))
    })
    renderDiagnostic()
    await screen.findByRole('heading', { name: 'Petar Horvat' })
    expect(screen.getByText('Moguća poteškoća — provjeriti')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: /Natrag na Ploču/ })).toHaveAttribute('href', '/board/sessions/session?activity=activity')
    fireEvent.click(screen.getByRole('button', { name: 'Sve aktivnosti ovog sata' }))
    expect(await screen.findByText('Nema predanih odgovora.')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Sljedeća stranica' }))
    expect(await screen.findByText('Stranica 2')).toBeInTheDocument()
    expect(vi.mocked(fetch).mock.calls.some(([url]) => String(url).includes('cursor=page-two'))).toBe(true)
    fireEvent.click(screen.getByRole('button', { name: 'Osvježi pregled' }))
    expect(await screen.findByText('Stranica 1')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('link', { name: /Sljedeći učenik/ }))
    expect(screen.queryByRole('heading', { name: 'Petar Horvat' })).not.toBeInTheDocument()
    expect(await screen.findByRole('heading', { name: 'Sara Kovač' })).toBeInTheDocument()
    await waitFor(() => expect(vi.mocked(fetch).mock.calls.every(([, init]) => !init?.method || init.method === 'GET')).toBe(true))
  })
})
