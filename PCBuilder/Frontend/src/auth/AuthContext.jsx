import { useEffect, useMemo, useState } from 'react'

import { AuthContext } from './shared'
const API_URL = '/api/auth'

const FIELD_LABELS = {
  username: 'Slapyvardis',
  firstname: 'Vardas',
  lastname: 'Pavardė',
  email: 'El. paštas',
  password: 'Slaptažodis',
}

const FIELD_HINTS = {
  username: 'Slapyvardis turi būti 3–200 simbolių.',
  firstname: 'Vardas privalomas ir negali viršyti 150 simbolių.',
  lastname: 'Pavardė privaloma ir negali viršyti 150 simbolių.',
  email: 'Įveskite galiojantį el. pašto adresą (iki 300 simbolių).',
  password: 'Slaptažodis turi būti 8–256 simbolių.',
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
    const error = new Error(getErrorMessage(response, body, path))
    error.status = response.status
    throw error
  }

  return body
}

function getCurrentUser(signal) {
  return request('/me', { signal })
}

function loginAccount(credentials) {
  return request('/login', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(credentials),
  })
}

function registerAccount(account) {
  return request('/register', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(account),
  })
}

function logoutAccount() {
  return request('/logout', { method: 'POST' })
}

export function AuthProvider({ children }) {
  const [user, setUser] = useState(null)
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    let isActive = true

    getCurrentUser()
      .then((currentUser) => {
        if (isActive) {
          setUser(currentUser)
          setError('')
        }
      })
      .catch((requestError) => {
        if (!isActive) return

        if (requestError.status !== 401) {
          setError(requestError.message)
        }
      })
      .finally(() => {
        if (isActive) {
          setIsLoading(false)
        }
      })

    return () => {
      isActive = false
    }
  }, [])

  const value = useMemo(() => ({
    user,
    isLoading,
    error,
    async login(credentials) {
      const currentUser = await loginAccount(credentials)
      setError('')
      setUser(currentUser)
      return currentUser
    },
    async register(account) {
      const currentUser = await registerAccount(account)
      setError('')
      setUser(currentUser)
      return currentUser
    },
    async logout() {
      await logoutAccount()
      setUser(null)
      setError('')
    },
  }), [error, isLoading, user])

  return (
    <AuthContext.Provider value={value}>
      {isLoading
        ? <p role="status">Tikrinama paskyra...</p>
        : children}
    </AuthContext.Provider>
  )
}
