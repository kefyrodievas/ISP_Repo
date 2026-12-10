
import { useEffect, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { formatEuro } from '../../utils/formatCurrency'

const API_URL = '/api/orders'

function getUserErrorMessage(path, status, method) {
  if (status === 401) return 'Prisijungimo laikas baigėsi. Prisijunkite iš naujo.'
  if (status === 403) return 'Šio veiksmo atlikti negalima.'
  if (path.endsWith('/payment')) {
    if (status === 404) return 'Užsakymas nerastas arba jo apmokėti negalima.'
    if (status === 400) return 'Netinkami apmokėjimo duomenys. Patikrinkite įvestą informaciją.'
    return status === 409
      ? 'Šio užsakymo apmokėti nebegalima.'
      : 'Apmokėjimo atlikti nepavyko. Patikrinkite duomenis ir bandykite dar kartą.'
  }
  if (status === 404) return 'Užsakymas nerastas arba jo peržiūrėti negalima.'
  if (status === 400) return 'Patikrinkite įvestus duomenis ir bandykite dar kartą.'
  if (method === 'POST') return 'Nepavyko atlikti veiksmo. Bandykite dar kartą vėliau.'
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
    const error = new Error(getUserErrorMessage(path, response.status, options.method))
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

function processPayment(id, paymentDetails) {
  return request(`/${encodeURIComponent(id)}/payment`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(paymentDetails),
  })
}

function PaymentPage() {
  const navigate = useNavigate()
  const { id } = useParams()
  const [paymentError, setPaymentError] = useState('')
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [orderResult, setOrderResult] = useState({ id: null, order: null, error: '' })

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

  const canPay = order && order.status === 'Nesumokėtas'

  async function HandleSubmit(event) {
    event.preventDefault()
    setPaymentError('')
    if (!event.currentTarget.checkValidity()) {
      setPaymentError('Patikrinkite, ar užpildėte privalomus laukus ir teisingai nurodėte pašto kodą.')
      return
    }
    setIsSubmitting(true)

    const formData = new FormData(event.currentTarget)

    const paymentDetails = {
      country: formData.get('country'),
      city: formData.get('city'),
      street: formData.get('street'),
      houseNumber: formData.get('houseNumber'),
      apartmentNumber: formData.get('apartmentNumber'),
      postalCode: formData.get('postalCode'),
      bank: formData.get('bank'),
    }

    try {
      const result = await processPayment(id, paymentDetails)

      if (!result || result.paymentApproved !== true || result.success !== true) {
        setPaymentError('Mokėjimas nebuvo patvirtintas. Patikrinkite mokėjimo duomenis ir bandykite dar kartą.')
        return
      }

      navigate(`/orders/${id}/payment/result`, {
        state: {
          shipmentWarning: result.shipmentCreated
            ? ''
            : 'Apmokėjimas sėkmingas, tačiau nepavyko paruošti užsakymo pristatymui. Susisiekite su klientų aptarnavimu.',
        },
      })
    } catch (error) {
      setPaymentError(
        error instanceof Error
          ? error.message
          : 'Apmokėjimo atlikti nepavyko. Bandykite dar kartą.'
      )
    } finally {
      setIsSubmitting(false)
    }
  }

  if (isLoading) {
    return (
      <section className="payment-page">
        <div className="order-back-row"><Link to={`/orders/${id}`} className="secondary-button">Grįžti į užsakymą</Link></div>
        <div className="page-heading">
          <h1>Užsakymo apmokėjimas</h1>
        </div>
        <p role="status">Kraunamas užsakymas...</p>
        <div className="order-back-row"><Link to={`/orders/${id}`} className="secondary-button">Grįžti į užsakymą</Link></div>
      </section>
    )
  }

  if (!order) {
    return (
      <section className="payment-page">
        <div className="order-back-row"><Link to={`/orders/${id}`} className="secondary-button">Grįžti į užsakymą</Link></div>
        <div className="page-heading">
          <h1>Užsakymo apmokėjimas</h1>
        </div>
        <div className="payment-order-summary">
          <p>{loadError || 'Nepavyko rasti užsakymo. Bandykite dar kartą.'}</p>
        </div>
        <div className="order-back-row"><Link to={`/orders/${id}`} className="secondary-button">Grįžti į užsakymą</Link></div>
      </section>
    )
  }

  if (!canPay) {
    return (
      <section className="payment-page">
        <div className="order-back-row"><Link to={`/orders/${id}`} className="secondary-button">Grįžti į užsakymą</Link></div>
        <div className="page-heading">
          <h1>Užsakymo apmokėjimas</h1>
        </div>
        <div className="payment-order-summary">
          <p>Šio užsakymo apmokėti nebegalima.</p>
          <p>Užsakymo būsena: {order.status}</p>
        </div>
        <div className="order-back-row"><Link to={`/orders/${id}`} className="secondary-button">Grįžti į užsakymą</Link></div>
      </section>
    )
  }

  const total = order.productSum
  const discount = order.discount
  const payableAmount = total - discount

  return (
    <section className="payment-page">
      <div className="order-back-row"><Link to={`/orders/${id}`} className="secondary-button">Grįžti į užsakymą</Link></div>
      <div className="page-heading">
        <h1>Užsakymo apmokėjimas</h1>
        <p>Įveskite pristatymo adresą ir pasirinkite banką.</p>
      </div>

      <form className="payment-form" onSubmit={HandleSubmit} noValidate>
        {paymentError && (
          <p role="alert" className="catalog-error">
            {paymentError}
          </p>
        )}

        <div className="payment-section">
          <h2>Pristatymo adresas</h2>

          <p className="payment-section-description">
            Nurodykite adresą, kuriuo norite gauti užsakymą.
          </p>

          <div className="payment-fields">
            <div className="payment-field">
              <label htmlFor="country">Šalis</label>
              <input
                id="country"
                name="country"
                type="text"
                defaultValue="Lietuva"
                required
              />
            </div>

            <div className="payment-field">
              <label htmlFor="city">Miestas</label>
              <input
                id="city"
                name="city"
                type="text"
                placeholder="Pvz., Vilnius"
                required
              />
            </div>

            <div className="payment-field payment-field-wide">
              <label htmlFor="street">Gatvė</label>
              <input
                id="street"
                name="street"
                type="text"
                placeholder="Gatvės pavadinimas"
                required
              />
            </div>

            <div className="payment-field">
              <label htmlFor="houseNumber">Namo numeris</label>
              <input
                id="houseNumber"
                name="houseNumber"
                type="text"
                placeholder="Namo numeris"
                required
              />
            </div>

            <div className="payment-field">
              <label htmlFor="apartmentNumber">
                Buto numeris <span>(neprivaloma)</span>
              </label>
              <input
                id="apartmentNumber"
                name="apartmentNumber"
                type="text"
                placeholder="Buto numeris"
              />
            </div>

            <div className="payment-field payment-field-wide">
              <label htmlFor="postalCode">Pašto kodas</label>
              <input
                id="postalCode"
                name="postalCode"
                type="text"
                placeholder="LT-00000"
                pattern="^(LT-)?[0-9]{5}$"
                title="Įveskite 5 skaitmenų pašto kodą, pvz., LT-00000."
                required
              />
            </div>
          </div>
        </div>

        <div className="payment-section">
          <h2>Mokėjimo bankas</h2>

          <p className="payment-section-description">
            Pasirinkite banką, per kurį atliksite mokėjimą.
          </p>

          <div className="payment-field">
            <label htmlFor="bank">Bankas</label>
            <select id="bank" name="bank" defaultValue="" required>
              <option value="" disabled>Pasirinkite banką</option>
              <option value="SEB">SEB</option>
              <option value="Swedbank">Swedbank</option>
              <option value="Luminor">Luminor</option>
              <option value="Artea">Artea</option>
              <option value="Citadele">Citadele</option>
              <option value="Urbo bankas">Urbo bankas</option>
            </select>
          </div>
        </div>

        <div className="payment-order-summary">
          <h2>Užsakymo suma</h2>

          {order.configurations.map((item) => (
            <div className="payment-summary" key={`configuration-${item.id}`}>
              <span>{item.name} × {item.quantity}</span>
            </div>
          ))}

          {order.parts.map((item) => (
            <div className="payment-summary" key={`part-${item.id}`}>
              <span>{item.name} × {item.quantity}</span>
            </div>
          ))}

          <div className="payment-summary">
            <span>Prekių suma</span>
            <strong>{formatEuro(total)}</strong>
          </div>

          <div className="payment-summary">
            <span>Nuolaida</span>
            <strong>{formatEuro(discount)}</strong>
          </div>

          <div className="payment-summary payment-summary-total">
            <span>Mokėtina suma</span>
            <strong>{formatEuro(payableAmount)}</strong>
          </div>
        </div>

        <div className="payment-actions">
          <Link to={`/orders/${id}`} className="secondary-button">Grįžti į užsakymą</Link>
          <button type="submit" className="primary-button" disabled={isSubmitting}>
            {isSubmitting ? 'Apmokama...' : 'Apmokėti užsakymą'}
          </button>
        </div>
      </form>
    </section>
  )
}

export default PaymentPage
