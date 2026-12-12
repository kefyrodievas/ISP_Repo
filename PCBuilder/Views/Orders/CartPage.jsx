import './cartNotice.css'
import { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { formatEuro } from '../../Services/Utilities/Shared/format'
import { cartTotal, getCart, itemKey, storeCart } from '../../Services/Data/Orders/cartModel'
import { createOrder, getQuote } from '../../Services/Api/Orders/cartApi'
import { useAuth } from '../Shared/authContext'

function insufficient({ item, quote }) {
  return quote?.stockQuantity != null && item.quantity > quote.stockQuantity
}

export default function CartPage() {
  const { user, isLoading } = useAuth()
  if (isLoading || !user) return null
  return <BuyerCart key={user.id} buyerId={user.id} />
}

function BuyerCart({ buyerId }) {
  const [rows, setRows] = useState(() => {
    try { return getCart(buyerId).map(item => ({ item })) } catch { return null }
  })
  const [error, setError] = useState('')
  const [pending, setPending] = useState(false)
  const navigate = useNavigate()

  useEffect(() => {
    const controller = new AbortController()
    const { signal } = controller
    let items
    try { items = getCart(buyerId) } catch { return }
    for (const item of items) {
      const update = changes => {
        if (!signal.aborted) setRows(previous => previous?.map(row =>
          itemKey(row.item) === itemKey(item) ? { ...row, ...changes } : row))
      }
      getQuote(item, signal)
        .then(quote => update({ quote }))
        .catch(reason => update({ error: reason.message }))
    }
    return () => controller.abort()
  }, [buyerId])

  if (!rows) return <p role="alert">Nepavyko pasiekti naršyklėje saugomo krepšelio.</p>
  const total = cartTotal(rows)
  const loading = rows.some(row => !row.quote && !row.error)
  const blocked = pending || !rows.length || total === null || rows.some(insufficient)

  function remove(item) {
    const remaining = rows.filter(row => itemKey(row.item) !== itemKey(item))
    try {
      storeCart(buyerId, remaining.map(row => row.item))
      setRows(remaining)
      setError('')
    } catch {
      setError('Nepavyko pašalinti prekės iš krepšelio.')
    }
  }

  async function submit() {
    if (blocked) return
    setPending(true)
    setError('')
    try {
      const items = rows.map(row => row.item)
      const order = await createOrder(items)
      try {
        const latest = getCart(buyerId)
        const remaining = latest.map(item => {
          const ordered = items.find(line => itemKey(line) === itemKey(item))
          return { ...item, quantity: item.quantity - (ordered?.quantity ?? 0) }
        }).filter(item => item.quantity > 0)
        storeCart(buyerId, remaining)
      } catch {
        setError(`Užsakymas Nr. ${order.id} sukurtas, bet krepšelio išvalyti nepavyko. Užsakymo nekartokite.`)
        return
      }
      navigate('/orders/' + order.id)
    } catch (reason) {
      setError(reason.message)
      setPending(false)
    }
  }

  return (
    <section className="cart-page">
      <div className="page-heading"><h1>Krepšelis</h1></div>
      <div className="cart-panel">
        {error && <p role="alert" className="cart-notice">{error}</p>}
        {!rows.length ? <>
          <p role="status">Krepšelis tuščias. Pasirinkite prekę kataloge.</p>
          <Link to="/catalog" className="primary-button">Į komponentų katalogą</Link>
        </> : <>
          {loading && <p role="status">Tikrinamos kainos ir likučiai…</p>}
          <div className="cart-table-wrapper">
            <table className="cart-table">
              <thead><tr>
                <th>Prekė</th><th>Kiekis</th><th>Vieneto kaina</th><th>Suma</th><th>Veiksmai</th>
              </tr></thead>
              <tbody>
                {rows.map(row => {
                  const { item, quote } = row
                  const configuration = item.type === 'configuration'
                  const path = configuration ? '/configurations/' + item.id + '/build' : '/catalog/' + item.id
                  const name = quote?.name || (configuration ? 'Komplektacija #' : 'Prekė #') + item.id
                  return <tr key={itemKey(item)}>
                    <td>
                      <Link to={path} className="cart-product-link">{name}</Link>
                      {row.error && <p role="alert" className="cart-notice">{row.error}</p>}
                      {insufficient(row) && <p role="alert" className="cart-notice">
                        Sandėlyje liko {quote.stockQuantity} vnt. Pašalinkite prekę ir pasirinkite mažesnį kiekį.
                      </p>}
                    </td>
                    <td>{item.quantity} vnt.</td>
                    <td>{quote && quote.discountPercent > 0 ? <>
                      <del>{formatEuro(quote.unitPrice)}</del>{' '}
                      {formatEuro(quote.unitPrice * (1 - quote.discountPercent / 100))}
                    </> : quote ? formatEuro(quote.unitPrice) : '—'}</td>
                    <td><strong>{quote ? formatEuro(cartTotal([row])) : '—'}</strong></td>
                    <td><button type="button" className="danger-button" disabled={pending}
                      aria-label={'Pašalinti prekę ' + name} onClick={() => remove(item)}>Pašalinti prekę</button></td>
                  </tr>
                })}
              </tbody>
            </table>
          </div>
          <div className="cart-total" aria-live="polite">
            <span>Iš viso</span><strong>{total === null ? '—' : formatEuro(total)}</strong>
          </div>
          <div className="cart-actions">
            <Link to="/catalog" className="secondary-button">Tęsti apsipirkimą</Link>
            <button type="button" className="primary-button" onClick={submit} disabled={blocked}>
              {pending ? 'Kuriamas užsakymas…' : 'Kurti užsakymą'}
            </button>
          </div>
        </>}
      </div>
    </section>
  )
}
