import { useState } from 'react'
import { apiPost, useApi } from '../../api/apiClient'
import { formatDate, toDateInput } from '../../api/format'
import AdminTabs from './AdminTabs'
import ApiMessage from '../../components/common/ApiMessage'

function getTomorrow() {
  const date = new Date()
  date.setDate(date.getDate() + 1)
  return toDateInput(date)
}

function StatusModal({ account, onDone, onCancel }) {
  const [reason, setReason] = useState('')
  const [endDate, setEndDate] = useState('')
  const [notify, setNotify] = useState(true)
  const [error, setError] = useState('')
  const [saving, setSaving] = useState(false)

  async function handleSubmit(event) {
    event.preventDefault()
    setError('')
    setSaving(true)

    try {
      const url = `/api/administravimas/paskyros/${account.id}`
      const result = account.uzblokuota
        ? await apiPost(`${url}/aktyvuoti`, { informuoti: notify })
        : await apiPost(`${url}/blokuoti`, {
            priezastis: reason,
            pabaigosData: endDate || null,
            informuoti: notify,
          })
      onDone(result.pranesimas)
    } catch (requestError) {
      setError(requestError.message)
      setSaving(false)
    }
  }

  return (
    <div className="modal-overlay">
      <div className="modal" role="dialog" aria-modal="true" aria-labelledby="status-title">
        <h2 id="status-title">{account.uzblokuota ? 'Aktyvuoti paskyrą?' : 'Užblokuoti paskyrą'}</h2>
        <p>
          {account.slapyvardis} – {account.vardas} {account.pavarde} ({account.elPastas})
        </p>

        <form onSubmit={handleSubmit}>
          {!account.uzblokuota && (
            <>
              <div className="modal-field">
                <label htmlFor="reason">Priežastis</label>
                <textarea
                  id="reason"
                  rows={3}
                  required
                  maxLength={200}
                  value={reason}
                  onChange={(event) => setReason(event.target.value)}
                />
              </div>

              <div className="modal-field">
                <label htmlFor="endDate">Blokavimo pabaigos data</label>
                <input
                  id="endDate"
                  type="date"
                  required
                  min={getTomorrow()}
                  value={endDate}
                  onChange={(event) => setEndDate(event.target.value)}
                />
              </div>
            </>
          )}

          <label className="modal-checkbox">
            <input
              type="checkbox"
              checked={notify}
              onChange={(event) => setNotify(event.target.checked)}
            />
            Informuoti naudotoją
          </label>

          {error && <p className="modal-error" role="alert">{error}</p>}

          <div className="modal-actions">
            <button type="button" className="secondary-button" onClick={onCancel} disabled={saving}>
              Atšaukti
            </button>
            <button
              type="submit"
              className={account.uzblokuota ? 'primary-button' : 'danger-button'}
              disabled={saving}
            >
              {account.uzblokuota ? 'Aktyvuoti' : 'Užblokuoti'}
            </button>
          </div>
        </form>
      </div>
    </div>
  )
}

function AccountStatusBadge({ account }) {
  if (!account.uzblokuota) {
    return <span className="status-badge status-badge-active">Aktyvi</span>
  }

  return (
    <span className="status-badge status-badge-blocked">
      {account.blokavimoPabaiga ? `Užblokuota iki ${formatDate(account.blokavimoPabaiga)}` : 'Užblokuota'}
    </span>
  )
}

function AccountStatusPage() {
  const [search, setSearch] = useState('')
  const [selectedAccount, setSelectedAccount] = useState(null)
  const [message, setMessage] = useState('')

  const phrase = search.trim()
  const { data, error, loading, reload } = useApi(
    `/api/administravimas/paskyros${phrase ? `?paieska=${encodeURIComponent(phrase)}` : ''}`
  )

  function handleDone(text) {
    setSelectedAccount(null)
    setMessage(text)
    reload()
  }

  function handleSelect(account) {
    setMessage('')
    setSelectedAccount(account)
  }

  return (
    <section className="admin-page">
      <div className="page-heading">
        <h1>Paskyros</h1>
        <p>Peržiūrėkite naudotojų paskyras ir keiskite jų būseną.</p>
      </div>

      <AdminTabs active="accounts" />

      {message && <div className="admin-success-banner" role="status">{message}</div>}

      <div className="admin-toolbar">
        <input
          type="text"
          className="admin-search"
          aria-label="Paskyrų paieška"
          placeholder="Slapyvardis, vardas arba el. paštas"
          value={search}
          onChange={(event) => setSearch(event.target.value)}
        />
      </div>

      {error || !data ? (
        <ApiMessage error={loading ? null : error} onRetry={reload} />
      ) : (
        <div className="admin-table-container">
          <table className="admin-table">
            <thead>
              <tr>
                <th>Slapyvardis</th>
                <th>Vardas, pavardė</th>
                <th>El. paštas</th>
                <th>Rolė</th>
                <th>Registracijos data</th>
                <th>Būsena</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {data.map((account) => (
                <tr key={account.id}>
                  <td>{account.slapyvardis}</td>
                  <td>
                    {account.vardas} {account.pavarde}
                  </td>
                  <td>{account.elPastas}</td>
                  <td>{account.role}</td>
                  <td>{formatDate(account.registracijosData)}</td>
                  <td>
                    <AccountStatusBadge account={account} />
                  </td>
                  <td>
                    <button
                      type="button"
                      className={`admin-table-button${account.uzblokuota ? '' : ' admin-table-button-danger'}`}
                      onClick={() => handleSelect(account)}
                    >
                      {account.uzblokuota ? 'Aktyvuoti' : 'Užblokuoti'}
                    </button>
                  </td>
                </tr>
              ))}

              {data.length === 0 && (
                <tr>
                  <td colSpan={7} className="admin-table-empty">
                    Paskyrų nerasta.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      )}

      {selectedAccount && (
        <StatusModal
          account={selectedAccount}
          onDone={handleDone}
          onCancel={() => setSelectedAccount(null)}
        />
      )}
    </section>
  )
}

export default AccountStatusPage
