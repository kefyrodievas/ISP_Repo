import { useReviewInsights } from '../../Services/Api/Responses/reviewsApi'
import './reviewInsights.css'

const number = value => value.toLocaleString('lt-LT', { maximumFractionDigits: 1, useGrouping: true })

export function distribution(reviews, external) {
  const valid = Array.isArray(external) && external.length === 5 &&
    external.every(n => Number.isSafeInteger(n) && n >= 0)
  const counts = valid ? [...external] : [0, 0, 0, 0, 0]
  const outside = counts.reduce((sum, n) => sum + n, 0)
  for (const { rating } of reviews) {
    if (Number.isInteger(rating) && rating >= 1 && rating <= 5) counts[rating - 1]++
  }
  const total = counts.reduce((sum, n) => sum + n, 0)
  return { counts, outside, total, positive: counts[3] + counts[4] }
}

function Source({ item }) {
  return item.link
    ? <a href={item.link} target="_blank" rel="noopener noreferrer">{item.source} ↗</a>
    : <span>{item.source}</span>
}

function Points({ title, items }) {
  if (!items?.length) return null
  return <div><strong>{title}</strong><ul>
    {items.map(item => <li key={item.text}>{item.text} <small> · <Source item={item} /></small></li>)}
  </ul></div>
}

function Breakdown({ part, details, loading, error }) {
  const { counts, outside, total, positive } = distribution(part.reviews, details?.counts)
  const expected = part.ratingSummary.external.count
  const source = outside ? (total > outside ? 'PC Builder ir Google Shopping' : 'Google Shopping') : 'Tik PC Builder'
  const message = loading ? 'Gaunami išoriniai duomenys…'
    : error || details?.status === 'unavailable' ? 'Išorinių detalių laikinai nepavyko gauti.'
    : expected && !outside ? 'Išorinio įvertinimų pasiskirstymo nėra.'
    : outside !== expected ? 'Šaltinio detalus balsų skaičius skiriasi nuo suvestinės.' : null
  if (!total && !expected) return null
  return <section className="review-insights" aria-label="Įvertinimų pasiskirstymas">
    {total > 0 && <>
      <strong>Įvertinimų pasiskirstymas</strong>
      <div className="ri-grid">
        <div className="ri-bars">
          {[5, 4, 3, 2, 1].map(stars => <div key={stars}>
            <span>{stars} <b>★</b></span>
            <span className="ri-track"><span style={{ width: counts[stars - 1] * 100 / total + '%' }} /></span>
            <span>{number(counts[stars - 1])}</span>
          </div>)}
        </div>
        <div className="ri-positive">
          <strong>{number(positive * 100 / total)} %</strong>
          <span>teigiamų įvertinimų</span>
          <small>4 arba 5 ★ · {number(positive)} iš {number(total)}</small>
        </div>
      </div>
      <small>{source} · {number(total)}</small>
    </>}
    {message && <small role="status">{message}</small>}
    {(details?.pros?.length > 0 || details?.cons?.length > 0) && <details>
      <summary>Privalumai ir trūkumai iš išorinių šaltinių</summary>
      <div className="ri-points">
        <Points title="Privalumai" items={details.pros} />
        <Points title="Trūkumai" items={details.cons} />
      </div>
    </details>}
    {details?.reviews?.length > 0 && <details>
      <summary>Išoriniai atsiliepimai ({details.reviews.length})</summary>
      {details.reviews.map(item => <article key={item.text}>
        <strong>{item.author && item.author + ' · '}<Source item={item} /></strong>
        {item.rating != null && <span> · {number(item.rating)} ★</span>}
        <p>{item.text.length > 360 ? item.text.slice(0, 360) + '…' : item.text}</p>
      </article>)}
    </details>}
  </section>
}

function ExternalBreakdown({ part }) {
  const { data, loading, error } = useReviewInsights(part.id)
  return <Breakdown part={part} details={loading || error ? null : data} loading={loading} error={error} />
}

export default function ReviewInsights({ part }) {
  return part.ratingSummary.external.count > 0 ? <ExternalBreakdown part={part} /> : <Breakdown part={part} />
}
