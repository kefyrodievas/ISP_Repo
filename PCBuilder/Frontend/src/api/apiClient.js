import { useEffect, useState } from 'react'

const UNREACHABLE = 'Nepavyko pasiekti serverio. Patikrinkite, ar jis veikia, ir bandykite dar kartą.'

export async function apiRequest(url, options = {}) {
  let response

  try {
    response = await fetch(url, {
      ...options,
      headers: options.body ? { 'Content-Type': 'application/json' } : undefined,
    })
  } catch (error) {
    if (error.name === 'AbortError') throw error
    throw new Error(UNREACHABLE, { cause: error })
  }

  const data = await response.json().catch(() => null)

  if (!response.ok || data === null) {
    const error = new Error(data?.pranesimas ?? UNREACHABLE)
    error.status = response.status
    throw error
  }

  return data
}

export function apiPost(url, body) {
  return apiRequest(url, { method: 'POST', body: JSON.stringify(body) })
}

export function useApi(url) {
  const [version, setVersion] = useState(0)
  const [result, setResult] = useState({ key: null, data: null, error: null })
  const key = `${version} ${url}`

  useEffect(() => {
    const controller = new AbortController()

    apiRequest(url, { signal: controller.signal })
      .then((data) => setResult({ key, data, error: null }))
      .catch((error) => {
        if (!controller.signal.aborted) {
          setResult({ key, data: null, error })
        }
      })

    return () => controller.abort()
  }, [url, key])

  return {
    data: result.data,
    error: result.error,
    loading: result.key !== key,
    reload: () => setVersion((current) => current + 1),
  }
}
