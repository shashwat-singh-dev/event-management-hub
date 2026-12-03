import { useCallback, useEffect, useRef, useState } from 'react'

/**
 * Loads data when a page opens or when its parameters change.
 *
 *   const { data, error, loading, reload } = useApi(eventService.get, { id })
 *
 * The fetcher receives the params object and must return a promise.
 * Pass { enabled: false } as the third argument to skip loading for now.
 * `loading` is true whenever the data on screen does not match the current params,
 * so pages usually show a spinner only when `loading && !data`.
 */
export function useApi(fetcher, params = {}, { enabled = true } = {}) {
  const [result, setResult] = useState({ key: null, data: null, error: null })
  const [reloads, setReloads] = useState(0)

  const fetcherRef = useRef(fetcher)
  const paramsRef = useRef(params)
  useEffect(() => {
    fetcherRef.current = fetcher
    paramsRef.current = params
  })

  const key = enabled ? `${JSON.stringify(params)}#${reloads}` : null

  useEffect(() => {
    if (key === null) return undefined

    let cancelled = false
    fetcherRef
      .current(paramsRef.current)
      .then((data) => {
        if (!cancelled) setResult({ key, data, error: null })
      })
      .catch((error) => {
        if (!cancelled) setResult({ key, data: null, error })
      })

    return () => {
      cancelled = true
    }
  }, [key])

  const reload = useCallback(() => setReloads((count) => count + 1), [])

  return {
    data: key === null ? null : result.data,
    error: key === null ? null : result.error,
    loading: key !== null && result.key !== key,
    reload,
  }
}
