
import { useEffect, useState } from 'react'
import { useParams, Link } from 'react-router-dom'
import { formatEuro } from '../../utils/formatCurrency'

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

function OrderBackLink() {
  return <Link to="/orders" className="secondary-button">Grįžti į užsakymų sąrašą</Link>
}

function getLinePrice(line, order, isOnlyOrderLine) {
  const quantity = Number(line.quantity) || 0
  const responseProductSum = Number(line.productSum)
  const productSum = Number.isFinite(responseProductSum)
    ? responseProductSum
    : isOnlyOrderLine ? Number(order.productSum) : 0
  const responseDiscount = Number(line.discount)
  const discount = Number.isFinite(responseDiscount)
    ? responseDiscount
    : isOnlyOrderLine ? Number(order.discount) : 0
  const responseUnitPrice = Number(line.unitPrice)
  const unitPrice = Number.isFinite(responseUnitPrice)
    ? responseUnitPrice
    : quantity > 0 ? productSum / quantity : 0
  const responseDiscountPercent = Number(line.discountPercent)
  const discountPercent = Number.isFinite(responseDiscountPercent)
    ? responseDiscountPercent
    : productSum > 0 ? discount / productSum * 100 : 0

  return { unitPrice, productSum, discount, discountPercent }
}

function formatDiscountPercent(value) {
  return new Intl.NumberFormat('lt-LT', { maximumFractionDigits: 2 }).format(value)
}

function OrderDetailsPage() {
  const { id } = useParams()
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
      <section className="order-details-page">
        <div className="order-back-row"><OrderBackLink /></div>
        <div className="page-heading"><h1>Užsakymo peržiūra</h1></div>
        <p role="status">Kraunamas užsakymas...</p>
        <div className="order-back-row"><OrderBackLink /></div>
      </section>
    )
  }

  if (!order) {
    return (
      <section className="order-details-page">
        <div className="order-back-row"><OrderBackLink /></div>
        <div className="page-heading">
          <h1>Užsakymo peržiūra</h1>
          <p>Peržiūrėkite išsamią užsakymo informaciją.</p>
        </div>

        <div className="order-details-empty">
          <h2>Užsakymas nerastas</h2>
          <p>{error || 'Pasirinktas užsakymas neegzistuoja arba nebėra pasiekiamas.'}</p>

        </div>
        <div className="order-back-row"><OrderBackLink /></div>
      </section>
    )
  }

  const total = order.productSum - order.discount
  const address = order.address
  const formattedAddress = address
    ? [
      address.country,
      address.city,
      address.street,
      address.houseNumber,
      address.apartmentNumber,
      address.postalCode,
    ].filter(Boolean).join(', ')
    : ''

  const canCancel =
    (order.status === 'Nesumokėtas' || order.status === 'Sumokėtas') &&
    !order.deliveryDate
  const allOrderLines = [...order.parts, ...order.configurations]
  const isOnlyOrderLine = allOrderLines.length === 1

  return (
    <section className="order-details-page">
      <div className="order-back-row"><OrderBackLink /></div>
      <div className="page-heading">
        <h1>Užsakymo peržiūra</h1>
        <p>Peržiūrėkite išsamią užsakymo informaciją.</p>
      </div>

      <div className="orders-table-container">
        <div className="orders-table-heading">
          <span className="order-status">{order.status}</span>
        </div>

        <div className="order-details-empty">
          <h3>Užsakymo informacija</h3>

          <table className="orders-table">
            <tbody>
              <tr>
                <td>Sukūrimo data</td>
                <td>{formatOrderDate(order.creationDate)}</td>
              </tr>
              <tr>
                <td>Apmokėjimo data</td>
                <td>{formatOrderDate(order.paymentDate) || 'Neapmokėtas'}</td>
              </tr>
              <tr>
                <td>Pristatymo data</td>
                <td>{formatOrderDate(order.deliveryDate) || 'Nepristatytas'}</td>
              </tr>
              <tr>
                <td>Siuntos kodas</td>
                <td>{order.shipmentCode || 'Nesukurta'}</td>
              </tr>
              {address && (
                <tr>
                  <td>Pristatymo adresas</td>
                  <td>{formattedAddress}</td>
                </tr>
              )}
            </tbody>
          </table>

          <h3>Užsakytos komplektacijos</h3>

          <table className="orders-table">
            <thead>
              <tr>
                <th>Komplektacija</th>
                <th>Kiekis</th>
                <th>Vieneto kaina</th>
                <th>Akcija</th>
                <th>Suma</th>
              </tr>
            </thead>
            <tbody>
              {order.configurations.map((configuration) => {
                const price = getLinePrice(configuration, order, isOnlyOrderLine)
                return (
                  <tr key={configuration.id}>
                    <td><Link className="order-item-link" to={`/configurations/${configuration.id}/build`}>{configuration.name}</Link></td>
                    <td>{configuration.quantity} vnt.</td>
                    <td>{formatEuro(price.unitPrice)}</td>
                    <td>{price.discountPercent > 0 ? `${formatDiscountPercent(price.discountPercent)}% (−${formatEuro(price.discount)})` : 'Nėra'}</td>
                    <td>{formatEuro(price.productSum - price.discount)}</td>
                  </tr>
                )
              })}
              {order.configurations.length === 0 && (
                <tr><td colSpan="5">Užsakytų komplektacijų nėra.</td></tr>
              )}
            </tbody>
          </table>

          <h3>Užsakytos dalys</h3>

          <table className="orders-table">
            <thead>
              <tr>
                <th>Kompiuterio dalis</th>
                <th>Kiekis</th>
                <th>Vieneto kaina</th>
                <th>Akcija</th>
                <th>Suma</th>
              </tr>
            </thead>
            <tbody>
              {order.parts.map((part) => {
                const price = getLinePrice(part, order, isOnlyOrderLine)
                return (
                  <tr key={part.id}>
                    <td><Link className="order-item-link" to={`/catalog/${part.id}`}>{part.name}</Link></td>
                    <td>{part.quantity} vnt.</td>
                    <td>{formatEuro(price.unitPrice)}</td>
                    <td>
                      {price.discountPercent > 0
                        ? `${formatDiscountPercent(price.discountPercent)}% (−${formatEuro(price.discount)})`
                        : 'Nėra'}
                    </td>
                    <td>{formatEuro(price.productSum - price.discount)}</td>
                  </tr>
                )
              })}
              {order.parts.length === 0 && (
                <tr><td colSpan="5">Užsakytų dalių nėra.</td></tr>
              )}
            </tbody>
          </table>

          <h3>Užsakymo suma</h3>

          <table className="orders-table">
            <tbody>
              <tr>
                <td>Prekių suma</td>
                <td>{formatEuro(order.productSum)}</td>
              </tr>
              <tr>
                <td>Nuolaida</td>
                <td>{formatEuro(order.discount)}</td>
              </tr>
              <tr>
                <td><strong>Galutinė suma</strong></td>
                <td><strong>{formatEuro(total)}</strong></td>
              </tr>
            </tbody>
          </table>

          <div className="order-cancel-actions">
            {order.status === 'Nesumokėtas' && (
              <Link
                to={`/orders/${order.id}/payment`}
                className="primary-button"
              >
                Apmokėti užsakymą
              </Link>
            )}

            {canCancel && (
              <Link
                to={`/orders/${order.id}/cancel`}
                className="danger-button"
              >
                Atšaukti užsakymą
              </Link>
            )}

          </div>
        </div>
      </div>
      <div className="order-back-row"><OrderBackLink /></div>
    </section>
  )
}

export default OrderDetailsPage
