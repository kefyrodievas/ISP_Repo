import { useState } from 'react'
import { useApi } from '../../Services/Api/Shared/apiClient'
import { formatDate } from '../../Services/Utilities/Shared/format'
import AdminTabs from './AdminTabs'
import ApiMessage from '../Shared/ApiMessage'
import StatusModal from './AccountStatusChangePage'

function AccountStatusBadge({ account }) {
  if (!account.isBlocked) {
    return <span className="status-badge status-badge-active">Aktyvi</span>
  }

  return (
    <span className="status-badge status-badge-blocked">
      {account.blockedUntil ? `Užblokuota iki ${formatDate(account.blockedUntil)}` : 'Užblokuota'}
    </span>
  )
}

function AccountListPage() {
  const [search, setSearch] = useState('')
  const [selectedAccount, setSelectedAccount] = useState(null)
  const [message, setMessage] = useState('')

  const phrase = search.trim()
  const { data, error, loading, reload } = useApi(
    `/api/administration/accounts${phrase ? `?search=${encodeURIComponent(phrase)}` : ''}`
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
                  <td>{account.username}</td>
                  <td>
                    {account.firstName} {account.lastName}
                  </td>
                  <td>{account.email}</td>
                  <td>{account.role}</td>
                  <td>{formatDate(account.registeredAt)}</td>
                  <td>
                    <AccountStatusBadge account={account} />
                  </td>
                  <td>
                    <button
                      type="button"
                      className={`admin-table-button${account.isBlocked ? '' : ' admin-table-button-danger'}`}
                      onClick={() => handleSelect(account)}
                    >
                      {account.isBlocked ? 'Aktyvuoti' : 'Užblokuoti'}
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

export default AccountListPage
