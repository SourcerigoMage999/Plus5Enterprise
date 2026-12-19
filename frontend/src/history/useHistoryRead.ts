import { useEffect, useState } from 'react'

export function useHistoryRead<T>(load: (signal: AbortSignal) => Promise<T>, keepPrevious = false) {
  const [revision, setRevision] = useState(0)
  const [result, setResult] = useState<{ load: typeof load; revision: number; data?: T; error?: unknown }>()

  useEffect(() => {
    const controller = new AbortController()
    void load(controller.signal).then(data => {
      if (!controller.signal.aborted) setResult({ load, revision, data })
    }).catch((error: unknown) => {
      if (!controller.signal.aborted) setResult({ load, revision, error })
    })
    return () => controller.abort()
  }, [load, revision])

  const current = result?.load === load && result.revision === revision ? result : undefined
  return { data: current?.data ?? (!current && keepPrevious ? result?.data : undefined), error: current?.error, isPending: !current,
    isError: current?.error !== undefined, refetch: () => setRevision(value => value + 1) }
}
