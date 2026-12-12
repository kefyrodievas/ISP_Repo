import RatingStars from './RatingStars'

const messages = {
  noMatch: 'Nerasta tinkamų išorinių įvertinimų.',
  unavailable: 'Išoriniai įvertinimai laikinai nepasiekiami.',
  missingKey: 'Išoriniai įvertinimai neįjungti.',
}

const score = value => value.toLocaleString('lt-LT', { minimumFractionDigits: 1, maximumFractionDigits: 1 })
const countLabel = value => value.toLocaleString('lt-LT', { useGrouping: true })

export default function RatingSummary({ summary }) {
  if (!summary) return null
  const { average, internalCount, internalSum, external } = summary
  const total = internalCount + external.count

  return (
    <section className="rating-summary" aria-label="Prekės įvertinimai">
      <div className="rating-summary-main">
        {total > 0 ? <>
          <div className="rating-summary-score"><strong>{score(average)}</strong> iš 5</div>
          <RatingStars average={average} />
          <span>Iš viso įvertinimų – {countLabel(total)}</span>
        </> : <strong>Įvertinimų dar nėra</strong>}
      </div>
      <div className="rating-summary-sources">
        <div className="rating-summary-row rating-summary-head">
          <span>Šaltinis</span><span>Kiekis</span><span>Vidurkis</span>
        </div>
        <div className="rating-summary-row">
          <span>PC Builder</span>
          <span>{internalCount ? countLabel(internalCount) : '–'}</span>
          <strong>{internalCount ? score(internalSum / internalCount) : '–'}</strong>
        </div>
        <div className="rating-summary-row">
          <span>Google Shopping</span>
          <span>{external.count ? countLabel(external.count) : '–'}</span>
          <strong>{external.count ? score(external.average) : '–'}</strong>
        </div>
        {external.count > 0 && external.title
          ? <details>
              <summary>Išorinio pasiūlymo informacija</summary>
              <div>{external.title}{external.source && ' · ' + external.source}</div>
            </details>
          : external.count === 0 && <small>{messages[external.status]}</small>}
      </div>
    </section>
  )
}
