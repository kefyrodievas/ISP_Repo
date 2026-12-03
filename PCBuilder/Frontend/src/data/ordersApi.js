
const API_URL = '/api/orders'

function getUserErrorMessage(path, status, method) {
  if (status === 401) return 'Prisijungimo laikas baigėsi. Prisijunkite iš naujo.'
  if (status === 403) return 'Šio veiksmo atlikti negalima.'

  if (path.endsWith('/cancel')) {
    return 'Užsakymo atšaukti nepavyko. Bandykite dar kartą vėliau.'
  }
  if (path.endsWith('/payment')) {
    if (status === 404) return 'Užsakymas nerastas arba jo apmokėti negalima.'
    if (status === 400) return 'Netinkami apmokėjimo duomenys. Patikrinkite įvestą informaciją.'
    return status === 409
      ? 'Šio užsakymo apmokėti nebegalima.'
      : 'Apmokėjimo atlikti nepavyko. Patikrinkite duomenis ir bandykite dar kartą.'
  }
  if (path.startsWith('/parts/')) {
    return 'Prekės informacijos rasti nepavyko. Bandykite dar kartą.'
  }
  if (path.startsWith('/configurations/')) {
    return 'Komplektacijos informacijos rasti nepavyko. Bandykite dar kartą.'
  }
  if (method === 'POST' && path === '') {
    return 'Užsakymo sukurti nepavyko. Patikrinkite prekės prieinamumą ir bandykite dar kartą.'
  }

  if (status === 404) return 'Užsakymas nerastas arba jo peržiūrėti negalima.'
  if (status === 400) return 'Patikrinkite įvestus duomenis ir bandykite dar kartą.'
  return 'Nepavyko atlikti veiksmo. Bandykite dar kartą vėliau.'
}

async function request(path, options = {}) {
  let response

  try {
    response = await fetch(`${API_URL}${path}`, options)
  } catch (error) {
    if (error.name === 'AbortError') {
      throw error
    }

    throw new Error('Nepavyko atlikti veiksmo. Patikrinkite interneto ryšį ir bandykite dar kartą.', { cause: error })
  }

  if (!response.ok) {
    const message = getUserErrorMessage(path, response.status, options.method)

    const error = new Error(message)
    error.status = response.status
    throw error
  }

  if ((response.headers.get('content-type') || '').includes('json')) {
    try {
      return await response.json()
    } catch (error) {
      throw new Error('Nepavyko gauti užsakymo informacijos. Bandykite dar kartą.', { cause: error })
    }
  }

  return null
}

export function getOrders(signal) {
  return request('', { signal })
}

export function getOrder(id, signal) {
  return request(`/${encodeURIComponent(id)}`, { signal })
}

export function getCartPart(partId, quantity, signal) {
  const query = new URLSearchParams({ quantity: String(quantity) })
  return request(`/parts/${encodeURIComponent(partId)}?${query}`, { signal })
}

export function getCartConfiguration(configurationId, quantity, signal) {
  const query = new URLSearchParams({ quantity: String(quantity) })
  return request(`/configurations/${encodeURIComponent(configurationId)}?${query}`, { signal })
}

export function createOrder(items) {
  return request('', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ items }),
  }).then((order) => {
    if (!order?.id) {
      throw new Error('Užsakymo sukurti nepavyko. Bandykite dar kartą.')
    }
    return order
  })
}

export function processPayment(id, paymentDetails) {
  return request(`/${encodeURIComponent(id)}/payment`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(paymentDetails),
  })
}

export function cancelOrder(id) {
  return request(`/${encodeURIComponent(id)}/cancel`, {
    method: 'POST',
  })
}

export function formatOrderDate(value) {
  if (!value) return ''

  const date = new Date(value)
  return Number.isNaN(date.getTime())
    ? value
    : new Intl.DateTimeFormat('lt-LT', {
      dateStyle: 'medium',
      timeStyle: 'short',
    }).format(date)
}
