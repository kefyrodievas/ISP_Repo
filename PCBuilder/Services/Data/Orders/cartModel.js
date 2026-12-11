import { computerParts } from '../Shared/mockData'

const CART_KEY = 'pcbuilder-demo-cart'
const PREVIOUS_CART_KEY = 'pcbuilder-cart'
const VALID_TYPES = new Set(['part', 'configuration'])

function parseEntry(value) {
  try {
    const saved = JSON.parse(value)
    const item = Array.isArray(saved?.items)
      ? saved.items[0]
      : saved?.partId && saved?.quantity
        ? { type: 'part', id: saved.partId, quantity: saved.quantity }
        : saved

    const type = item?.type || 'part'
    const id = Number(item?.id ?? item?.partId)
    const quantity = Number(item?.quantity)
    if (!VALID_TYPES.has(type) || !Number.isInteger(id) || id < 1 ||
        !Number.isInteger(quantity) || quantity < 1 || quantity > 100) {
      return null
    }

    return { type, id, quantity }
  } catch {
    return null
  }
}

function readEntry() {
  try {
    const oldEntry = sessionStorage.getItem(CART_KEY)
    if (oldEntry !== null) return parseEntry(oldEntry)
    return parseEntry(sessionStorage.getItem(PREVIOUS_CART_KEY))
  } catch {
    return null
  }
}

export function saveCartItem(type, id, quantity = 1) {
  const parsedId = Number(id)
  const parsedQuantity = Number(quantity)
  if (!VALID_TYPES.has(type) || !Number.isInteger(parsedId) || parsedId < 1 ||
      !Number.isInteger(parsedQuantity) || parsedQuantity < 1 || parsedQuantity > 100) {
    return
  }

  const entry = type === 'part'
    ? { partId: parsedId, quantity: parsedQuantity }
    : { type, id: parsedId, quantity: parsedQuantity }
  sessionStorage.setItem(CART_KEY, JSON.stringify(entry))
  sessionStorage.removeItem(PREVIOUS_CART_KEY)
}

export function saveCart(partId, quantity) {
  saveCartItem('part', partId, quantity)
}

export function removeCart() {
  sessionStorage.removeItem(CART_KEY)
  sessionStorage.removeItem(PREVIOUS_CART_KEY)
}

export function getCart() {
  const entry = readEntry()
  if (!entry) return null

  const part = entry.type === 'part'
    ? computerParts.find((item) => item.id === entry.id) || null
    : null

  return { ...entry, part }
}
