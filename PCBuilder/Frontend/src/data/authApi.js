const API_URL = '/api/auth'

const FIELD_LABELS = {
  username: 'Slapyvardis',
  firstname: 'Vardas',
  lastname: 'Pavardė',
  email: 'El. paštas',
  password: 'Slaptažodis',
  role: 'Rolė',
  currentpassword: 'Dabartinis slaptažodis',
  newpassword: 'Naujas slaptažodis',
  country: 'Šalis',
  city: 'Miestas',
  street: 'Gatvė',
  housenumber: 'Namo numeris',
  apartmentnumber: 'Buto numeris',
  postalcode: 'Pašto kodas',
}

const FIELD_HINTS = {
  username: 'Slapyvardis turi būti 3–200 simbolių.',
  firstname: 'Vardas privalomas ir negali viršyti 150 simbolių.',
  lastname: 'Pavardė privaloma ir negali viršyti 150 simbolių.',
  email: 'Įveskite galiojantį el. pašto adresą (iki 300 simbolių).',
  password: 'Slaptažodis turi būti 8–256 simbolių.',
  role: 'Pasirinkite rolę: pirkėjas arba pardavėjas.',
  currentpassword: 'Įveskite dabartinį slaptažodį.',
  newpassword: 'Naujas slaptažodis turi būti 8–256 simbolių.',
  country: 'Šalis privaloma ir negali viršyti 150 simbolių.',
  city: 'Miestas privalomas ir negali viršyti 150 simbolių.',
  street: 'Gatvė privaloma ir negali viršyti 100 simbolių.',
  housenumber: 'Namo numeris negali viršyti 10 simbolių.',
  apartmentnumber: 'Buto numeris negali viršyti 10 simbolių.',
  postalcode: 'Pašto kodas privalomas ir negali viršyti 50 simbolių.',
}

function getValidationMessage(errors) {
  return Object.entries(errors || {})
    .map(([field]) => {
      const fieldName = field.split('.').pop().toLowerCase()
      return FIELD_LABELS[fieldName]
        ? FIELD_HINTS[fieldName]
        : null
    })
    .filter(Boolean)
    .join(' ')
}

function getErrorMessage(response, body, path) {
  if (path.startsWith('/me') && response.status === 400 && body?.detail) {
    return body.detail
  }

  // ALT [paskyra užblokuota]: show the server's message, which says until when.
  if (path === '/login' && response.status === 403) {
    return body?.detail || 'Jūsų paskyra užblokuota. Susisiekite su administratoriumi.'
  }

  if (path === '/login' && (response.status === 400 || response.status === 401)) {
    return 'Neteisingas el. paštas, slapyvardis arba slaptažodis.'
  }

  if (response.status === 400) {
    return getValidationMessage(body?.errors) ||
      'Patikrinkite įvestus registracijos duomenis ir bandykite dar kartą.'
  }

  if (response.status === 409) {
    const detail = body?.detail
    if (detail === 'Šis slapyvardis jau naudojamas.' ||
        detail === 'Šis el. paštas jau užregistruotas.') {
      return detail
    }
    return 'Paskyros sukurti nepavyko. Patikrinkite duomenis ir bandykite dar kartą.'
  }

  if (response.status === 401) {
    return 'El. paštas, slapyvardis arba slaptažodis neteisingas.'
  }

  if (response.status === 403) {
    return 'Negalite atlikti šio veiksmo. Jei manote, kad tai klaida, susisiekite su administratoriumi.'
  }

  return 'Nepavyko atlikti veiksmo. Bandykite vėliau.'
}

async function request(path, options = {}) {
  let response
  try {
    response = await fetch(`${API_URL}${path}`, {
      ...options,
      credentials: 'include',
    })
  } catch (error) {
    if (error.name === 'AbortError') throw error
    throw new Error('Nepavyko atlikti veiksmo. Bandykite vėliau.', { cause: error })
  }

  const contentType = response.headers.get('content-type') || ''
  let body = null
  if (response.status !== 204 && contentType.includes('json')) {
    try {
      body = await response.json()
    } catch (error) {
      if (!(error instanceof SyntaxError)) throw error
    }
  }

  if (!response.ok) {
    const error = new Error(
      getErrorMessage(response, body, path)
    )
    error.status = response.status
    throw error
  }

  return body
}

export function getCurrentUser(signal) {
  return request('/me', { signal })
}

export function login(credentials) {
  return request('/login', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(credentials),
  })
}

export function register(account) {
  return request('/register', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(account),
  })
}

export function getProfile(signal) {
  return request('/me/profile', { signal })
}

export function getLogoutCheck() {
  return request('/logout-check')
}

export function updateProfile(profile) {
  return request('/me', {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(profile),
  })
}

export function changePassword(passwords) {
  return request('/me/password', {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(passwords),
  })
}

export function logout() {
  return request('/logout', { method: 'POST' })
}
