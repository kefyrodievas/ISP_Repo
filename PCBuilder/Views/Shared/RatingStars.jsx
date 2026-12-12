import './ratingSummary.css'

const star = 'M12 1.5 15.4 8.3 23 9.4 17.5 14.8 18.8 22.3 12 18.7 5.2 22.3 6.5 14.8 1 9.4 8.6 8.3Z'

export default function RatingStars({ average, compact = false }) {
  const points = Math.round(average * 10) * 10
  return (
    <span className={compact ? 'rating-summary-stars compact' : 'rating-summary-stars'} aria-hidden="true">
      {[0, 1, 2, 3, 4].map(index => {
        const fill = Math.max(0, Math.min(100, points - index * 100))
        return (
          <svg key={index} viewBox="1 0 22 24" width={compact ? 16 : 23} height={compact ? 17 : 25}>
            <path d={star} fill="#dce2ea" />
            <path d={star} fill="#f3ab16" style={{ clipPath: 'inset(0 ' + (100 - fill) + '% 0 0)' }} />
          </svg>
        )
      })}
    </span>
  )
}
