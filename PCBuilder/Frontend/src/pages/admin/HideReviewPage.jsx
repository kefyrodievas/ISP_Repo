import { useState } from 'react'
import { apiPost, apiRequest, useApi } from '../../api/apiClient'
import { formatDate, formatStars } from '../../api/format'
import AdminTabs from './AdminTabs'
import ApiMessage from '../../components/common/ApiMessage'

const statusLabels = {
  Aktyvus: 'Aktyvus',
  Redaguotas: 'Redaguotas',
  Trintas_vartotojo: 'Trintas vartotojo',
  Trintas_administratoriaus: 'Paslėptas administratoriaus',
}

function isHidden(review) {
  return review.busena.startsWith('Trintas')
}

function ReviewModal({ action, review, onDone, onCancel }) {
  const [reason, setReason] = useState('')
  const [error, setError] = useState('')
  const [saving, setSaving] = useState(false)
  const isDelete = action === 'delete'

  async function handleConfirm() {
    setError('')
    setSaving(true)

    try {
      const url = `/api/administravimas/atsiliepimai/${review.id}`
      const result = isDelete
        ? await apiRequest(url, { method: 'DELETE' })
        : await apiPost(`${url}/slepti`, { priezastis: reason })
      onDone(result.pranesimas)
    } catch (requestError) {
      setError(requestError.message)
      setSaving(false)
    }
  }

  return (
    <div className="modal-overlay">
      <div className="modal" role="dialog" aria-modal="true" aria-labelledby="review-title">
        <h2 id="review-title">{isDelete ? 'Ar tikrai trinti?' : 'Ar tikrai slėpti?'}</h2>
        <p>
          „{review.tekstas}“ –{' '}
          {isDelete
            ? 'komentaras bus ištrintas visam laikui.'
            : 'komentaras nebebus matomas kitiems naudotojams.'}
        </p>

        {!isDelete && (
          <div className="modal-field">
            <label htmlFor="hideReason">Priežastis (neprivaloma)</label>
            <textarea
              id="hideReason"
              rows={3}
              value={reason}
              onChange={(event) => setReason(event.target.value)}
            />
          </div>
        )}

        {error && <p className="modal-error" role="alert">{error}</p>}

        <div className="modal-actions">
          <button type="button" className="secondary-button" onClick={onCancel} disabled={saving}>
            Atšaukti
          </button>
          <button type="button" className="danger-button" onClick={handleConfirm} disabled={saving}>
            {isDelete ? 'Trinti' : 'Slėpti'}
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
        <span className="review-row-part">{review.dalis}</span>

        <div className="review-row-meta">
          <span>{review.autorius}</span>
          <span>{formatStars(review.ivertinimas)}</span>
          <span>{formatDate(review.paskelbimoData)}</span>
          <span className={`status-badge ${hidden ? 'status-badge-hidden' : 'status-badge-active'}`}>
            {statusLabels[review.busena]}
          </span>
        </div>
      </div>

      <p className="review-row-text">{review.tekstas}</p>

      <div className="admin-table-actions">
        {!hidden && (
          <button
            type="button"
            className="admin-table-button admin-table-button-danger"
            onClick={() => onAction('hide', review)}
          >
            Slėpti
          </button>
        )}
        <button
          type="button"
          className="admin-table-button admin-table-button-danger"
          onClick={() => onAction('delete', review)}
        >
          Trinti
        </button>
      </div>
    </div>
  )
}

function HideReviewPage() {
  const [modal, setModal] = useState(null)
  const [message, setMessage] = useState('')
  const { data, error, loading, reload } = useApi('/api/administravimas/atsiliepimai')

  function handleAction(action, review) {
    setMessage('')
    setModal({ action, review })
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
          action={modal.action}
          review={modal.review}
          onDone={handleDone}
          onCancel={() => setModal(null)}
        />
      )}
    </section>
  )
}

export default HideReviewPage
