import './cartNotice.css'
import { useEffect, useRef, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { formatEuro } from '../../Services/Utilities/Shared/format'
import { checkout, getCart, removeLine } from '../../Services/Api/Orders/cartApi'
import { useAuth } from '../Shared/authContext'
import ApiMessage from '../Shared/ApiMessage'

function unavailable(line) {
  if (!line.quote || line.quote.unitPrice <= 0) return 'Prekė nebeparduodama.'
  if (line.quantity < 1 || line.quantity > 100) return 'Netinkamas prekės kiekis.'
  if (line.quote.stockQuantity != null && line.quantity > line.quote.stockQuantity)
    return `Sandėlyje liko ${line.quote.stockQuantity} vnt. Pašalinkite prekę ir pasirinkite mažesnį kiekį.`
  return ''
}

export default function CartPage() {
  const { user, isLoading } = useAuth()
  if (isLoading || !user) return null
  return <BuyerCart key={user.id} />
}

function BuyerCart() {
  const [cart, setCart] = useState(null)
  const [error, setError] = useState(null)
  const [pending, setPending] = useState('')
  const [attempt, setAttempt] = useState(0)
  const busy = useRef(false)
  const navigate = useNavigate()

  useEffect(() => {
    const controller = new AbortController()
    getCart(controller.signal).then(result => {
      if (!controller.signal.aborted) setCart(result)
    }).catch(reason => {
      if (!controller.signal.aborted) setError(reason)
    })
    return () => controller.abort()
  }, [attempt])

  function reload() {
    setCart(null)
    setError(null)
    setAttempt(value => value + 1)
  }

  async function update(line) {
    if (busy.current || error) return
    busy.current = true
    setPending(line ? 'remove' : 'checkout')
    try {
      if (line) {
        setCart(await removeLine(line, cart.version))
      } else {
        const order = await checkout(cart)
        navigate('/orders/' + order.id, { replace: true })
      }
    } catch (reason) {
      setError(reason)
    } finally {
      busy.current = false
      setPending('')
    }
  }

  if (!cart) return <ApiMessage error={error} onRetry={reload} />
  const blocked = Boolean(pending || error) || cart.total == null || cart.lines.some(unavailable)

  return (
    <section className="cart-page">
      <div className="page-heading"><h1>Krepšelis</h1></div>
      <div className="cart-panel">
        {error && <p role="alert" className="cart-notice">
          {error.message} <button type="button" className="cart-retry" onClick={reload}>Atnaujinti krepšelį</button>
        </p>}
        {!cart.lines.length ? <>
          <p role="status">Krepšelis tuščias. Pasirinkite prekę kataloge.</p>
          <Link to="/catalog" className="primary-button">Į komponentų katalogą</Link>
        </> : <>
          <div className="cart-table-wrapper">
            <table className="cart-table">
              <thead><tr>
                <th>Prekė</th><th>Kiekis</th><th>Vieneto kaina</th><th>Suma</th><th>Veiksmai</th>
              </tr></thead>
              <tbody>
                {cart.lines.map(line => {
                  const { quote, quantity } = line
                  const configuration = line.type === 'configuration'
                  const name = quote?.name || (configuration ? 'Komplektacija #' : 'Prekė #') + line.id
                  const issue = unavailable(line)
                  const sum = quote ? quote.productSum - quote.discount : null
                  return <tr key={line.type + ':' + line.lineId}>
                    <td>
                      {configuration ? <Link to="/configurations" className="cart-product-link">{name} (komplektacija)</Link>
                        : <Link to={'/catalog/' + line.id} className="cart-product-link">{name}</Link>}
                      {issue && <p role="alert" className="cart-notice">{issue}</p>}
                    </td>
                    <td>{quantity} vnt.</td>
                    <td>{quote && quote.discountPercent > 0 ? <>
                      <del>{formatEuro(quote.unitPrice)}</del>{' '}
                      {formatEuro(sum / quantity)}
                    </> : quote ? formatEuro(quote.unitPrice) : '—'}</td>
                    <td><strong>{sum === null ? '—' : formatEuro(sum)}</strong></td>
                    <td><button type="button" className="danger-button" disabled={Boolean(pending || error)}
                      aria-label={'Pašalinti prekę ' + name} onClick={() => update(line)}>Pašalinti prekę</button></td>
                  </tr>
                })}
              </tbody>
            </table>
          </div>
          <div className="cart-total" aria-live="polite">
            <span>Iš viso</span><strong>{cart.total === null ? '—' : formatEuro(cart.total)}</strong>
          </div>
          <div className="cart-actions">
            <Link to="/catalog" className="secondary-button">Tęsti apsipirkimą</Link>
            <button type="button" className="primary-button" onClick={() => update(null)} disabled={blocked}>
              {pending === 'checkout' ? 'Kuriamas užsakymas…' : 'Kurti užsakymą'}
            </button>
          </div>
        </>}
      </div>
    </section>
  )
}
