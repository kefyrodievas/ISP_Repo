
import { useEffect, useState } from 'react'
import { Link, useLocation, useParams } from 'react-router-dom'

const API_URL = '/api/orders'

function getOrderErrorMessage(status) {
  if (status === 401) return 'Prisijungimo laikas baigėsi. Prisijunkite iš naujo.'
  if (status === 403) return 'Šio veiksmo atlikti negalima.'
  if (status === 404) return 'Užsakymas nerastas arba jo peržiūrėti negalima.'
  if (status === 400) return 'Patikrinkite įvestus duomenis ir bandykite dar kartą.'
  return 'Nepavyko atlikti veiksmo. Bandykite dar kartą vėliau.'
}

async function getOrder(id, signal) {
  let response
  try {
    response = await fetch(`${API_URL}/${encodeURIComponent(id)}`, { signal })
  } catch (error) {
    if (error.name === 'AbortError') throw error
    throw new Error('Nepavyko atlikti veiksmo. Patikrinkite interneto ryšį ir bandykite dar kartą.', { cause: error })
  }
  if (!response.ok) {
    const error = new Error(getOrderErrorMessage(response.status))
    error.status = response.status
    throw error
  }
  if (!(response.headers.get('content-type') || '').includes('json')) return null
  try {
    return await response.json()
  } catch (error) {
    throw new Error('Nepavyko gauti užsakymo informacijos. Bandykite dar kartą.', { cause: error })
  }
}

function PaymentResultPage() {
  const { id } = useParams()
  const { state } = useLocation()
  const [result, setResult] = useState({ id: null, order: null, error: '' })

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
  const order = resultIsCurrent ? result.order : null
  const isLoading = !resultIsCurrent
  const error = resultIsCurrent ? result.error : ''

  if (isLoading) {
    return (
      <section className="payment-result-page">
        <div className="order-back-row"><Link to={`/orders/${id}`} className="secondary-button">Grįžti į užsakymą</Link></div>
        <div className="page-heading">
          <h1>Apmokėjimo rezultatas</h1>
          <p>Jūsų užsakymo apmokėjimo informacija.</p>
        </div>
        <p role="status">Kraunamas rezultatas...</p>
        <div className="order-back-row"><Link to={`/orders/${id}`} className="secondary-button">Grįžti į užsakymą</Link></div>
      </section>
    )
  }

  if (!order) {
    return (
      <section className="payment-result-page">
        <div className="order-back-row"><Link to={`/orders/${id}`} className="secondary-button">Grįžti į užsakymą</Link></div>
        <div className="page-heading">
          <h1>Apmokėjimo rezultatas</h1>
          <p>Jūsų užsakymo apmokėjimo informacija.</p>
        </div>

        <div className="payment-result">
          <h2>Užsakymas nerastas</h2>
          <p>{error || 'Pasirinktas užsakymas neegzistuoja.'}</p>
        </div>
        <div className="order-back-row"><Link to={`/orders/${id}`} className="secondary-button">Grįžti į užsakymą</Link></div>
      </section>
    )
  }

  if (order.status === 'Atšauktas') {
    return (
      <section className="payment-result-page">
        <div className="order-back-row"><Link to={`/orders/${id}`} className="secondary-button">Grįžti į užsakymą</Link></div>
        <div className="page-heading">
          <h1>Apmokėjimo rezultatas</h1>
          <p>Jūsų užsakymo apmokėjimo informacija.</p>
        </div>

        <div className="payment-result">
          <h2>Užsakymas atšauktas</h2>
          <p>Atšaukto užsakymo apmokėti negalima.</p>

        </div>
        <div className="order-back-row"><Link to={`/orders/${id}`} className="secondary-button">Grįžti į užsakymą</Link></div>
      </section>
    )
  }

  if (order.status !== 'Sumokėtas') {
    return (
      <section className="payment-result-page">
        <div className="order-back-row"><Link to={`/orders/${id}`} className="secondary-button">Grįžti į užsakymą</Link></div>
        <div className="page-heading">
          <h1>Apmokėjimo rezultatas</h1>
          <p>Jūsų užsakymo apmokėjimo informacija.</p>
        </div>

        <div className="payment-result">
          <h2>Apmokėjimas neužbaigtas</h2>
          <p>Užsakymo apmokėjimas nebuvo patvirtintas.</p>

        </div>
        <div className="order-back-row"><Link to={`/orders/${id}`} className="secondary-button">Grįžti į užsakymą</Link></div>
      </section>
    )
  }

  return (
    <section className="payment-result-page">
      <div className="order-back-row"><Link to={`/orders/${id}`} className="secondary-button">Grįžti į užsakymą</Link></div>
      <div className="page-heading">
        <h1>Apmokėjimo rezultatas</h1>
        <p>Jūsų užsakymo apmokėjimo informacija.</p>
      </div>

      <div className="payment-result payment-result-success">
        <div className="payment-result-icon">✓</div>

        <h2>Apmokėjimas sėkmingas!</h2>

        <p>
          Užsakymas sėkmingai apmokėtas.
          Dėkojame, kad apsiperkate PCBuilder!
        </p>

        <p>
          <strong>Siuntos kodas:</strong> {order.shipmentCode || 'Nesukurta'}
        </p>

        {state?.shipmentWarning && (
          <p role="alert" className="catalog-error">{state.shipmentWarning}</p>
        )}

      </div>
      <div className="order-back-row"><Link to={`/orders/${id}`} className="secondary-button">Grįžti į užsakymą</Link></div>
    </section>
  )
}

export default PaymentResultPage
