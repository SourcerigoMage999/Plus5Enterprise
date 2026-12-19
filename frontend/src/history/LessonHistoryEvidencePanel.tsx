import type { HistoricalTopic, HistoryDetailScope, LessonHistoryDetail } from './lessonHistoryDetailApi.ts'
import { historyDate } from './historyDate.ts'

const validity = { Valid: 'Valjan', Invalidated: 'Invalidiran', Unavailable: 'Stanje nije dostupno', NotApplicable: '—' }
const eventName = { Observation: 'Opažanje pri završetku', Correction: 'Ispravak', Invalidation: 'Invalidacija' }

export function HistoryEvidencePanel({ detail, change }: {
  detail: LessonHistoryDetail; change: (values: Partial<HistoryDetailScope>) => void
}) {
  const { manifest, topics, evidenceHistory, scope, timeZoneId } = detail
  return <>
    <section className="history-panel">
      <h2>Evidence i odluka pri završetku</h2>
      {manifest.items.length === 0 && <p>Nema kandidata na ovoj stranici.</p>}
      <ul className="history-manifest">{manifest.items.map(item => <li key={item.attemptId}>
        <strong>{item.participantName} · {item.activityName}</strong>
        <p>{item.taskPrompt} · v{item.taskVersionNumber}</p>
        <small>{item.materialTitle} · v{item.materialVersionNumber} · segment {shortId(item.usageId)}</small>
        <p>{item.disposition === 'Included' ? `Uključen pri završetku · ${validity[item.currentValidity]}` : 'Izostavljen pri završetku'}</p>
        {item.feedbackVisible && item.exclusionReason && <p>{item.exclusionReason}</p>}
        {!item.feedbackVisible && <p>Povratna informacija čeka objavu</p>}
        {item.evidenceRootId && <button type="button" aria-pressed={scope.evidenceAttemptId === item.attemptId}
          onClick={() => change({ evidenceAttemptId: item.attemptId, evidencePage: 1 })}>Povijest Evidencea</button>}
      </li>)}</ul>
      <HistoryPager label="Stranice manifesta" page={scope.manifestPage} next={manifest.hasNext}
        change={manifestPage => change({ manifestPage, evidenceAttemptId: null, evidencePage: 1 })} />
      {evidenceHistory && <section className="history-evidence-events" aria-label="Povijest odabranog Evidencea">
        <h3>Povijest Evidencea</h3>
        <button type="button" onClick={() => change({ evidenceAttemptId: null, evidencePage: 1 })}>Zatvori povijest Evidencea</button>
        <ol>{evidenceHistory.items.map(item => <li key={item.id}>
          <strong>{eventName[item.kind]}</strong><p>Zabilježeno {historyDate(item.recordedAtUtc, timeZoneId)}</p>
          <small>{shortId(item.id)}{item.predecessorId ? ` · prethodni ${shortId(item.predecessorId)}` : ''}</small>
          {item.reasonCode && <p>{item.reasonCode === 'LESSON_VOIDED' ? 'Poništen sat' : item.reasonCode}</p>}
          {item.score !== null && <p>Zabilježeni rezultat {new Intl.NumberFormat('hr-HR').format(item.score)}</p>}
          <TopicList topics={item.targets} />
        </li>)}</ol>
        <HistoryPager label="Stranice Evidence događaja" page={scope.evidencePage} next={evidenceHistory.hasNext}
          change={evidencePage => change({ evidencePage })} />
      </section>}
    </section>
    <section className="history-panel">
      <h2>Komponente znanja</h2>
      {topics.items.length === 0 ? <p>Nema zabilježenih komponenti na ovoj stranici.</p> : <TopicList topics={topics.items} />}
      <HistoryPager label="Stranice komponenti znanja" page={scope.topicPage} next={topics.hasNext} change={topicPage => change({ topicPage })} />
      <dl className="history-knowledge-availability"><div><dt>Mastery prije sata</dt><dd>Nije dostupno</dd></div>
        <div><dt>Mastery nakon sata</dt><dd>Nije dostupno</dd></div></dl>
    </section>
  </>
}

function TopicList({ topics }: { topics: HistoricalTopic[] }) {
  return <ul>{topics.map(item => <li key={item.id}>{item.name} · {item.modelCode} / {item.modelVersion}</li>)}</ul>
}

export function HistoryPager({ label, page, next, change }: { label: string; page: number; next: boolean; change: (page: number) => void }) {
  if (page === 1 && !next) return null
  return <nav className="history-detail-pager" aria-label={label}>
    <button type="button" disabled={page === 1} onClick={() => change(page - 1)}>Prethodna stranica</button>
    <span>Stranica {page}</span>
    <button type="button" disabled={!next} onClick={() => change(page + 1)}>Sljedeća stranica</button>
  </nav>
}

function shortId(value: string) { return value.slice(0, 8) }
