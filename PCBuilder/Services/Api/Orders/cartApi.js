import { apiRequest } from '../Shared/apiClient'

const path = '/api/orders/cart'
const requests = new Map()

export function getQuantities(buyerId) {
  if (!requests.has(buyerId)) {
    const request = apiRequest(path + '/quantities').finally(() => {
      if (requests.get(buyerId) === request) requests.delete(buyerId)
    })
    requests.set(buyerId, request)
  }
  return requests.get(buyerId)
}

export function addPart(id, quantity) {
  return apiRequest(path + '/items', {
    method: 'POST',
    body: JSON.stringify({ type: 'part', id, quantity }),
  })
}

export function getCart(signal) {
  return apiRequest(path, { signal })
}

export function removeLine(line, version) {
  return apiRequest(path + '/items/' + line.type + '/' + line.lineId + '?version=' + encodeURIComponent(version), {
    method: 'DELETE',
  })
}

export function checkout(cart) {
  return apiRequest(path + '/checkout', {
    method: 'POST',
    body: JSON.stringify({ cartId: cart.id, version: cart.version }),
  })
}

export function addConfiguration(id, quantity) {
  return apiRequest(path + '/items', {
    method: 'POST',
    body: JSON.stringify({ type: 'configuration', id, quantity }),
  })
}
