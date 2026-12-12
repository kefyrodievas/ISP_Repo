import './cartNotice.css'
import { useEffect, useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import { useAuth } from '../Shared/authContext'
import { getQuote } from '../../Services/Api/Orders/cartApi'
import { addPart, getCart, partQuantity, quantityError } from '../../Services/Data/Orders/cartModel'

export default function AddToCart({ product, compact = false }) {
  const { user, isLoading } = useAuth()
  if (isLoading) return null
  if (!user) return <Link className="secondary-button" to="/login" state={{ from: { pathname: '/catalog/' + product.id } }}>Prisijungti ir įdėti</Link>
  if (user.role !== 'Pirkėjas') return null
  return <PartControl key={user.id} buyerId={user.id} product={product} compact={compact} />
}

function PartControl({ buyerId, product, compact }) {
  const [input, setInput] = useState('1')
  const [stock, setStock] = useState(product.stock)
  const [current, setCurrent] = useState(() => {
    try { return partQuantity(getCart(buyerId), product.id) } catch { return 0 }
  })
  const [message, setMessage] = useState('')
  const [error, setError] = useState('')
  const [pending, setPending] = useState(false)
  const request = useRef(null)
  useEffect(() => () => request.current?.abort(), [])
  const quantity = Number(input)
  const warning = quantityError(quantity, stock, current)

  const notice = error || (warning && !message && (!compact || current > 0) ? warning : '')
  const noticeId = 'cart-notice-' + product.id

  function change(value) {
    setInput(value)
    setMessage('')
    setError('')
  }

  async function add() {
    if (warning || request.current || product.price == null) return
    const controller = new AbortController()
    request.current = controller
    setPending(true)
    setMessage('')
    setError('')
    try {
      const quote = await getQuote({ type: 'part', id: product.id, quantity }, controller.signal)
      if (controller.signal.aborted) return
      setStock(quote.stockQuantity)
      const total = addPart(buyerId, product.id, quantity, quote.stockQuantity)
      setCurrent(total)
      setMessage(`Į krepšelį įdėta ${quantity} vnt.` +
        (total > quantity ? ` Dabar krepšelyje yra ${total} vnt.` : '') +
        (total === Math.min(quote.stockQuantity, 100) ? ' Pasiektas didžiausias galimas kiekis.' : ''))
      setInput('1')
    } catch (reason) {
      if (!controller.signal.aborted) setError(reason instanceof DOMException
        ? 'Nepavyko išsaugoti krepšelio naršyklėje.' : reason.message)
    } finally {
      request.current = null
      if (!controller.signal.aborted) setPending(false)
    }
  }

  return <>
    {!compact && <div className="cart-quantity-field">
      <label htmlFor="product-quantity">Kiekis</label>
      <div className="cart-quantity-control">
        <button type="button" aria-label="Sumažinti kiekį" disabled={pending || quantity <= 1}
          onClick={() => change(String(Math.max(1, quantity - 1)))}>−</button>
        <input id="product-quantity" type="number" min="1" step="1" value={input}
          disabled={pending || stock < 1} aria-invalid={Boolean(warning && !message)}
          aria-describedby={notice || message ? noticeId : undefined}
          onChange={event => change(event.target.value)} />
        <button type="button" aria-label="Padidinti kiekį" disabled={pending || stock < 1 || quantity >= 101}
          onClick={() => change(String(quantity + 1))}>+</button>
      </div>
    </div>}
    <button type="button" className={compact ? 'primary-button catalog-cart-button' : 'primary-button cart-add-button'}
      aria-busy={pending} disabled={pending || product.price == null || Boolean(warning)} onClick={add}>
      {pending ? 'Tikrinama…' : 'Į krepšelį'}
    </button>
    {(notice || message) && (
      <div id={noticeId} role={notice ? 'alert' : 'status'}
        className={notice ? 'cart-feedback is-warning' : 'cart-feedback is-success'}>
        <span aria-hidden="true">{notice ? '!' : '✓'}</span>
        <div>{notice || message}{message && <> <Link to="/cart">Peržiūrėti krepšelį</Link></>}</div>
      </div>
    )}
  </>
}
