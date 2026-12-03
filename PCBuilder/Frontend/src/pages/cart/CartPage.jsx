import { useEffect, useMemo, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'

import { formatEuro } from '../../utils/formatCurrency'
import { getCart, removeCartItem, removeCart } from '../../data/cartStorage'
import { createOrder, getCartPart, getCartConfiguration } from '../../data/ordersApi'
import { useAuth } from '../../auth/useAuth'

function itemKey(item) {
  return `${item.type}:${item.id}`
}

function CartPage() {
  const { user, isLoading: isAuthLoading } = useAuth()
  const [cart, setCart] = useState(getCart)
  const [quote, setQuote] = useState({ key: '', items: [], error: '', isLoading: false })
  const [isCreatingOrder, setIsCreatingOrder] = useState(false)
  const [error, setError] = useState('')
  const navigate = useNavigate()

  const cartKey = useMemo(
    () => cart?.items.map((item) => `${itemKey(item)}:${item.quantity}`).join('|') || '',
    [cart]
  )
  const quoteIsCurrent = quote.key === cartKey
  const quotedItems = quoteIsCurrent ? quote.items : []
  const quoteByKey = new Map(quotedItems.map((item) => [itemKey(item), item]))
  const isLoading = Boolean(cart) && (!quoteIsCurrent || quote.isLoading)
  const quoteError = quoteIsCurrent ? quote.error : ''
  const total = quotedItems.reduce((sum, item) => sum + item.productSum - item.discount, 0)
  const hasInsufficientStock = quotedItems.some(
    (item) => item.stockQuantity !== null && item.quantity > item.stockQuantity
  )

  useEffect(() => {
    if (!cart || cart.items.length === 0) {
      return undefined
    }

    const controller = new AbortController()
    Promise.all(cart.items.map((item) => {
      const getItem = item.type === 'configuration' ? getCartConfiguration : getCartPart
      return getItem(item.id, item.quantity, controller.signal)
    }))
      .then((items) => setQuote({ key: cartKey, items, error: '', isLoading: false }))
      .catch((requestError) => {
        if (requestError.name !== 'AbortError') {
          setQuote({ key: cartKey, items: [], error: requestError.message, isLoading: false })
        }
      })

    return () => controller.abort()
  }, [cart, cartKey])

  function handleRemove(item) {
    removeCartItem(item.type, item.id)
    setCart(getCart())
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
      const order = await createOrder(cart.items)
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

  return (
    <section className="cart-page">
      <div className="page-heading">
        <h1>Krepšelis</h1>
        <p>Peržiūrėkite pasirinktas prekes ir jų kiekius.</p>
      </div>
      <div className="cart-panel">
        {(error || quoteError) && (
          <p role="alert" className="catalog-error">{error || quoteError}</p>
        )}
        {!isAuthLoading && !user && (
          <p>Norėdami pateikti užsakymą, <Link to="/login">prisijunkite</Link>.</p>
        )}
        {isLoading && <p role="status">Gaunama prekių informacija...</p>}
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
              {cart.items.map((item) => {
                const itemQuote = quoteByKey.get(itemKey(item))
                const detailPath = item.type === 'configuration'
                  ? `/configurations/${item.id}/build`
                  : `/catalog/${item.id}`
                const itemName = itemQuote?.name || (item.type === 'configuration'
                  ? `Komplektacija #${item.id}`
                  : `Prekė #${item.id}`)

                return (
                  <tr key={itemKey(item)}>
                    <td><Link className="cart-product-link" to={detailPath}>{itemName}</Link></td>
                    <td>{item.quantity} vnt.</td>
                    <td className="cart-row-actions">
                      {itemQuote && itemQuote.discountPercent > 0 ? (
                        <>
                          <del>{formatEuro(itemQuote.unitPrice)}</del>{' '}
                          {formatEuro(itemQuote.unitPrice * (1 - itemQuote.discountPercent / 100))}
                        </>
                      ) : itemQuote ? formatEuro(itemQuote.unitPrice) : '—'}
                    </td>
                    <td><strong>{itemQuote ? formatEuro(itemQuote.productSum - itemQuote.discount) : '—'}</strong></td>
                    <td className="cart-row-actions">
                      <Link to={detailPath} className="secondary-button">
                        {item.type === 'configuration' ? 'Peržiūrėti komplektaciją' : 'Peržiūrėti dalį'}
                      </Link>{' '}
                      <button type="button" className="danger-button" onClick={() => handleRemove(item)}>
                        Pašalinti
                      </button>
                    </td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>
        <div className="cart-total">
          <span>Iš viso</span>
          <strong>{quoteIsCurrent && !quoteError ? formatEuro(total) : '—'}</strong>
        </div>
        <div className="cart-actions">
          <button
            type="button"
            className="primary-button"
            onClick={handleCreateOrder}
            disabled={isAuthLoading || isLoading || Boolean(quoteError) || isCreatingOrder || hasInsufficientStock || quotedItems.length !== cart.items.length}
          >
            {isCreatingOrder ? 'Kuriamas užsakymas...' : 'Kurti užsakymą'}
          </button>
        </div>
      </div>
    </section>
  )
}

export default CartPage
