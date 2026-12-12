import { useEffect, useState } from 'react'
import { Link, useParams, useNavigate } from 'react-router-dom'
import { formatEuro } from '../../Services/Utilities/Shared/format'
import { cancelOrder, getOrder } from '../../Services/Api/Orders/ordersApi'
import { formatOrderDate } from '../../Services/Utilities/Orders/orderFormat'

// Pirkėjas -> Atšaukimo patvirtinimo langas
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
      // Atšaukimo patvirtinimo langas -> Užsakymų valdyklis (POST atšaukti užsakymą)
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
