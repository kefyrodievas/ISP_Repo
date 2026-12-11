import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import {
  computerParts,
  getAccountName,
  getVisibleReviews,
  getAverageRating,
  getPrototypeReviews,
  savePrototypeReviews,
} from '../../Services/Data/Shared/mockData'

// Tik sąsajos prototipas. Duomenys išsaugomi laikinai (iki puslapio perkrovimo).
// Keturi puslapiai viename faile, kad nereikėtų papildomų Context/Provider failų.
// Demonstracijoje nauji atsiliepimai priskiriami pavyzdinei paskyrai.
// Redagavimas ir šalinimas sąmoningai neribojami pagal autorių.
const DEMO_AUTHOR_ID = 1

function getComponent(id) {
  return computerParts.find((component) => component.id === Number(id))
}

function RatingStars({ rating }) {
  return (
    <span className="rating-stars" aria-label={`${rating} iš 5 žvaigždučių`}>
      {'★★★★★'.slice(0, rating)}{'☆☆☆☆☆'.slice(0, 5 - rating)}
    </span>
  )
}

function PageNotFound({ message }) {
  return (
    <section className="component-details-page">
      <div className="component-info-card">
        <h1>Langas nepasiekiamas</h1>
        <p>{message}</p>
        <Link to="/catalog" className="secondary-button">Į katalogą</Link>
      </div>
    </section>
  )
}

function PageHeading({ component, title, description }) {
  return (
    <div className="page-heading">
      <h1>{title}</h1>
      <p>{component.name} · {description}</p>
    </div>
  )
}

// 1 langas: visų vienos prekės atsiliepimų sąrašas.
export function ReviewsPage() {
  const { id } = useParams()
  const component = getComponent(id)
  if (!component) return <PageNotFound message="Prekė nerasta." />

  const visibleReviews = getVisibleReviews(component.id, getPrototypeReviews())
    .sort((a, b) => b.publicationDate.localeCompare(a.publicationDate))
  const { average, count } = getAverageRating(component.id, getPrototypeReviews())

  return (
    <section className="component-details-page">
      <PageHeading component={component} title="Atsiliepimai" description="Visi pirkėjų atsiliepimai" />
      <div className="component-info-card">
        <div className="reviews-summary">
          {count > 0 ? <><RatingStars rating={Math.round(average)} /> {average.toFixed(1)} iš 5 ({count})</> : 'Atsiliepimų dar nėra'}
        </div>

        <div className="reviews-cta-panel">
          <div className="reviews-cta-text">
            <h2>Norite palikti atsiliepimą?</h2>
            <p>
              Čia galite peržiūrėti visus atsiliepimus, sukurti naują,
              redaguoti arba pašalinti esamą.
            </p>
          </div>

          <div className="reviews-top-actions">
            <Link to={`/catalog/${component.id}`} className="secondary-button">
              Grįžti į prekę
            </Link>
            <Link to={`/catalog/${component.id}/reviews/new`} className="primary-button">
              Rašyti atsiliepimą
            </Link>
          </div>
        </div>

        {visibleReviews.length === 0 ? (
          <div className="reviews-empty">Šiai prekei atsiliepimų kol kas nėra.</div>
        ) : (
          <div className="reviews-list">
            {visibleReviews.map((review) => (
              <article className="review-card" key={review.id}>
                <div className="review-card-header">
                  <span className="review-card-author">{getAccountName(review.authorId)}</span>
                  <span className="review-card-date">{review.publicationDate}</span>
                </div>
                <RatingStars rating={review.rating} />
                <p className="review-card-text">{review.text}</p>
                <div className="review-proto-actions review-proto-card-actions">
                  <Link to={`/catalog/${component.id}/reviews/${review.id}/edit`} className="secondary-button">Redaguoti</Link>
                  <Link to={`/catalog/${component.id}/reviews/${review.id}/delete`} className="secondary-button">Šalinti</Link>
                </div>
              </article>
            ))}
          </div>
        )}
      </div>
    </section>
  )
}

