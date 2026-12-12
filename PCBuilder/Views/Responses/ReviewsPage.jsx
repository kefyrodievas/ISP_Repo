import { Link, useLocation, useParams } from 'react-router-dom'
import { useReviews } from '../../Services/Api/Responses/reviewsApi'
import { formatDate, formatStars } from '../../Services/Utilities/Shared/format'
import RatingSummary from '../Shared/RatingSummary'
import ReviewInsights from '../Shared/ReviewInsights'
import ApiMessage from '../Shared/ApiMessage'
import './reviewsPage.css'

export default function ReviewsPage() {
  const { id } = useParams()
  const { state } = useLocation()
  const { data, error, loading, reload } = useReviews(id)
  if (loading || error) return <ApiMessage error={loading ? null : error} onRetry={reload} />

  const product = '/catalog/' + data.id
  return (
    <section className="component-details-page">
      <div className="page-heading reviews-page-heading">
        <div>
          <h1>Atsiliepimai</h1>
          <p>{data.name}</p>
        </div>
        <div className="reviews-top-actions">
          <Link to={product} className="secondary-button">Grįžti į prekę</Link>
          {data.canCreate && <Link to={product + '/reviews/new'} className="primary-button">Rašyti atsiliepimą</Link>}
        </div>
      </div>
      {state?.message && <p role="status">{state.message}</p>}
      <div className="component-info-card">
        <RatingSummary summary={data.ratingSummary} />
        <ReviewInsights key={data.id} part={data} />
        {data.reviews.length === 0 && <p className="reviews-empty">„PC Builder“ atsiliepimų apie šią prekę dar nėra.</p>}
        <div className="reviews-list">
          {data.reviews.map(review => (
            <article key={review.id} className="review-card">
              <div className="review-card-header">
                <span className="review-card-author">{review.author}</span>
                <span className="review-card-date">{review.editedAt ? 'Redaguota ' : ''}{formatDate(review.editedAt || review.publishedAt)}</span>
              </div>
              <span className="rating-stars">{formatStars(review.rating)}</span>
              <p className="review-card-text">{review.text}</p>
              {review.canManage && <div className="review-proto-actions review-proto-card-actions">
                <Link className="secondary-button" to={product + '/reviews/' + review.id + '/edit'}>Redaguoti</Link>
                <Link className="secondary-button" to={product + '/reviews/' + review.id + '/delete'}>Šalinti</Link>
              </div>}
            </article>
          ))}
        </div>
      </div>
    </section>
  )
}
