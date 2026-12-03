import { useEffect, useState } from 'react'
import { getOrder } from '../data/ordersApi'

export function useOrder(id) {
  const [result, setResult] = useState({
    id: null,
    order: null,
    error: '',
  })

  useEffect(() => {
    const controller = new AbortController()
    getOrder(id, controller.signal)
      .then((order) => setResult({ id, order, error: '' }))
      .catch((requestError) => {
        if (requestError.name !== 'AbortError') {
          setResult({ id, order: null, error: requestError.message })
        }
      })

    return () => controller.abort()
  }, [id])

  const resultIsCurrent = result.id === id
  return {
    order: resultIsCurrent ? result.order : null,
    isLoading: !resultIsCurrent,
    error: resultIsCurrent ? result.error : '',
  }
}
