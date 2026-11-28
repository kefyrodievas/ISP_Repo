const STORAGE_KEY = 'pcbuilder-demo-addresses'

function getAddresses() {
  try {
    const addresses = JSON.parse(sessionStorage.getItem(STORAGE_KEY))
    return Array.isArray(addresses) ? addresses : []
  } catch {
    return []
  }
}

export function saveAddress(address) {
  const addresses = getAddresses()
  const id = Math.max(0, ...addresses.map((item) => Number(item.id) || 0)) + 1
  const savedAddress = { id, ...address }

  addresses.push(savedAddress)
  sessionStorage.setItem(STORAGE_KEY, JSON.stringify(addresses))

  return id
}

export function getAddress(id) {
  return getAddresses().find((address) => address.id === Number(id)) || null
}
