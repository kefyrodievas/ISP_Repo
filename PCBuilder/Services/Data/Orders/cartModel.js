const key = buyerId => 'pcbuilder-cart:' + buyerId
export const itemKey = item => item.type + ':' + item.id

export function getCart(buyerId) {
  const raw = sessionStorage.getItem(key(buyerId))
  if (!raw) return []
  try {
    const items = JSON.parse(raw)
    const seen = new Set()
    if (!Array.isArray(items)) return []
    return items.filter(item => {
      if (!['part', 'configuration'].includes(item?.type) ||
          !Number.isSafeInteger(item.id) || item.id < 1 ||
          !Number.isInteger(item.quantity) || item.quantity < 1 || item.quantity > 100 ||
          seen.has(itemKey(item))) return false
      seen.add(itemKey(item))
      return true
    })
  } catch {
    return []
  }
}

export function storeCart(buyerId, items) {
  if (items.length) sessionStorage.setItem(key(buyerId), JSON.stringify(items))
  else sessionStorage.removeItem(key(buyerId))
}

export function partQuantity(items, id) {
  return items.find(item => item.type === 'part' && item.id === id)?.quantity ?? 0
}

export function quantityError(quantity, stock, current) {
  if (!Number.isInteger(stock) || stock < 0) return 'Nepavyko nustatyti likučio.'
  if (stock === 0) return 'Šios prekės sandėlyje nebėra.'
  if (!Number.isInteger(quantity) || quantity < 1) return 'Įveskite sveiką skaičių nuo 1.'
  const limit = Math.min(stock, 100)
  if (current > stock) return `Sandėlyje liko ${stock} vnt. Patikrinkite kiekį krepšelyje.`
  if (current === limit) return `Krepšelyje jau yra maksimalus kiekis (${limit} vnt.).`
  if (quantity + current > limit) {
    return current
      ? `Krepšelyje jau yra ${current} vnt. Galite pridėti dar ${limit - current} vnt.`
      : `Galite įdėti iki ${limit} vnt.`
  }
  return ''
}

export function addPart(buyerId, id, quantity, stock) {
  const items = getCart(buyerId)
  const current = partQuantity(items, id)
  const error = quantityError(quantity, stock, current)
  if (error) throw new Error(error)
  const total = current + quantity
  if (current) items.find(item => item.type === 'part' && item.id === id).quantity = total
  else items.push({ type: 'part', id, quantity })
  storeCart(buyerId, items)
  return total
}

export function cartTotal(rows) {
  if (rows.some(row => !row.quote)) return null
  return rows.reduce((sum, { quote }) =>
    sum + Math.round(quote.productSum * 100) - Math.round(quote.discount * 100), 0) / 100
}
