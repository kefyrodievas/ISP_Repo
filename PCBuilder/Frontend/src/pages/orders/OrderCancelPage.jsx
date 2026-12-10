import { useEffect, useState } from 'react'
import { Link, useParams, useNavigate } from 'react-router-dom'
import { formatEuro } from '../../utils/formatCurrency'

const API_URL = '/api/orders'

function getUserErrorMessage(path, status) {
  if (status === 401) return 'Prisijungimo laikas baigėsi. Prisijunkite iš naujo.'
  if (status === 403) return 'Šio veiksmo atlikti negalima.'
  if (path.endsWith('/cancel')) {
    return 'Užsakymo atšaukti nepavyko. Bandykite dar kartą vėliau.'
  }
  if (status === 404) return 'Užsakymas nerastas arba jo peržiūrėti negalima.'
  if (status === 400) return 'Patikrinkite įvestus duomenis ir bandykite dar kartą.'
  return 'Nepavyko atlikti veiksmo. Bandykite dar kartą vėliau.'
}

async function request(path, options = {}) {
  let response
  try {
    response = await fetch(`${API_URL}${path}`, options)
  } catch (error) {
    if (error.name === 'AbortError') throw error
    throw new Error('Nepavyko atlikti veiksmo. Patikrinkite interneto ryšį ir bandykite dar kartą.', { cause: error })
  }
  if (!response.ok) {
    const error = new Error(getUserErrorMessage(path, response.status))
    error.status = response.status
    throw error
  }
  if ((response.headers.get('content-type') || '').includes('json')) {
    try {
      return await response.json()
    } catch (error) {
      throw new Error('Nepavyko gauti užsakymo informacijos. Bandykite dar kartą.', { cause: error })
    }
  }
  return null
}

function getOrder(id, signal) {
  return request(`/${encodeURIComponent(id)}`, { signal })
}

function cancelOrder(id) {
  return request(`/${encodeURIComponent(id)}/cancel`, { method: 'POST' })
}

function formatOrderDate(value) {
  if (!value) return ''
  const date = new Date(value)
  return Number.isNaN(date.getTime())
    ? value
    : new Intl.DateTimeFormat('lt-LT', {
      dateStyle: 'medium',
      timeStyle: 'short',
    }).format(date)
}

function OrderCancelPage() {
  const { id } = useParams()
  const [orderResult, setOrderResult] = useState({ id: null, order: null, error: '' })
  const navigate = useNavigate()
  const [isCancelling, setIsCancelling] = useState(false)
  const [error, setError] = useState('')

  useEffect(() => {
    const controller = new AbortController()
    getOrder(id, controller.signal)
      .then((order) => setOrderResult({ id, order, error: '' }))
      .catch((requestError) => {
        if (requestError.name !== 'AbortError') {
          setOrderResult({ id, order: null, error: requestError.message })
        }
      })
    return () => controller.abort()
  }, [id])

  const resultIsCurrent = orderResult.id === id
  const order = resultIsCurrent ? orderResult.order : null
  const isLoading = !resultIsCurrent
  const loadError = resultIsCurrent ? orderResult.error : ''
  const canCancel =
    (order?.status === 'Nesumokėtas' || order?.status === 'Sumokėtas') &&
    !order?.deliveryDate

  async function HandleCancel() {
    setError('')
    setIsCancelling(true)
    try {
      await cancelOrder(id)
      navigate(`/orders/${id}`)
    } catch (requestError) {
      setError(requestError.message)
    } finally {
      setIsCancelling(false)
    }
  }

  return (
    <section className="order-cancel-page">
      <div className="page-heading">
        <h1>Užsakymo atšaukimas</h1>
        <p>Patvirtinkite, ar tikrai norite atšaukti užsakymą.</p>
      </div>

      {isLoading ? (
        <><p role="status">Kraunamas užsakymas...</p><div className="order-cancel-actions"><Link to={`/orders/${id}`} className="secondary-button">Grįžti į užsakymą</Link></div></>
      ) : order ? (
        <div className="order-cancel-confirmation">
          <h2>Ar tikrai norite atšaukti užsakymą?</h2>

          <p>
            <strong>Sukūrimo data:</strong> {formatOrderDate(order.creationDate)}
          </p>

          <p>
            <strong>Suma:</strong> {formatEuro(order.productSum - order.discount)}
          </p>

          <p>
            <strong>Siuntos kodas:</strong> {order.shipmentCode || 'Nesukurta'}
          </p>

          <p>
            Atšaukus užsakymą, jo būsena bus pakeista į „Atšauktas“.
          </p>
          {(error || loadError) && (
            <p role="alert" className="catalog-error">{error || loadError}</p>
          )}

          {canCancel ? (
            <div className="order-cancel-actions">
              <Link to={`/orders/${id}`} className="secondary-button">Grįžti į užsakymą</Link>
              <button
                type="button"
                className="danger-button"
                onClick={HandleCancel}
                disabled={isCancelling}
              >
                {isCancelling ? 'Atšaukiama...' : 'Atšaukti užsakymą'}
              </button>
            </div>
          ) : (
            <><p>Šio užsakymo atšaukti nebegalima.</p><div className="order-cancel-actions"><Link to={`/orders/${id}`} className="secondary-button">Grįžti į užsakymą</Link></div></>
          )}
        </div>
      ) : (
        <div className="order-cancel-confirmation">
          <h2>Užsakymas nerastas</h2>
          <p>{loadError || 'Pasirinktas užsakymas neegzistuoja.'}</p>
          <div className="order-cancel-actions"><Link to={`/orders/${id}`} className="secondary-button">Grįžti į užsakymą</Link></div>
        </div>
      )}
    </section>
  )
}

export default OrderCancelPage
