import { useState } from 'react'
import { apiPost } from '../../Services/Api/Shared/apiClient'
import { toDateInput } from '../../Services/Utilities/Shared/format'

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
      const url = `/api/administration/accounts/${account.id}`
      const result = account.isBlocked
        ? await apiPost(`${url}/activate`, { notify })
        : await apiPost(`${url}/block`, {
            reason,
            endDate: endDate || null,
            notify,
          })
      onDone(result.message)
    } catch (requestError) {
      setError(requestError.message)
      setSaving(false)
    }
  }

  return (
    <div className="modal-overlay">
      <div className="modal" role="dialog" aria-modal="true" aria-labelledby="status-title">
        <h2 id="status-title">{account.isBlocked ? 'Aktyvuoti paskyrą?' : 'Užblokuoti paskyrą'}</h2>
        <p>
          {account.username} – {account.firstName} {account.lastName} ({account.email})
        </p>

        <form onSubmit={handleSubmit}>
          {!account.isBlocked && (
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
              className={account.isBlocked ? 'primary-button' : 'danger-button'}
              disabled={saving}
            >
              {account.isBlocked ? 'Aktyvuoti' : 'Užblokuoti'}
            </button>
          </div>
        </form>
      </div>
    </div>
  )
}

export default StatusModal
