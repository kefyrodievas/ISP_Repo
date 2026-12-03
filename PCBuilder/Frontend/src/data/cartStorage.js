const CART_KEY = 'pcbuilder-cart'
const LEGACY_CART_KEY = 'pcbuilder-demo-cart'
const VALID_TYPES = new Set(['part', 'configuration'])

function readItems() {
  try {
    const savedValue = sessionStorage.getItem(CART_KEY) ?? sessionStorage.getItem(LEGACY_CART_KEY)
    const saved = JSON.parse(savedValue)
    const rawItems = Array.isArray(saved?.items)
      ? saved.items
      : saved?.partId && saved?.quantity
        ? [{ type: 'part', id: saved.partId, quantity: saved.quantity }]
        : []

    return rawItems
      .map((item) => ({
        type: item?.type,
        id: Number(item?.id),
        quantity: Number(item?.quantity),
      }))
      .filter((item) => VALID_TYPES.has(item.type) &&
        Number.isInteger(item.id) && item.id > 0 &&
        Number.isInteger(item.quantity) && item.quantity > 0 && item.quantity <= 100)
  } catch {
    return []
  }
}

function writeItems(items) {
  sessionStorage.removeItem(LEGACY_CART_KEY)
  if (items.length === 0) {
    sessionStorage.removeItem(CART_KEY)
    return
  }
  sessionStorage.setItem(CART_KEY, JSON.stringify({ items }))
}

export function saveCartItem(type, id, quantity = 1) {
  if (!VALID_TYPES.has(type) || !Number.isInteger(Number(id)) || Number(id) < 1) return
  const parsedQuantity = Number(quantity)
  if (!Number.isInteger(parsedQuantity) || parsedQuantity < 1) return

  const items = readItems()
  const existing = items.find((item) => item.type === type && item.id === Number(id))
  if (existing) {
    existing.quantity = Math.min(100, existing.quantity + parsedQuantity)
  } else {
    items.push({ type, id: Number(id), quantity: Math.min(100, parsedQuantity) })
  }
  writeItems(items)
}

export function saveCart(partId, quantity) {
  saveCartItem('part', Number(partId), Number(quantity))
}

export function removeCartItem(type, id) {
  writeItems(readItems().filter((item) => item.type !== type || item.id !== Number(id)))
}

export function removeCart() {
  sessionStorage.removeItem(CART_KEY)
  sessionStorage.removeItem(LEGACY_CART_KEY)
}

export function getCart() {
  const items = readItems()
  return items.length > 0 ? { items } : null
}
