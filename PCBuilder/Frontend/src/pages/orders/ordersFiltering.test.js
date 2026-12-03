import assert from 'node:assert/strict'
import test from 'node:test'
import { filterAndSortOrders, parsePrice, validateOrderFilters } from './ordersFiltering.js'

const orders = [
  { id: 12, creationDate: '2026-12-03T23:59:59', status: 'Sumokėtas', productSum: 139.99, discount: 7 },
  { id: 7, creationDate: '2026-10-15T11:45:00', status: 'Atšauktas', productSum: 899, discount: 89.9 },
  { id: 13, creationDate: '2026-12-03T12:00:00', status: 'Pristatytas', productSum: 139.99, discount: 7 },
  { id: 11, creationDate: '2026-12-01T10:00:00', status: 'Atšauktas', productSum: 139.99, discount: 7 },
  { id: 14, creationDate: '2026-12-02T13:00:00', status: 'Nesumokėtas', productSum: 300.5, discount: 50 },
]

const dateRanges = [
  { dateFrom: '', dateTo: '' },
  { dateFrom: '2026-12-02', dateTo: '' },
  { dateFrom: '', dateTo: '2026-12-02' },
  { dateFrom: '2026-12-02', dateTo: '2026-12-03' },
  { dateFrom: '2026-11-01', dateTo: '2026-11-15' },
]

const priceRanges = [
  { minPrice: '', maxPrice: '' },
  { minPrice: '132.99', maxPrice: '' },
  { minPrice: '', maxPrice: '132,99' },
  { minPrice: '132,99', maxPrice: '132.99' },
  { minPrice: '200', maxPrice: '300' },
]

const statuses = ['', 'Nesumokėtas', 'Sumokėtas', 'Pristatytas', 'Atšauktas']
const sortFields = ['date', 'price', 'status']
const directions = ['asc', 'desc']

function expectedOrders(filters, sortBy, sortDirection) {
  const from = filters.dateFrom ? new Date(`${filters.dateFrom}T00:00:00`) : null
  const toExclusive = filters.dateTo ? new Date(`${filters.dateTo}T00:00:00`) : null
  if (toExclusive) toExclusive.setDate(toExclusive.getDate() + 1)
  const min = filters.minPrice === '' ? null : Math.round(Number(filters.minPrice.replace(',', '.')) * 100)
  const max = filters.maxPrice === '' ? null : Math.round(Number(filters.maxPrice.replace(',', '.')) * 100)

  return orders
    .filter((order) => {
      const created = new Date(order.creationDate)
      const total = Math.round((order.productSum - order.discount) * 100)
      if (from && created < from) return false
      if (toExclusive && created >= toExclusive) return false
      if (filters.status && order.status !== filters.status) return false
      if (min !== null && total < min) return false
      if (max !== null && total > max) return false
      return true
    })
    .map((order, index) => ({ order, index }))
    .sort((left, right) => {
      const a = left.order
      const b = right.order
      let comparison = 0
      if (sortBy === 'date') comparison = new Date(a.creationDate) - new Date(b.creationDate)
      if (sortBy === 'price') comparison = (a.productSum - a.discount) - (b.productSum - b.discount)
      if (sortBy === 'status') comparison = a.status.localeCompare(b.status, 'lt')
      if (comparison === 0) return left.index - right.index
      return comparison * (sortDirection === 'asc' ? 1 : -1)
    })
    .map(({ order }) => order.id)
}

test('all date, price, status, sort-field and sort-direction combinations', () => {
  let combinationCount = 0

  for (const dates of dateRanges) {
    for (const prices of priceRanges) {
      for (const status of statuses) {
        for (const sortBy of sortFields) {
          for (const sortDirection of directions) {
            const filters = { ...dates, ...prices, status }
            const actualIds = filterAndSortOrders(orders, filters, sortBy, sortDirection).map((order) => order.id)
            const expectedIds = expectedOrders(filters, sortBy, sortDirection)
            assert.deepEqual(actualIds, expectedIds, JSON.stringify({ filters, sortBy, sortDirection }))
            combinationCount += 1
          }
        }
      }
    }
  }

  assert.equal(combinationCount, 750)
})

test('accepts either or neither price bound, decimal commas, and inclusive endpoints', () => {
  for (const filters of [
    { dateFrom: '', dateTo: '', status: '', minPrice: '132.99', maxPrice: '' },
    { dateFrom: '', dateTo: '', status: '', minPrice: '', maxPrice: '132,99' },
    { dateFrom: '', dateTo: '', status: '', minPrice: '', maxPrice: '' },
  ]) {
    assert.equal(validateOrderFilters(filters), '')
  }

  assert.equal(parsePrice('132,99'), 132.99)
  assert.deepEqual(
    filterAndSortOrders(orders, {
      dateFrom: '2026-12-03', dateTo: '2026-12-03', status: '', minPrice: '132.99', maxPrice: '132.99',
    }, 'date', 'asc').map((order) => order.id),
    [13, 12]
  )
})

test('rejects reversed date and price bounds', () => {
  assert.ok(validateOrderFilters({ dateFrom: '2026-12-04', dateTo: '2026-12-03', minPrice: '', maxPrice: '', status: '' }))
  assert.ok(validateOrderFilters({ dateFrom: '', dateTo: '', minPrice: '300', maxPrice: '200', status: '' }))
})
