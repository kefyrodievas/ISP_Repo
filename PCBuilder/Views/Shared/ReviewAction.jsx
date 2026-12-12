import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { useReviews, saveReview, deleteReview } from '../../Services/Api/Responses/reviewsApi'
import './reviewRating.css'
import ApiMessage from './ApiMessage'

const titles = { create: 'Atsiliepimo kūrimas', edit: 'Atsiliepimo redagavimas', delete: 'Atsiliepimo šalinimas' }

export default function ReviewAction({ mode }) {
  const { id, reviewId } = useParams()
  const { data, error, loading, reload } = useReviews(id)
  if (loading || error) return <ApiMessage error={loading ? null : error} onRetry={reload} />

  const review = data.reviews.find(r => r.id === Number(reviewId))
  const allowed = mode === 'create' ? data.canCreate : review?.canManage
  const back = '/catalog/' + data.id + '/reviews'
  return (
    <section className="component-details-page">
      <div className="page-heading"><h1>{titles[mode]}</h1><p>{data.name}</p></div>
      <div className="component-info-card">
        {allowed
          ? <ReviewForm key={back + mode + reviewId} mode={mode} partId={data.id} review={review} back={back} />
          : <><p role="alert">Veiksmas nepasiekiamas arba neturite teisių.</p><Link to={back}>Grįžti į atsiliepimus</Link></>}
      </div>
    </section>
  )
}

const descriptions = ['Pasirinkite žvaigždutes', 'Labai blogai', 'Blogai', 'Vidutiniškai', 'Gerai', 'Puikiai']

function StarRating({ rating, onChange, disabled }) {
  const [preview, setPreview] = useState(0)
  const shown = preview || rating
  return (
    <fieldset className="review-rating" disabled={disabled}>
      <legend>Įvertinimas (privalomas)</legend>
      <div className="review-rating-row">
        <div className="review-rating-stars" onPointerLeave={() => setPreview(0)}>
          {[1, 2, 3, 4, 5].map(value => (
            <label key={value} className={value <= shown ? 'is-filled' : ''}
              onPointerEnter={e => {
                if (!disabled && e.pointerType === 'mouse') setPreview(value)
              }}>
              <input type="radio" name="rating" value={value} required
                checked={rating === value} aria-label={value + ' iš 5, ' + descriptions[value]}
                onChange={() => { setPreview(0); onChange(value) }}
                onKeyDown={() => setPreview(0)} />
              <svg viewBox="0 0 24 24" aria-hidden="true">
                <path d="M12 2 15.1 8.3 22 9.3 17 14.2 18.2 21.1 12 17.8 5.8 21.1 7 14.2 2 9.3 8.9 8.3Z" />
              </svg>
            </label>
          ))}
        </div>
        <span role="status" className={shown ? 'is-selected' : ''}>{descriptions[shown]}</span>
      </div>
    </fieldset>
  )
}

function ReviewForm({ mode, partId, review, back }) {
  const navigate = useNavigate()
  const [rating, setRating] = useState(review?.rating ?? 0)
  const [text, setText] = useState(review?.text ?? '')
  const [touched, setTouched] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const deleting = mode === 'delete'
  const invalid = !deleting && !rating

  async function submit(event) {
    event.preventDefault()
    if (busy || invalid) return
    setBusy(true)
    setError('')
    try {
      const result = deleting
        ? await deleteReview(partId, review.id)
        : await saveReview(partId, review?.id, { rating: Number(rating), text: text.trim() })
      navigate(back, { replace: true, state: { message: result.message } })
    } catch (e) {
      setError(e.status === 401 ? 'Prisijunkite iš naujo.' : e.message)
      setBusy(false)
    }
  }

  return (
    <form className="review-proto-form" onSubmit={submit}>
      {deleting ? <>
        <h2>Ar tikrai norite pašalinti atsiliepimą?</h2>
        <span className="rating-stars" aria-label={rating + ' iš 5'}>{'★'.repeat(rating)}{'☆'.repeat(5 - rating)}</span>
        {text && <p className="review-card-text">{text}</p>}
      </> : <>
        <div onBlur={event => {
          if (!event.currentTarget.contains(event.relatedTarget)) setTouched(true)
        }}>
          <StarRating rating={rating} onChange={setRating} disabled={busy} />
        </div>
        <label htmlFor="review-text">Komentaras <span className="review-rating-optional">(neprivalomas)</span></label>
        <textarea id="review-text" placeholder="Kas patiko ar nepatiko?" rows={6} disabled={busy} maxLength={2000}
          value={text} onBlur={() => setTouched(true)} onChange={e => setText(e.target.value)} />
        {invalid && (touched || text.trim()) && <p role="alert" className="review-proto-error">Pasirinkite įvertinimą žvaigždutėmis.</p>}
      </>}
      {error && <p role="alert" className="review-proto-error">{error}</p>}
      <div className="review-proto-actions">
        {!busy && <Link className="secondary-button" to={back}>Atšaukti</Link>}
        <button type="submit" className={deleting ? 'danger-button' : 'primary-button'}
          disabled={busy || invalid}>
          {busy ? 'Palaukite…' : deleting ? 'Taip, šalinti' : mode === 'edit' ? 'Išsaugoti' : 'Pateikti'}
        </button>
      </div>
    </form>
  )
}
