export interface HistoryListState {
  readonly search?: string
  readonly previousCursors?: readonly string[]
}

export interface HistoryReturnState {
  readonly historyReturn: string
  readonly listState: HistoryListState | null
}

export function lessonHistoryDetailPath(sessionId: string) {
  return `/history/${encodeURIComponent(sessionId)}`
}

export function historyReturnState(value: unknown): HistoryReturnState | null {
  if (!value || typeof value !== 'object' || !('historyReturn' in value) || typeof value.historyReturn !== 'string'
    || !/^\/history(\?|$)/.test(value.historyReturn)) return null
  return value as HistoryReturnState
}
