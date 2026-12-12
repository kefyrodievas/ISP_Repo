import '../Orders/cartNotice.css'
import { useEffect, useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import { useAuth } from './authContext'
import { getQuantities, addPart } from '../../Services/Api/Orders/cartApi'
import { quantityError } from '../../Services/Data/Orders/cartModel'

export default function AddToCart({ product, onStockChange }) {
  const { user, isLoading } = useAuth()
  if (isLoading) return null
  if (!user) return <Link className="secondary-button" to="/login" state={{ from: { pathname: '/catalog/' + product.id } }}>Prisijungti ir įdėti</Link>
  if (user.role !== 'Pirkėjas') return null
  return <PartControl key={user.id} buyerId={user.id} product={product} onStockChange={onStockChange} />
}

function PartControl({ buyerId, product, onStockChange }) {
  const [input, setInput] = useState('1')
  const [stock, setStock] = useState(product.stock)
  const [current, setCurrent] = useState(null)
  const [message, setMessage] = useState('')
  const [error, setError] = useState('')
  const [pending, setPending] = useState(false)
  const request = useRef(false)
  const quantity = Number(input)
  const warning = current === null ? '' : quantityError(quantity, stock, current)
  const notice = error || (warning && !message ? warning : '')
  const noticeId = 'cart-notice-' + product.id

  useEffect(() => {
    let active = true
    getQuantities(buyerId).then(quantities => {
      if (active) setCurrent(quantities[product.id] ?? 0)
    }).catch(reason => {
      if (active) setError(reason.message)
    })
    return () => { active = false }
  }, [buyerId, product.id])

  function retry() {
    window.location.reload()
  }

  function change(value) {
    setInput(value)
    setMessage('')
    if (current !== null) setError('')
  }

  async function add() {
    if (current === null || warning || request.current || product.price == null) return
    request.current = true
    setPending(true)
    setMessage('')
    setError('')
    try {
      const { quantity: total, stockQuantity } = await addPart(product.id, quantity)
      setCurrent(total)
      setStock(stockQuantity)
      onStockChange?.(stockQuantity)
      setMessage(`Į krepšelį įdėta ${quantity} vnt.` +
        (total > quantity ? ` Dabar krepšelyje yra ${total} vnt.` : '') +
        (total === Math.min(stockQuantity, 100) ? ' Pasiektas didžiausias galimas kiekis.' : ''))
      setInput('1')
    } catch (reason) {
      setError(reason.message)
      setCurrent(null)
    } finally {
      request.current = false
      setPending(false)
    }
  }

  return <>
    <div className="cart-quantity-field">
      <label htmlFor="product-quantity">Kiekis</label>
      <div className="cart-quantity-control">
        <button type="button" aria-label="Sumažinti kiekį" disabled={pending || quantity <= 1}
          onClick={() => change(String(Math.max(1, quantity - 1)))}>−</button>
        <input id="product-quantity" type="number" min="1" step="1" value={input}
          disabled={pending || stock < 1} aria-invalid={Boolean(warning && !message)}
          aria-describedby={notice || message ? noticeId : undefined}
          onChange={event => change(event.target.value)} />
        <button type="button" aria-label="Padidinti kiekį" disabled={pending || stock < 1 || quantity >= 100}
          onClick={() => change(String(quantity + 1))}>+</button>
      </div>
    </div>
    <button type="button" className="primary-button cart-add-button"
      aria-busy={pending} disabled={pending || current === null || product.price == null || Boolean(warning)} onClick={add}>
      {pending || (current === null && !error) ? 'Tikrinama…' : 'Į krepšelį'}
    </button>
    {(notice || message) && (
      <div id={noticeId} role={notice ? 'alert' : 'status'}
        className={notice ? 'cart-feedback is-warning' : 'cart-feedback is-success'}>
        <span aria-hidden="true">{notice ? '!' : '✓'}</span>
        <div>{notice || message}
          {error && <> <button type="button" className="cart-retry" onClick={retry}>Atnaujinti</button></>}{message && <> <Link to="/cart">Peržiūrėti krepšelį</Link></>}</div>
      </div>
    )}
  </>
}