// Ta pati formos išvaizda naudojama dviejuose atskiruose languose.
function ReviewForm({ editing }) {
  const { id, reviewId } = useParams()
  const navigate = useNavigate()
  const component = getComponent(id)
  const existingReview = editing
    ? getPrototypeReviews().find((review) => review.id === Number(reviewId) && review.partId === Number(id))
    : null
  const [rating, setRating] = useState(existingReview?.rating ?? 5)
  const [text, setText] = useState(existingReview?.text ?? '')
  const [error, setError] = useState('')

  if (!component) return <PageNotFound message="Prekė nerasta." />
  if (editing && (!existingReview || !['Aktyvus', 'Redaguotas'].includes(existingReview.status))) {
    return <PageNotFound message="Atsiliepimas nerastas arba neberodomas." />
  }

  function HandleSubmit(event) {
    event.preventDefault()
    if (!text.trim()) {
      setError('Įrašykite atsiliepimo tekstą.')
      return
    }

    const reviews = getPrototypeReviews()
    if (editing) {
      savePrototypeReviews(reviews.map((review) => review.id === existingReview.id ? {
        ...review,
        text: text.trim(),
        rating: Number(rating),
        status: 'Redaguotas',
        modificationDate: new Date().toISOString().slice(0, 10),
      } : review))
    } else {
      const newId = Math.max(0, ...reviews.map((review) => review.id)) + 1
      savePrototypeReviews([...reviews, {
        id: newId,
        partId: component.id,
        authorId: DEMO_AUTHOR_ID,
        text: text.trim(),
        rating: Number(rating),
        publicationDate: new Date().toISOString().slice(0, 10),
        status: 'Aktyvus',
      }])
    }
    navigate(`/catalog/${component.id}/reviews`)
  }

  return (
    <section className="component-details-page">
      <PageHeading
        component={component}
        title={editing ? 'Atsiliepimo redagavimas' : 'Naujo atsiliepimo kūrimas'}
        description={editing ? 'Pakeiskite savo atsiliepimą' : 'Pasidalykite savo nuomone'}
      />
      <div className="component-info-card">
        <form className="review-proto-form" onSubmit={HandleSubmit}>
          <label htmlFor="review-rating">Įvertinimas</label>
          <select id="review-rating" value={rating} onChange={(e) => setRating(Number(e.target.value))}>
            {[5, 4, 3, 2, 1].map((value) => <option value={value} key={value}>{value} iš 5</option>)}
          </select>
          <label htmlFor="review-text">Atsiliepimas</label>
          <textarea
            id="review-text"
            rows={6}
            maxLength={1000}
            value={text}
            onChange={(e) => { setText(e.target.value); setError('') }}
            placeholder="Parašykite savo nuomonę apie prekę..."
          />
          {error && <p role="alert" className="review-proto-error">{error}</p>}
          <div className="review-proto-actions">
            <Link to={`/catalog/${component.id}/reviews`} className="secondary-button">Atšaukti</Link>
            <button type="submit" className="primary-button">Išsaugoti</button>
          </div>
        </form>
      </div>
    </section>
  )
}

// 2 langas: kūrimo forma.
export function ReviewCreatePage() {
  return <ReviewForm editing={false} />
}

// 3 langas: redagavimo forma.
export function ReviewEditPage() {
  return <ReviewForm editing />
}

// 4 langas: atsiliepimo šalinimo patvirtinimas.
export function ReviewDeletePage() {
  const { id, reviewId } = useParams()
  const navigate = useNavigate()
  const component = getComponent(id)
  const review = getPrototypeReviews().find((item) => item.id === Number(reviewId) && item.partId === Number(id))
  if (!component) return <PageNotFound message="Prekė nerasta." />
  if (!review || !['Aktyvus', 'Redaguotas'].includes(review.status)) {
    return <PageNotFound message="Atsiliepimas nerastas arba neberodomas." />
  }

  function HandleDelete() {
    savePrototypeReviews(getPrototypeReviews().map((item) => item.id === review.id
      ? { ...item, status: 'Trintas vartotojo' }
      : item))
    navigate(`/catalog/${component.id}/reviews`)
  }

  return (
    <section className="component-details-page">
      <PageHeading component={component} title="Atsiliepimo šalinimas" description="Patvirtinkite pasirinkimą" />
      <div className="component-info-card">
        <h2>Ar tikrai norite pašalinti atsiliepimą?</h2>
        <div className="review-card">
          <RatingStars rating={review.rating} />
          <p className="review-card-text">{review.text}</p>
        </div>
        <p className="review-proto-note">Patvirtinus atsiliepimas nebebus matomas sąraše.</p>
        <div className="review-proto-actions">
          <Link to={`/catalog/${component.id}/reviews`} className="secondary-button">Atšaukti</Link>
          <button type="button" className="danger-button" onClick={HandleDelete}>Taip, šalinti</button>
        </div>
      </div>
    </section>
  )
}