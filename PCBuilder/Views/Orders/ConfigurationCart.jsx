import { useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import { apiRequest } from '../../Services/Api/Shared/apiClient'
import { addConfiguration } from '../../Services/Api/Orders/cartApi'
import { useAuth } from '../Shared/authContext'
import './configurationCart.css'

function signature(parts) {
  return JSON.stringify(parts.map(part => [
    part.name.trim().toLowerCase().replace(/\s+/g, ' '), part.quantity,
  ]).sort())
}

export default function ConfigurationCart({ build }) {
  const { user, isLoading } = useAuth()
  if (isLoading) return null
  if (!user) return <Link to="/login" state={{ from: { pathname: '/configurations' } }}>Prisijungti</Link>
  if (user.role !== 'Pirkėjas') return null
  return <Controls key={user.id} build={build} />
}

function Controls({ build }) {
  const [input, setInput] = useState('1')
  const [pending, setPending] = useState(false)
  const [notice, setNotice] = useState(null)
  const sending = useRef(false)
  const quantity = Number(input)
  const invalid = !Number.isInteger(quantity) || quantity < 1 || quantity > 100

  function change(value) {
    setInput(value)
    setNotice(null)
  }

  async function add() {
    if (sending.current || invalid) return
    sending.current = true
    setPending(true)
    setNotice(null)
    try {
      const options = await apiRequest('/api/orders/cart/configurations')
      const matches = options.filter(item => item.name === build.title &&
        signature(item.parts) === signature(build.parts))
      const saved = matches.length === 1 ? matches[0] : matches.find(item => item.id === Number(build.id))
      if (!saved) throw new Error('Šios komplektacijos nepavyko susieti su jūsų išsaugota komplektacija.')
      if (saved.reason) throw new Error(saved.reason)
      if (quantity > saved.available) throw new Error('Galite pridėti iki ' + saved.available + ' vnt.')
      await addConfiguration(saved.id, quantity)
      setInput('1')
      setNotice({ message: 'Įdėta ' + quantity + ' vnt.' })
    } catch (error) {
      setNotice({ error: true, message: error.message })
    } finally {
      sending.current = false
      setPending(false)
    }
  }

  return <div className="cfg-action">
    <div className="cfg-controls">
      <div className="cart-quantity-control">
        <button type="button" aria-label="Sumažinti kiekį" disabled={pending || quantity <= 1}
          onClick={() => change(String(Math.max(1, Math.ceil(quantity) - 1)))}>−</button>
        <input type="number" min="1" max="100" step="1" value={input} disabled={pending}
          aria-label={'Kiekis – ' + build.title} onChange={event => change(event.target.value)} />
        <button type="button" aria-label="Padidinti kiekį" disabled={pending || quantity >= 100}
          onClick={() => change(String(Math.max(1, Math.floor(quantity) + 1)))}>+</button>
      </div>
      <button type="button" className="primary-button" disabled={pending || invalid}
        onClick={add}>{pending ? 'Dedama…' : 'Į krepšelį'}</button>
    </div>
    {invalid ? <small role="alert" className="cfg-warning">Įveskite sveiką skaičių nuo 1 iki 100.</small>
      : notice && <small role={notice.error ? 'alert' : 'status'} className={notice.error ? 'cfg-warning' : 'cfg-success'}>
        {notice.message} {!notice.error && <Link to="/cart">Peržiūrėti krepšelį</Link>}
      </small>}
  </div>
}
