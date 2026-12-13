import { useState } from 'react'
import { apiPost } from '../../Services/Api/Shared/apiClient'

const MAX_REASON_LENGTH = 200

function ReviewModal({ review, onDone, onCancel }) {
  const [reason, setReason] = useState('')
  const [error, setError] = useState('')
  const [saving, setSaving] = useState(false)

  async function handleConfirm() {
    setError('')
    setSaving(true)

    try {
      const result = await apiPost(`/api/administration/reviews/${review.id}/hide`, { reason })
      onDone(result.message)
    } catch (requestError) {
      setError(requestError.message)
      setSaving(false)
    }
  }

  return (
    <div className="modal-overlay">
      <div className="modal" role="dialog" aria-modal="true" aria-labelledby="review-title">
        <h2 id="review-title">Ar tikrai slėpti?</h2>
        <p>„{review.text}“ – komentaras nebebus matomas kitiems naudotojams.</p>

        <div className="modal-field">
          <label htmlFor="hideReason">Priežastis (neprivaloma)</label>
          <textarea
            id="hideReason"
            rows={3}
            maxLength={MAX_REASON_LENGTH}
            value={reason}
            onChange={(event) => setReason(event.target.value)}
          />
          <small>{reason.length}/{MAX_REASON_LENGTH}</small>
        </div>

        {error && <p className="modal-error" role="alert">{error}</p>}

        <div className="modal-actions">
          <button type="button" className="secondary-button" onClick={onCancel} disabled={saving}>
            Atšaukti
          </button>
          <button type="button" className="danger-button" onClick={handleConfirm} disabled={saving}>
            Slėpti
          </button>
        </div>
      </div>
    </div>
  )
}

export default ReviewModal
