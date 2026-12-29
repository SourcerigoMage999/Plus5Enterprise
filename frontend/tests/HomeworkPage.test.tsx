import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router'
import { describe, expect, it, vi } from 'vitest'
import { HomeworkPage } from '../src/homework/HomeworkPage.tsx'

const row = { id: 'one', title: 'Glagoli', context: 'Engleski B1', status: 'Active', assigned: '2026-03-28T23:00:00Z',
  due: '2026-03-29T01:15:00Z', total: 6, submitted: 3, waiting: 1, overdue: true, late: 1, linked: true, voided: true }
const overview = { rows: [row], assignments: 1, submitted: 3, waiting: 1, missing: 3, overdue: 1, upcoming: 0, nextCursor: null }

function show(path = '/homework') {
  render(<MemoryRouter initialEntries={[path]}><HomeworkPage /></MemoryRouter>)
}

describe('Homework overview', () => {
  it('shows independent late, missing, review and historical source facts in Zagreb', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => Response.json(overview)))
    show()
    expect(await screen.findByText('Glagoli')).toBeInTheDocument()
    expect(screen.getByText('3 / 6')).toBeInTheDocument()
    expect(screen.getByText('03:15')).toBeInTheDocument()
    expect(screen.getByText('Za pregled · 1')).toBeInTheDocument()
    expect(screen.getByText('Sa zakašnjenjem · 1')).toBeInTheDocument()
    expect(screen.getByText('Izvorni sat poništen')).toBeInTheDocument()
    expect(screen.queryByText('0%')).not.toBeInTheDocument()
  })

  it('removes only student context and resets the cursor on queue changes', async () => {
    const calls: string[] = []
    vi.stubGlobal('fetch', vi.fn(async (url: string) => {
      calls.push(String(url))
      return Response.json({ ...overview, nextCursor: 'marker' })
    }))
    show('/homework?studentId=abc&due=Past')
    await screen.findByText('Glagoli')
    expect(calls[0]).toContain('studentId=abc')
    fireEvent.click(screen.getByText('Ukloni filtar učenika'))
    fireEvent.click(await screen.findByText('Sljedeća'))
    await waitFor(() => expect(calls.at(-1)).toContain('cursor=marker'))
    fireEvent.click(screen.getByRole('button', { name: 'Kasne' }))
    await waitFor(() => expect(calls.at(-1)).toContain('tab=Overdue'))
    expect(calls.at(-1)).toContain('due=Past')
    expect(calls.at(-1)).not.toMatch(/studentId|cursor/)
  })

  it('recovers from errors to an empty account without simulated actions', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValueOnce(Response.json({}, { status: 503 }))
      .mockResolvedValueOnce(Response.json({ ...overview, assignments: 0, rows: [] })))
    show()
    fireEvent.click(await screen.findByText('Pokušaj ponovno'))
    expect(await screen.findByText('Još nema domaćih zadaća.')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: /Nova domaća/ })).not.toBeInTheDocument()
  })
})
