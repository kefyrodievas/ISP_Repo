export function parsePrice(value) {
  if (value.trim() === '') return null
  return Number(value.trim().replace(',', '.'))
}

export function validateOrderFilters(filters) {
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

export function getOrderTotal(order) {
  return Number(order.productSum) - Number(order.discount)
}

export function filterAndSortOrders(orders, filters, sortBy, sortDirection) {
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
