const API_URL = '/api/orders'

function getUserErrorMessage(path, status, method) {
  if (status === 401) return 'Prisijungimo laikas baigėsi. Prisijunkite iš naujo.'
  if (status === 403) return 'Šio veiksmo atlikti negalima.'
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
    if (error.name === 'AbortError') throw error
    throw new Error('Nepavyko atlikti veiksmo. Patikrinkite interneto ryšį ir bandykite dar kartą.', { cause: error })
  }

  if (!response.ok) {
    const error = new Error(getUserErrorMessage(path, response.status, options.method))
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

function getCartPart(partId, quantity, signal) {
  const query = new URLSearchParams({ quantity: String(quantity) })
  return request(`/parts/${encodeURIComponent(partId)}?${query}`, { signal })
}

function getCartConfiguration(configurationId, quantity, signal) {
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

export async function getQuote(item, signal) {
  const fetchQuote = item.type === 'configuration' ? getCartConfiguration : getCartPart
  const quote = await fetchQuote(item.id, item.quantity, signal)
  if (!quote || quote.id !== item.id || quote.type !== item.type || quote.quantity !== item.quantity ||
      !Number.isFinite(quote.productSum) || !Number.isFinite(quote.discount) ||
      (item.type === 'part' && !Number.isInteger(quote.stockQuantity))) {
    throw new Error('Nepavyko patikrinti prekės kainos ir likučio.')
  }
  return quote
}
