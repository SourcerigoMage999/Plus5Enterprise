import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { HomeworkEditorPage } from '../src/homework/HomeworkEditorPage.tsx'
import { possibleInstants, type Command } from '../src/homework/editorApi.ts'

afterEach(() => vi.unstubAllGlobals())

describe('Homework editor', () => {
  it('distinguishes gaps and repeated minutes in Zagreb', () => {
    expect(possibleInstants('2026-03-29T02:10')).toHaveLength(0)
    expect(possibleInstants('2026-10-25T02:10').map(i => i.utc)).toEqual([
      '2026-10-25T00:10:00.000Z', '2026-10-25T01:10:00.000Z',
    ])
  })

  it('requires explicit confirmation and preserves the same command after a lost response', async () => {
    const commands: Command[] = []
    const choices = [{ id: 'student', label: 'Ana Primjer' }]
    vi.stubGlobal('scrollTo', vi.fn())
    vi.stubGlobal('fetch', vi.fn(async (url: string, init?: RequestInit) => {
      if (url.endsWith('/csrf')) return Response.json({ token: 'csrf' })
      if (url.endsWith('/options')) return Response.json({ choices, content: [] })
      const command = JSON.parse(String(init?.body)) as Command
      commands.push(command)
      if (url.endsWith('/preview')) return Response.json({
        draft: command.draft, revision: 0, students: choices, content: [], confirmationToken: 'server',
      })
      throw new TypeError('offline')
    }))
    render(<MemoryRouter><HomeworkEditorPage /></MemoryRouter>)
    fireEvent.click(await screen.findByRole('button', { name: 'Ana Primjer' }))
    fireEvent.change(screen.getByLabelText('Naziv domaće zadaće'), { target: { value: 'Diktat' } })
    fireEvent.change(screen.getByLabelText('Upute za učenika'), { target: { value: 'Pročitaj tekst.' } })
    fireEvent.click(screen.getByText('Pregledaj i dodijeli'))
    fireEvent.click(await screen.findByText('Potvrdi dodjelu'))
    fireEvent.click(await screen.findByText('Ponovi isti zahtjev'))
    await waitFor(() => expect(commands).toHaveLength(3))
    expect(commands[0].draft?.recipients).toEqual(['student'])
    expect(commands[1]).toEqual({ ...commands[0], confirmationToken: 'server' })
    expect(commands[2]).toEqual(commands[1])
  })
})
