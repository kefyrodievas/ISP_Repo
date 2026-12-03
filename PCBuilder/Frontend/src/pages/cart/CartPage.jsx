import { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'

import { formatEuro } from '../../utils/formatCurrency'
import { getCart, removeCart } from '../../data/demoCart'
import { createOrder, getCartPart } from '../../data/ordersApi'
import { useAuth } from '../../auth/useAuth'

function CartPage() {
  const { user, isLoading: isAuthLoading } = useAuth()
  const [cart, setCart] = useState(getCart)
  const [quote, setQuote] = useState(() => ({
    key: cart ? `${cart.partId}:${cart.quantity}` : null,
    part: null,
    error: '',
    isLoading: Boolean(cart),
  }))
  const [isCreatingOrder, setIsCreatingOrder] = useState(false)
  const [error, setError] = useState('')
  const navigate = useNavigate()
  const cartKey = cart ? `${cart.partId}:${cart.quantity}` : null
  const quoteIsCurrent = quote.key === cartKey
  const cartPart = quoteIsCurrent ? quote.part : null
  const isLoading = Boolean(cart) && (!quoteIsCurrent || quote.isLoading)
  const quoteError = quoteIsCurrent ? quote.error : ''

  useEffect(() => {
    if (!cart) {
      return undefined
    }

    const controller = new AbortController()
    getCartPart(cart.partId, cart.quantity, controller.signal)
      .then((part) => setQuote({
        key: `${cart.partId}:${cart.quantity}`,
        part,
        error: '',
        isLoading: false,
      }))
      .catch((requestError) => {
        if (requestError.name !== 'AbortError') {
          setQuote({
            key: `${cart.partId}:${cart.quantity}`,
            part: null,
            error: requestError.message,
            isLoading: false,
          })
        }
      })

    return () => controller.abort()
  }, [cart])

  function handleRemove() {
    removeCart()
    setCart(null)
    setError('')
  }

  async function handleCreateOrder() {
    if (isAuthLoading) return
    if (!user) {
      navigate('/login', { state: { from: { pathname: '/cart' } } })
      return
    }

    setError('')
    setIsCreatingOrder(true)
    try {
      const order = await createOrder(cart.partId, cart.quantity)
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
        </div>
      </section>
    )
  }

  const quantity = cart.quantity
  const total = cartPart ? cartPart.productSum - cartPart.discount : 0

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
        {isLoading && <p role="status">Gaunama prekės informacija...</p>}
        {cartPart && cartPart.quantity > cartPart.stockQuantity && (
          <p role="alert" className="catalog-error">
            Sandėlyje liko tik {cartPart.stockQuantity} vnt.
          </p>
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
                  <Link className="cart-product-link" to={`/catalog/${cart.partId}`}>
                    {cartPart ? cartPart.name : `Prekė #${cart.partId}`}
                  </Link>
                </td>
                <td>{quantity} vnt.</td>
                <td>
                  {cartPart && cartPart.discountPercent > 0 ? (
                    <>
                      <del>{formatEuro(cartPart.unitPrice)}</del>{' '}
                      {formatEuro(cartPart.unitPrice * (1 - cartPart.discountPercent / 100))}
                    </>
                  ) : cartPart ? formatEuro(cartPart.unitPrice) : '—'}
                </td>
                <td><strong>{cartPart ? formatEuro(total) : '—'}</strong></td>
                <td>
                  <Link to={`/catalog/${cart.partId}`} className="secondary-button">Peržiūrėti dalį</Link>{' '}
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
          <strong>{cartPart ? formatEuro(total) : '—'}</strong>
        </div>
        <div className="cart-actions">
          <button
            type="button"
            className="primary-button"
            onClick={handleCreateOrder}
            disabled={isAuthLoading || isLoading || isCreatingOrder || !cartPart || cartPart.quantity > cartPart.stockQuantity}
          >
            {isCreatingOrder ? 'Kuriamas užsakymas...' : 'Kurti užsakymą'}
          </button>
        </div>
      </div>
    </section>
  )
}

export default CartPage
