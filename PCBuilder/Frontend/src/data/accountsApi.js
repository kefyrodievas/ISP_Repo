const API_URL = '/api/admin/accounts'

async function request(path, options = {}) {
  const response = await fetch(`${API_URL}${path}`, options)
  const contentType = response.headers.get('content-type') || ''
  const body = contentType.includes('json') ? await response.json() : null

  if (!response.ok) {
    const error = new Error(
      body?.detail ||
      body?.title ||
      'Paskyrų užklausos įvykdyti nepavyko.'
    )
    error.status = response.status
    throw error
  }

  return body
}

export function getAccounts(signal) {
  return request('', { signal })
}

export function blockAccount(accountId, data) {
  return request(`/${encodeURIComponent(accountId)}/block`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(data),
  })
}

export function activateAccount(accountId) {
  return request(`/${encodeURIComponent(accountId)}/activate`, {
    method: 'POST',
  })
}
