import { useEffect, useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { formatEuro } from '../../utils/formatCurrency'

const API_URL = '/api/orders'
const emptyFilters = { dateFrom: '', dateTo: '', status: '', minPrice: '', maxPrice: '' }

function getOrdersErrorMessage(status) {
  if (status === 401) return 'Prisijungimo laikas baigėsi. Prisijunkite iš naujo.'
  if (status === 403) return 'Šio veiksmo atlikti negalima.'
  if (status === 404) return 'Užsakymas nerastas arba jo peržiūrėti negalima.'
  if (status === 400) return 'Patikrinkite įvestus duomenis ir bandykite dar kartą.'
  return 'Nepavyko atlikti veiksmo. Bandykite dar kartą vėliau.'
}

async function getOrders(signal) {
  let response
  try {
    response = await fetch(API_URL, { signal })
  } catch (error) {
    if (error.name === 'AbortError') throw error
    throw new Error('Nepavyko atlikti veiksmo. Patikrinkite interneto ryšį ir bandykite dar kartą.', { cause: error })
  }
  if (!response.ok) {
    const error = new Error(getOrdersErrorMessage(response.status))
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

function parsePrice(value) {
  if (value.trim() === '') return null
  return Number(value.trim().replace(',', '.'))
}

function validateOrderFilters(filters) {
  const minPrice = parsePrice(filters.minPrice)
  const maxPrice = parsePrice(filters.maxPrice)

  if (filters.dateFrom && filters.dateTo && filters.dateFrom > filters.dateTo) {
    return 'Netinkami filtro kriterijai. Pradžios data turi būti ankstesnė už pabaigos datą.'
  }
  if ((minPrice !== null && (!Number.isFinite(minPrice) || minPrice < 0)) ||
      (maxPrice !== null && (!Number.isFinite(maxPrice) || maxPrice < 0)) ||
      (minPrice !== null && maxPrice !== null && minPrice > maxPrice)) {
    return 'Netinkami filtro kriterijai. Patikrinkite kainos intervalą.'
  }

  return ''
}

function getOrderTotal(order) {
  return Number(order.productSum) - Number(order.discount)
}

function filterAndSortOrders(orders, filters, sortBy, sortDirection) {
  const from = filters.dateFrom ? new Date(`${filters.dateFrom}T00:00:00`) : null
  const toExclusive = filters.dateTo ? new Date(`${filters.dateTo}T00:00:00`) : null
  if (toExclusive) toExclusive.setDate(toExclusive.getDate() + 1)

  const minPrice = parsePrice(filters.minPrice)
  const maxPrice = parsePrice(filters.maxPrice)
  const minCents = minPrice === null ? null : Math.round(minPrice * 100)
  const maxCents = maxPrice === null ? null : Math.round(maxPrice * 100)

  const result = orders.filter((order) => {
    const created = new Date(order.creationDate)
    const totalCents = Math.round(getOrderTotal(order) * 100)

    if ((from || toExclusive) && Number.isNaN(created.getTime())) return false
    if (from && created < from) return false
    if (toExclusive && created >= toExclusive) return false
    if (filters.status && order.status !== filters.status) return false
    if (minCents !== null && totalCents < minCents) return false
    if (maxCents !== null && totalCents > maxCents) return false
    return true
  })

  const direction = sortDirection === 'asc' ? 1 : -1
  result.sort((a, b) => {
    let comparison = 0
    if (sortBy === 'date') comparison = new Date(a.creationDate) - new Date(b.creationDate)
    if (sortBy === 'price') comparison = getOrderTotal(a) - getOrderTotal(b)
    if (sortBy === 'status') comparison = (a.status || '').localeCompare(b.status || '', 'lt')
    return comparison * direction
  })

  return result
}

function getStatusStyle(status) {
  const normalizedStatus = status.normalize('NFD').replace(/\p{Diacritic}/gu, '').toLocaleLowerCase('lt')

  if (normalizedStatus.startsWith('nesumok')) {
    return { backgroundColor: '#fff5e5', color: '#a36c12' }
  }
  if (normalizedStatus.startsWith('sumok')) {
    return { backgroundColor: '#e8f7ed', color: '#237a44' }
  }
  if (normalizedStatus.startsWith('pristat')) {
    return { backgroundColor: '#e8f2ff', color: '#2863a6' }
  }
  if (normalizedStatus.startsWith('atsauk')) {
    return { backgroundColor: '#fdecec', color: '#b42318' }
  }

  return { backgroundColor: '#f1f4f9', color: '#687386' }
}

function OrderListPage() {
  const [orders, setOrders] = useState([])
  const [filters, setFilters] = useState(emptyFilters)
  const [appliedFilters, setAppliedFilters] = useState(emptyFilters)
  const [sortBy, setSortBy] = useState('date')
  const [sortDirection, setSortDirection] = useState('desc')
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState('')
  const [filterError, setFilterError] = useState('')

  useEffect(() => {
    const controller = new AbortController()
    getOrders(controller.signal)
      .then(setOrders)
      .catch((requestError) => {
        if (requestError.name !== 'AbortError') setError(requestError.message)
      })
      .finally(() => {
        if (!controller.signal.aborted) setIsLoading(false)
      })
    return () => controller.abort()
  }, [])

  function updateFilters(nextFilters) {
    setFilters(nextFilters)
    const validationError = validateOrderFilters(nextFilters)
    if (!validationError) {
      setAppliedFilters(nextFilters)
    }
    setFilterError(validationError)
  }

  function clearFilters() {
    const clearedFilters = { ...emptyFilters }
    setFilters(clearedFilters)
    setAppliedFilters(clearedFilters)
    setFilterError('')
  }

  const statuses = useMemo(
    () => [...new Set(orders.map((order) => order.status).filter(Boolean))].sort((a, b) => a.localeCompare(b, 'lt')),
    [orders]
  )

  const filteredOrders = useMemo(
    () => filterAndSortOrders(orders, appliedFilters, sortBy, sortDirection),
    [orders, appliedFilters, sortBy, sortDirection]
  )

  return (
    <section className="orders-page">
      <div className="order-back-row"><Link to="/" className="secondary-button">Grįžti į pagrindinį puslapį</Link></div>
      <div className="page-heading">
        <h1>Mano užsakymai</h1>
        <p>Peržiūrėkite savo užsakymus ir jų būsenas.</p>
      </div>

      <div className="catalog-layout">
       <div className="catalog-filters order-filters" style={{ paddingBottom: '36px' }}>
        <h2>Filtrai</h2>
        <div className="order-filters-grid" style={{ display: 'flex', flexDirection: 'column', gap: '18px' }}>
          <div className="catalog-filter-group">
            <label htmlFor="order-date-from">Data nuo</label>
            <input id="order-date-from" type="date" value={filters.dateFrom} onChange={(event) => updateFilters({ ...filters, dateFrom: event.target.value })} />
          </div>
          <div className="catalog-filter-group">
            <label htmlFor="order-date-to">Data iki</label>
            <input id="order-date-to" type="date" value={filters.dateTo} onChange={(event) => updateFilters({ ...filters, dateTo: event.target.value })} />
          </div>
          <div className="catalog-filter-group">
            <label htmlFor="order-status">Būsena</label>
            <select id="order-status" value={filters.status} onChange={(event) => updateFilters({ ...filters, status: event.target.value })}>
              <option value="">Visos būsenos</option>
              {statuses.map((status) => <option key={status} value={status}>{status}</option>)}
            </select>
          </div>
          <div className="catalog-filter-group">
            <label>Galutinė suma (€)</label>
            <div className="catalog-price-range">
              <input aria-label="Minimali užsakymo suma" type="text" inputMode="decimal" placeholder="Nuo" value={filters.minPrice} onChange={(event) => updateFilters({ ...filters, minPrice: event.target.value })} />
              <span>–</span>
              <input aria-label="Maksimali užsakymo suma" type="text" inputMode="decimal" placeholder="Iki" value={filters.maxPrice} onChange={(event) => updateFilters({ ...filters, maxPrice: event.target.value })} />
            </div>
          </div>
        </div>
        <div className="catalog-filter-actions order-filter-actions">
          <button type="button" className="secondary-button" onClick={clearFilters}>Išvalyti filtrą</button>
        </div>
        {filterError && <p role="alert" className="catalog-error order-filter-error">{filterError}</p>}
        <div className="catalog-filter-group">
          <label htmlFor="order-sort">Rikiuoti pagal</label>
          <select id="order-sort" value={sortBy} onChange={(event) => setSortBy(event.target.value)}>
            <option value="date">Sukūrimo datą</option>
            <option value="price">Kainą</option>
            <option value="status">Būseną</option>
          </select>
        </div>
        <div className="catalog-filter-group">
          <label htmlFor="order-sort-direction">Rikiavimo kryptis</label>
          <select id="order-sort-direction" value={sortDirection} onChange={(event) => setSortDirection(event.target.value)}>
            <option value="desc">Mažėjančiai</option>
            <option value="asc">Didėjančiai</option>
          </select>
        </div>
       </div>

       <div className="orders-table-container">
        <div className="orders-table-heading">
          <h2>Užsakymų istorija</h2>
          <span className="catalog-results-count">Rasta užsakymų: {filteredOrders.length}</span>
        </div>
        <div className="orders-table-scroll" style={{ overflowX: 'auto' }}>
          <table className="orders-table">
            <thead>
              <tr><th>Sukūrimo data</th><th>Siuntos kodas</th><th>Suma</th><th>Nuolaida</th><th>Būsena</th><th></th></tr>
            </thead>
            <tbody>
              {filteredOrders.map((order) => (
                <tr key={order.id}>
                  <td>{formatOrderDate(order.creationDate)}</td>
                  <td>{order.shipmentCode || '-'}</td>
                  <td>{formatEuro(order.productSum - order.discount)}</td>
                  <td>{formatEuro(order.discount)}</td>
                  <td><span className="order-status" style={getStatusStyle(order.status)}>{order.status}</span></td>
                  <td><Link to={`/orders/${order.id}`} className="order-details-link">Peržiūrėti</Link></td>
                </tr>
              ))}
              {!isLoading && !error && filteredOrders.length === 0 && (
                <tr><td colSpan="6">{orders.length ? 'Filtrą atitinkančių užsakymų nėra.' : 'Užsakymų dar nėra.'}</td></tr>
              )}
            </tbody>
          </table>
        </div>
        {isLoading && <p role="status">Kraunami užsakymai...</p>}
        {error && <p role="alert" className="catalog-error">{error}</p>}
       </div>
      </div>
      <div className="order-back-row"><Link to="/" className="secondary-button">Grįžti į pagrindinį puslapį</Link></div>
    </section>
  )
}

export default OrderListPage
