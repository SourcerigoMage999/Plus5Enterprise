import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router'
import { describe, expect, it, vi } from 'vitest'
import { LessonClosurePage, LessonClosureRecordPage } from '../src/board/LessonClosurePage.tsx'
import type { LessonClosurePreview, LessonClosureRecord } from '../src/board/lessonClosureApi.ts'

const preview: LessonClosurePreview = {
  revision: 6, versionNumber: 1, goal: 'Primijeniti pravila.', plannedTargetMinutes: 45,
  activities: [{ id: 'check', name: 'Provjera', plannedOrder: 0, plannedMinutes: 45, runtimeOrder: 0,
    status: 'Partial', statusReason: 'Nastaviti poslije' }],
  unresolvedActivities: 0, unpublishedDeferredCandidates: 1, candidateCount: 2, page: 1, hasNext: false,
  candidates: [{ attemptId: 'approved', participantName: 'Lana', activityName: 'Provjera', materialTitle: 'Vježba',
    materialVersionNumber: 2, taskVersionNumber: 3, taskPrompt: 'Dovrši rečenicu.', eligibility: 'Eligible', effectiveScore: 1 },
  { attemptId: 'deferred', participantName: 'Iva', activityName: 'Provjera', materialTitle: 'Vježba',
    materialVersionNumber: 2, taskVersionNumber: 3, taskPrompt: 'Odaberi odgovor.', eligibility: 'DeferredPending', effectiveScore: 0 }],
}

const record: LessonClosureRecord = {
  revision: 7, status: 'Completed', goalOutcome: 'PartiallyAchieved', completedAtUtc: '2026-12-13T10:00:00Z',
  voidedAtUtc: null, voidReason: null, closureSummary: 'Ponoviti uvod.', observedDifficulties: null,
  followUpText: null, homeworkSuggestionText: 'Vježba A', page: 1, hasNext: false, evidenceManifest: [],
}

const board = '/board/sessions/session-105'
function reply(value: unknown, status = 200) {
  return new Response(JSON.stringify(value), { status, headers: { 'Content-Type': 'application/json' } })
}

function renderWorkspace(path: string) {
  return render(<MemoryRouter initialEntries={[`${board}/${path}`]}><Routes>
    <Route path="/board/sessions/:lessonSessionId/closure" element={<LessonClosurePage />} />
    <Route path="/board/sessions/:lessonSessionId/closure-record" element={<LessonClosureRecordPage />} />
    <Route path="/history/:lessonSessionId" element={<h1>Detalj održanog sata</h1>} />
  </Routes></MemoryRouter>)
}

describe('Lesson closure', () => {
  it('requires explicit dispositions and safely retries the same confirmed intent', async () => {
    let attempts = 0
    vi.mocked(fetch).mockImplementation(async input => {
      const path = String(input)
      if (path.endsWith('/auth/csrf')) return reply({ token: 'csrf' })
      if (path.endsWith('/complete')) return ++attempts === 1
        ? reply({ code: 'lesson_closure_busy' }, 503) : reply({ revision: 7 })
      if (path.includes('/closure-record')) return reply(record)
      return reply(preview)
    })
    renderWorkspace('closure')
    await screen.findByText(/Povratna informacija čeka objavu/)
    expect(screen.queryByText(/Efektivni rezultat 0/)).not.toBeInTheDocument()
    const include = screen.getByRole('checkbox', { name: 'Uključi u Evidence' })
    expect(include).not.toBeChecked()
    expect(screen.getByRole('button', { name: 'Spremi i završi' })).toBeDisabled()
    fireEvent.change(screen.getByLabelText('Status cilja'), { target: { value: 'PartiallyAchieved' } })
    fireEvent.click(include)
    fireEvent.click(screen.getByLabelText(/Potvrđujem izostavljanje/))
    fireEvent.click(screen.getByLabelText(/Potvrđujem pregled aktivnosti/))
    fireEvent.click(screen.getByRole('button', { name: 'Spremi i završi' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Ponovite zahtjev')
    fireEvent.click(screen.getByRole('button', { name: 'Spremi i završi' }))
    await screen.findByRole('heading', { name: 'Detalj održanog sata' })
    const requests = vi.mocked(fetch).mock.calls.filter(([url]) => String(url).endsWith('/complete'))
    expect(requests).toHaveLength(2)
    expect(requests[0]?.[1]?.body).toBe(requests[1]?.[1]?.body)
    expect(new Headers(requests[0]?.[1]?.headers).get('X-CSRF-TOKEN')).toBe('csrf')
    expect(JSON.parse(String(requests[0]?.[1]?.body))).toMatchObject({
      confirmed: true, excludeUnselected: true, expectedRevision: 6,
      evidenceChoices: [{ attemptId: 'approved', disposition: 'IncludeAsEvidence', assistanceLevel: 'NotObserved' }],
    })
  })

  it('requires both void confirmations and continues showing the original completed record', async () => {
    let voided = false
    vi.mocked(fetch).mockImplementation(async input => {
      const path = String(input)
      if (path.endsWith('/auth/csrf')) return reply({ token: 'csrf' })
      if (path.endsWith('/void')) { voided = true; return reply({ revision: 8 }) }
      return reply(voided ? { ...record, status: 'Voided', revision: 8,
        voidedAtUtc: '2026-12-13T11:00:00Z', voidReason: 'Provjera završetka sata.' } : record)
    })
    renderWorkspace('closure-record')
    await screen.findByRole('heading', { name: 'Završen sat' })
    fireEvent.change(screen.getByLabelText('Razlog poništavanja'), { target: { value: 'Provjera završetka sata.' } })
    fireEvent.click(screen.getByLabelText('Potvrđujem poništavanje sata.'))
    expect(screen.getByRole('button', { name: 'Poništi sat' })).toBeDisabled()
    fireEvent.click(screen.getByLabelText('Potvrđujem invalidaciju Evidencea ovog sata.'))
    fireEvent.click(screen.getByRole('button', { name: 'Poništi sat' }))
    await screen.findByRole('heading', { name: 'Poništen sat' })
    await waitFor(() => expect(screen.getByText('Ponoviti uvod.')).toBeInTheDocument())
    expect(screen.queryByRole('button', { name: 'Poništi sat' })).not.toBeInTheDocument()
  })
})
