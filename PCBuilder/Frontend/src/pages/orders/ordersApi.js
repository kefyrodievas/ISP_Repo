const API_URL = '/api/orders'

function getOrderErrorMessage(status) {
  if (status === 401) return 'Prisijungimo laikas baigėsi. Prisijunkite iš naujo.'
  if (status === 403) return 'Šio veiksmo atlikti negalima.'
  if (status === 404) return 'Užsakymas nerastas arba jo peržiūrėti negalima.'
  if (status === 400) return 'Patikrinkite įvestus duomenis ir bandykite dar kartą.'
  return 'Nepavyko atlikti veiksmo. Bandykite dar kartą vėliau.'
}

function getActionErrorMessage(path, status, method) {
  if (status === 401) return 'Prisijungimo laikas baigėsi. Prisijunkite iš naujo.'
  if (status === 403) return 'Šio veiksmo atlikti negalima.'
  if (path.endsWith('/payment')) {
    if (status === 404) return 'Užsakymas nerastas arba jo apmokėti negalima.'
    if (status === 400) return 'Netinkami apmokėjimo duomenys. Patikrinkite įvestą informaciją.'
    return status === 409
      ? 'Šio užsakymo apmokėti nebegalima.'
      : 'Apmokėjimo atlikti nepavyko. Patikrinkite duomenis ir bandykite dar kartą.'
  }
  if (path.endsWith('/cancel')) {
    return 'Užsakymo atšaukti nepavyko. Bandykite dar kartą vėliau.'
  }
  if (status === 404) return 'Užsakymas nerastas arba jo peržiūrėti negalima.'
  if (status === 400) return 'Patikrinkite įvestus duomenis ir bandykite dar kartą.'
  if (method === 'POST') return 'Nepavyko atlikti veiksmo. Bandykite dar kartą vėliau.'
  return 'Nepavyko atlikti veiksmo. Bandykite dar kartą vėliau.'
}

async function request(path, options = {}, getErrorMessage = getOrderErrorMessage) {
  let response
  try {
    response = await fetch(`${API_URL}${path}`, options)
  } catch (error) {
    if (error.name === 'AbortError') throw error
    throw new Error(
      'Nepavyko atlikti veiksmo. Patikrinkite interneto ryšį ir bandykite dar kartą.',
      { cause: error }
    )
  }

  if (!response.ok) {
    const error = new Error(
      getErrorMessage(response.status, options.method, path)
    )
    error.status = response.status
    throw error
  }

  if ((response.headers.get('content-type') || '').includes('json')) {
    try {
      return await response.json()
    } catch (error) {
      throw new Error(
        'Nepavyko gauti užsakymo informacijos. Bandykite dar kartą.',
        { cause: error }
      )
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

export function cancelOrder(id) {
  const path = `/${encodeURIComponent(id)}/cancel`
  return request(path, { method: 'POST' }, (status, method, requestPath) =>
    getActionErrorMessage(requestPath, status, method))
}

export function processPayment(id, paymentDetails) {
  const path = `/${encodeURIComponent(id)}/payment`
  return request(path, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(paymentDetails),
  }, (status, method, requestPath) =>
    getActionErrorMessage(requestPath, status, method))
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
