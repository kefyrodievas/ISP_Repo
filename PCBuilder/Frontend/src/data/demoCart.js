const CART_KEY = 'pcbuilder-demo-cart'

export function saveCart(partId, quantity) {
  sessionStorage.setItem(CART_KEY, JSON.stringify({ partId, quantity }))
}

export function removeCart() {
  sessionStorage.removeItem(CART_KEY)
}

export function getCart() {
  try {
    const entry = JSON.parse(sessionStorage.getItem(CART_KEY))
    const partId = Number(entry?.partId)
    const quantity = Number(entry?.quantity)

    if (
      !Number.isInteger(partId) ||
      partId < 1 ||
      !Number.isInteger(quantity) ||
      quantity < 1
    ) {
      return null
    }

    return { partId, quantity }
  } catch {
    return null
  }
}