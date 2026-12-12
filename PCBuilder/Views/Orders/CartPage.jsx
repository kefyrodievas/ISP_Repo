import { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'

import { formatEuro } from '../../Services/Utilities/Shared/format'
import { getCart, removeCart } from '../../Services/Data/Orders/cartModel'
import { useAuth } from '../Shared/authContext'

const API_URL = '/api/orders'

function getUserErrorMessage(path, status, method) {
  if (status === 401) return 'Prisijungimo laikas baigėsi. Prisijunkite iš naujo.'
  if (status === 403) return 'Šio veiksmo atlikti negalima.'
  if (path.startsWith('/parts/')) {
    return 'Prekės informacijos rasti nepavyko. Bandykite dar kartą.'
  }
  if (path.startsWith('/configurations/')) {
    return 'Komplektacijos informacijos rasti nepavyko. Bandykite dar kartą.'
  }
  if (method === 'POST' && path === '') {
    return 'Užsakymo sukurti nepavyko. Patikrinkite prekės prieinamumą ir bandykite dar kartą.'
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

function getCartPart(partId, quantity, signal) {
  const query = new URLSearchParams({ quantity: String(quantity) })
  return request(`/parts/${encodeURIComponent(partId)}?${query}`, { signal })
}

function getCartConfiguration(configurationId, quantity, signal) {
  const query = new URLSearchParams({ quantity: String(quantity) })
  return request(`/configurations/${encodeURIComponent(configurationId)}?${query}`, { signal })
}

function createOrder(items) {
  return request('', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ items }),
  }).then((order) => {
    if (!order?.id) {
      throw new Error('Užsakymo sukurti nepavyko. Bandykite dar kartą.')
    }
    return order
  })
}

// Pirkėjas -> Krepšelio langas
function CartPage() {
  const { user, isLoading: isAuthLoading } = useAuth()
  const [cart, setCart] = useState(getCart)
  const [quote, setQuote] = useState(null)
  const [quoteError, setQuoteError] = useState('')
  const [isLoadingQuote, setIsLoadingQuote] = useState(Boolean(getCart()))
  const [isCreatingOrder, setIsCreatingOrder] = useState(false)
  const [error, setError] = useState('')
  const navigate = useNavigate()

  useEffect(() => {
    if (!cart) {
      setQuote(null)
      setQuoteError('')
      setIsLoadingQuote(false)
      return undefined
    }

    const controller = new AbortController()
    setIsLoadingQuote(true)
    setQuote(null)
    setQuoteError('')

    const getQuote = cart.type === 'configuration' ? getCartConfiguration : getCartPart
    // Krepšelio langas -> Krepšelio valdyklis (GET prekės informacija)
    getQuote(cart.id, cart.quantity, controller.signal)
      .then(setQuote)
      .catch((requestError) => {
        if (requestError.name !== 'AbortError') {
          setQuoteError(requestError.message)
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) setIsLoadingQuote(false)
      })

    return () => controller.abort()
  }, [cart])

  function handleRemove() {
    removeCart()
    setCart(null)
    setError('')
  }

  async function handleCreateOrder() {
    if (isAuthLoading || !cart || !quote) return
    if (!user) {
      navigate('/login', { state: { from: { pathname: '/cart' } } })
      return
    }

    setError('')
    setIsCreatingOrder(true)
    try {
      // Krepšelio langas -> Užsakymų valdyklis (POST kurti užsakymą)
      const order = await createOrder([{
        type: cart.type,
        id: cart.id,
        quantity: cart.quantity,
      }])
      removeCart()
      setCart(null)
      navigate(`/orders/${order.id}`)
    } catch (requestError) {
      setError(requestError.message)
    } finally {
      setIsCreatingOrder(false)
    }
  }

  if (!cart) {
    return (
      <section className="cart-page">
        <div className="page-heading">
          <h1>Krepšelis</h1>
          <p>Čia matysite savo pasirinktą prekę.</p>
        </div>
        <div className="cart-panel">
          <p>Krepšelis tuščias. Pasirinkite prekę kataloge.</p>
          <Link to="/catalog" className="primary-button">Į komponentų katalogą</Link>
        </div>
      </section>
    )
  }

  const detailPath = cart.type === 'configuration'
    ? `/configurations/${cart.id}/build`
    : `/catalog/${cart.id}`
  const itemName = quote?.name || cart.part?.name ||
    (cart.type === 'configuration' ? `Komplektacija #${cart.id}` : `Prekė #${cart.id}`)
  const total = quote ? quote.productSum - quote.discount : null
  const hasInsufficientStock = quote?.stockQuantity !== null &&
    quote?.stockQuantity !== undefined && cart.quantity > quote.stockQuantity

  return (
    <section className="cart-page">
      <div className="page-heading">
        <h1>Krepšelis</h1>
        <p>Peržiūrėkite pasirinktą kompiuterio dalį ir kiekį.</p>
      </div>
      <div className="cart-panel">
        {(error || quoteError) && (
          <p role="alert" className="catalog-error">{error || quoteError}</p>
        )}
        {!isAuthLoading && !user && (
          <p>Norėdami pateikti užsakymą, <Link to="/login">prisijunkite</Link>.</p>
        )}
        {isLoadingQuote && <p role="status">Gaunama prekės informacija...</p>}
        {hasInsufficientStock && (
          <p role="alert" className="catalog-error">Nepakanka pasirinktos prekės kiekio sandėlyje.</p>
        )}
        <div className="cart-table-wrapper">
          <table className="cart-table">
            <thead>
              <tr>
                <th>Prekė</th>
                <th>Kiekis</th>
                <th>Vieneto kaina</th>
                <th>Suma</th>
                <th>Veiksmai</th>
              </tr>
            </thead>
            <tbody>
              <tr>
                <td>
                  <Link to={detailPath} className="cart-product-link">{itemName}</Link>
                </td>
                <td>{cart.quantity} vnt.</td>
                <td>
                  {quote && quote.discountPercent > 0 ? (
                    <>
                      <del>{formatEuro(quote.unitPrice)}</del>{' '}
                      {formatEuro(quote.unitPrice * (1 - quote.discountPercent / 100))}
                    </>
                  ) : quote ? formatEuro(quote.unitPrice) : '—'}
                </td>
                <td><strong>{total === null ? '—' : formatEuro(total)}</strong></td>
                <td>
                  <button type="button" className="danger-button" onClick={handleRemove}>
                    Pašalinti
                  </button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
        <div className="cart-total">
          <span>Iš viso</span>
          <strong>{total === null ? '—' : formatEuro(total)}</strong>
        </div>
        <div className="cart-actions">
          <Link to={detailPath} className="secondary-button">
            Grįžti į prekę
          </Link>
          <button
            type="button"
            className="primary-button"
            onClick={handleCreateOrder}
            disabled={isAuthLoading || isLoadingQuote || !quote || Boolean(quoteError) || isCreatingOrder || hasInsufficientStock}
          >
            {isCreatingOrder ? 'Kuriamas užsakymas...' : 'Kurti užsakymą'}
          </button>
        </div>
      </div>
    </section>
  )
}

export default CartPage
