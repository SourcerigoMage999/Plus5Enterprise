import { useCallback, useState } from 'react'
import { LessonDiagnosticActivity } from '../board/StudentDiagnosticPage.tsx'
import { getStudentDiagnostic } from '../board/studentDiagnosticApi.ts'
import { useHistoryRead } from './useHistoryRead.ts'

export function HistoricalAttemptPanel({ sessionId, participantId, activityId }: {
  sessionId: string; participantId: string; activityId: string | null
}) {
  const [cursors, setCursors] = useState<(string | null)[]>([null])
  const cursor = cursors.at(-1) ?? null
  const request = useHistoryRead(useCallback(signal => getStudentDiagnostic(sessionId, participantId, activityId, cursor, signal),
    [sessionId, participantId, activityId, cursor]))
  const page = request.data?.page
  return <section className="history-panel history-detail-attempts" aria-label="Povijest pokušaja odabranog sudionika">
    <h2>Povijest pokušaja{page ? ` · ${page.participantName}` : ''}</h2>
    {request.isPending && <p role="status">Učitavanje pokušaja…</p>}
    {request.isError && <p role="alert">Pokušaji nisu dostupni. <button type="button" onClick={request.refetch}>Pokušaj ponovno</button></p>}
    {page && <>
      {page.activities.every(activity => activity.submissionCount === 0) && <p>Nema predanih pokušaja u ovom opsegu.</p>}
      {page.activities.filter(activity => activity.submissionCount > 0)
        .map(activity => <LessonDiagnosticActivity key={activity.id} page={page} activity={activity} />)}
      {(cursors.length > 1 || request.data?.nextCursor) && <nav aria-label="Stranice povijesnih pokušaja">
        <button type="button" disabled={cursors.length === 1} onClick={() => setCursors(items => items.slice(0, -1))}>Prethodna stranica</button>
        <button type="button" disabled={!request.data?.nextCursor} onClick={() => {
          const next = request.data?.nextCursor
          if (next) setCursors(items => [...items, next])
        }}>Sljedeća stranica</button>
      </nav>}
    </>}
  </section>
}
