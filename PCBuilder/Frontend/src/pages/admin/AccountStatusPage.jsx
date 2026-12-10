import { useEffect, useMemo, useState } from 'react'
import { useAuth } from '../../auth/shared'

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

function getAccounts(signal) {
  return request('', { signal })
}

function blockAccount(accountId, data) {
  return request(`/${encodeURIComponent(accountId)}/block`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(data),
  })
}

function activateAccount(accountId) {
  return request(`/${encodeURIComponent(accountId)}/activate`, {
    method: 'POST',
  })
}

function getToday() {
  return new Date().toISOString().slice(0, 10)
}

function formatDate(value) {
  if (!value) return ''
  const date = new Date(value)
  return Number.isNaN(date.getTime())
    ? value
    : new Intl.DateTimeFormat('lt-LT').format(date)
}

function BlockModal({ account, onConfirm, onCancel, isSubmitting }) {
  const [reason, setReason] = useState('')
  const [endDate, setEndDate] = useState('')

  function HandleSubmit(event) {
    event.preventDefault()
    onConfirm({
      reason,
      endDate: endDate ? `${endDate}T23:59:59Z` : null,
    })
  }

  return (
    <div className="modal-overlay">
      <div className="modal">
        <h2>Užblokuoti paskyrą</h2>
        <p>
          {account.firstName} {account.lastName} ({account.email})
        </p>

        <form onSubmit={HandleSubmit}>
          <div className="modal-field">
            <label htmlFor="reason">Priežastis</label>
            <textarea
              id="reason"
              rows={3}
              maxLength={200}
              required
              value={reason}
              onChange={(event) => setReason(event.target.value)}
            />
          </div>

          <div className="modal-field">
            <label htmlFor="endDate">
              Blokavimo pabaigos data <span>(neprivaloma, neribotam laikui – palikti tuščią)</span>
            </label>
            <input
              id="endDate"
              type="date"
              min={getToday()}
              value={endDate}
              onChange={(event) => setEndDate(event.target.value)}
            />
          </div>

          <div className="modal-actions">
            <button type="button" className="secondary-button" onClick={onCancel}>
              Atšaukti
            </button>
            <button type="submit" className="danger-button" disabled={isSubmitting}>
              {isSubmitting ? 'Blokuojama...' : 'Užblokuoti'}
            </button>
          </div>
        </form>
      </div>
    </div>
  )
}

function AccountStatusPage() {
  const { user } = useAuth()
  const [accountList, setAccountList] = useState([])
  const [search, setSearch] = useState('')
  const [selectedAccount, setSelectedAccount] = useState(null)
  const [message, setMessage] = useState('')
  const [errorMessage, setErrorMessage] = useState('')
  const [isLoading, setIsLoading] = useState(true)
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [reloadVersion, setReloadVersion] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    getAccounts(controller.signal)
      .then(setAccountList)
      .catch((error) => {
        if (!controller.signal.aborted) {
          setErrorMessage(error instanceof Error ? error.message : 'Paskyrų įkelti nepavyko.')
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) setIsLoading(false)
      })

    return () => controller.abort()
  }, [reloadVersion])

  const filteredAccounts = useMemo(() => {
    const normalizedSearch = search.trim().toLocaleLowerCase('lt')
    if (!normalizedSearch) return accountList

    return accountList.filter((account) => {
      const fullName = `${account.firstName} ${account.lastName}`.toLocaleLowerCase('lt')
      return fullName.includes(normalizedSearch) ||
        account.username.toLocaleLowerCase('lt').includes(normalizedSearch) ||
        account.email.toLocaleLowerCase('lt').includes(normalizedSearch)
    })
  }, [accountList, search])

  async function HandleBlock(data) {
    setIsSubmitting(true)
    setErrorMessage('')
    try {
      await blockAccount(selectedAccount.id, data)
      setSelectedAccount(null)
      setMessage('Paskyra užblokuota.')
      setReloadVersion((version) => version + 1)
    } catch (error) {
      setErrorMessage(error instanceof Error ? error.message : 'Paskyros užblokuoti nepavyko.')
    } finally {
      setIsSubmitting(false)
    }
  }

  async function HandleActivate(accountId) {
    setErrorMessage('')
    try {
      await activateAccount(accountId)
      setMessage('Paskyra aktyvuota.')
      setReloadVersion((version) => version + 1)
    } catch (error) {
      setErrorMessage(error instanceof Error ? error.message : 'Paskyros aktyvuoti nepavyko.')
    }
  }

  return (
    <section className="admin-page">
      <div className="page-heading">
        <h1>Paskyros</h1>
        <p>Peržiūrėkite duomenų bazės paskyras ir keiskite jų būseną.</p>
      </div>

      {message && <div className="admin-success-banner">{message}</div>}
      {errorMessage && <p role="alert" className="catalog-error">{errorMessage}</p>}

      <div className="admin-toolbar">
        <input
          type="text"
          className="admin-search"
          placeholder="Paieška pagal vardą, slapyvardį arba el. paštą"
          value={search}
          onChange={(event) => setSearch(event.target.value)}
        />
      </div>

      <div className="admin-table-container">
        <table className="admin-table">
          <thead>
            <tr>
              <th>Vardas</th>
              <th>El. paštas</th>
              <th>Rolė</th>
              <th>Registracijos data</th>
              <th>Būsena</th>
              <th></th>
            </tr>
          </thead>
          <tbody>
            {isLoading ? (
              <tr><td colSpan={6} className="admin-table-empty">Kraunamos paskyros...</td></tr>
            ) : filteredAccounts.map((account) => (
              <tr key={account.id}>
                <td>{account.firstName} {account.lastName} ({account.username})</td>
                <td>{account.email}</td>
                <td>{account.role}</td>
                <td>{formatDate(account.registrationDate)}</td>
                <td>
                  {account.isBlocked ? (
                    <span
                      className="status-badge status-badge-blocked"
                      title={account.blockReason || ''}
                    >
                      Užblokuota
                    </span>
                  ) : (
                    <span className="status-badge status-badge-active">Aktyvi</span>
                  )}
                </td>
                <td>
                  <div className="admin-table-actions">
                    {account.id === user.id ? (
                      <span>Jūsų paskyra</span>
                    ) : account.isBlocked ? (
                      <button
                        type="button"
                        className="admin-table-button"
                        onClick={() => HandleActivate(account.id)}
                      >
                        Aktyvuoti
                      </button>
                    ) : (
                      <button
                        type="button"
                        className="admin-table-button admin-table-button-danger"
                        onClick={() => setSelectedAccount(account)}
                      >
                        Užblokuoti
                      </button>
                    )}
                  </div>
                </td>
              </tr>
            ))}

            {!isLoading && filteredAccounts.length === 0 && (
              <tr>
                <td colSpan={6} className="admin-table-empty">
                  Paskyrų pagal pasirinktus kriterijus nerasta.
                </td>
              </tr>
            )}
          </tbody>
        </table>
      </div>

      {selectedAccount && (
        <BlockModal
          account={selectedAccount}
          onConfirm={HandleBlock}
          onCancel={() => setSelectedAccount(null)}
          isSubmitting={isSubmitting}
        />
      )}
    </section>
  )
}

export default AccountStatusPage
