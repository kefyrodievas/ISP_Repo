import { useState } from 'react'
import { apiPost, useApi } from '../../Services/Api/Shared/apiClient'
import { formatDate, formatStars } from '../../Services/Utilities/Shared/format'
import AdminTabs from './AdminTabs'
import ApiMessage from '../Shared/ApiMessage'

const MAX_REASON_LENGTH = 200

const statusLabels = {
  Aktyvus: 'Aktyvus',
  Redaguotas: 'Redaguotas',
  Trintas_vartotojo: 'Trintas vartotojo',
  Trintas_administratoriaus: 'Paslėptas administratoriaus',
}

function isHidden(review) {
  return review.status.startsWith('Trintas')
}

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

function ReviewRow({ review, onAction }) {
  const hidden = isHidden(review)

  return (
    <div className={`review-row${hidden ? ' is-hidden' : ''}`}>
      <div className="review-row-header">
        <span className="review-row-part">{review.part}</span>

        <div className="review-row-meta">
          <span>{review.author}</span>
          <span>{formatStars(review.rating)}</span>
          <span>{formatDate(review.publishedAt)}</span>
          <span className={`status-badge ${hidden ? 'status-badge-hidden' : 'status-badge-active'}`}>
            {statusLabels[review.status]}
          </span>
        </div>
      </div>

      <p className="review-row-text">{review.text}</p>

      {!hidden && (
        <div className="admin-table-actions">
          <button
            type="button"
            className="admin-table-button admin-table-button-danger"
            onClick={() => onAction(review)}
          >
            Slėpti
          </button>
        </div>
      )}
    </div>
  )
}

function HideReviewPage() {
  const [modal, setModal] = useState(null)
  const [message, setMessage] = useState('')
  const { data, error, loading, reload } = useApi('/api/administration/reviews')

  function handleAction(review) {
    setMessage('')
    setModal(review)
  }

  function handleDone(text) {
    setModal(null)
    setMessage(text)
    reload()
  }

  return (
    <section className="admin-page">
      <div className="page-heading">
        <h1>Atsiliepimai</h1>
        <p>Peržiūrėkite naudotojų atsiliepimus ir slėpkite netinkamą turinį.</p>
      </div>

      <AdminTabs active="reviews" />

      {message && <div className="admin-success-banner" role="status">{message}</div>}

      {error || !data ? (
        <ApiMessage error={loading ? null : error} onRetry={reload} />
      ) : (
        <div className="admin-table-container">
          {data.map((review) => (
            <ReviewRow key={review.id} review={review} onAction={handleAction} />
          ))}

          {data.length === 0 && <div className="admin-table-empty">Atsiliepimų kol kas nėra.</div>}
        </div>
      )}

      {modal && (
        <ReviewModal
          review={modal}
          onDone={handleDone}
          onCancel={() => setModal(null)}
        />
      )}
    </section>
  )
}

export default HideReviewPage
