import { useCallback, useState } from 'react'
import { getHistoryOptions, type HistoryOptionKind } from './lessonHistoryApi.ts'
import { useHistoryRead } from './useHistoryRead.ts'

export function HistoryOptionPicker({ kind, label, value, change, loadOptions = getHistoryOptions }: {
  readonly loadOptions?: typeof getHistoryOptions
  readonly kind: HistoryOptionKind
  readonly label: string
  readonly value: string
  readonly change: (id: string) => void
}) {
  const [input, setInput] = useState('')
  const [search, setSearch] = useState('')
  const options = useHistoryRead(useCallback((signal) => loadOptions(kind, search, '', signal), [loadOptions, kind, search]))
  const selected = useHistoryRead(useCallback((signal) => value ? loadOptions(kind, '', value, signal)
    : Promise.resolve([]), [loadOptions, kind, value]))

  return <div className="history-picker">
    <div><label>{`Pretraži · ${label}`}<input type="search" value={input} maxLength={120}
      onChange={event => setInput(event.target.value)} onKeyDown={event => {
        if (event.key === 'Enter') { event.preventDefault(); setSearch(input.trim()) }
      }} /></label><button type="button" onClick={() => setSearch(input.trim())}>Traži</button></div>
    <label>{label}<select value={value} onChange={event => change(event.target.value)}>
      <option value="">Sve</option>
      {value && !options.data?.some(item => item.id === value) && <option value={value}>
        {selected.data?.[0]?.label ?? 'Odabrano'}
      </option>}
      {options.data?.map(item => <option value={item.id} key={item.id}>{item.label}</option>)}
    </select></label>
    {options.isPending && <small role="status">Učitavanje mogućnosti…</small>}
    {options.isError && <button type="button" onClick={() => void options.refetch()}>Ponovi učitavanje mogućnosti</button>}
    {options.data?.length === 0 && <small>Nema podudarnih mogućnosti.</small>}
  </div>
}
