import { useState } from 'react'
import { useParams } from 'react-router-dom'
import { useApi } from '../../Services/Api/Shared/apiClient'
import { formatDate, formatEuro, toDateInput } from '../../Services/Utilities/Shared/format'
import ApiMessage from '../Shared/ApiMessage'

const periods = [
  { id: '1m', label: '1 mėn.', months: 1 },
  { id: '3m', label: '3 mėn.', months: 3 },
  { id: '6m', label: '6 mėn.', months: 6 },
  { id: 'all', label: 'Visas', months: null },
]

const WIDTH = 760
const HEIGHT = 300
const MARGIN = { left: 80, right: 20, top: 20, bottom: 40 }

function getPeriodStart(period) {
  const { months } = periods.find((item) => item.id === period)

  if (months === null) return null

  const today = new Date()
  const start = new Date(today.getFullYear(), today.getMonth() - months, 1)
  const lastDay = new Date(start.getFullYear(), start.getMonth() + 1, 0).getDate()
  start.setDate(Math.min(today.getDate(), lastDay))

  return toDateInput(start)
}

function PriceChange({ change }) {
  if (change === null) return <span className="price-history-change-none">Pirminė kaina</span>
  if (change === 0) return <span className="price-history-change-none">Nepakito</span>
  if (change > 0) return <span className="price-history-change-up">+{formatEuro(change)}</span>

  return <span className="price-history-change-down">{formatEuro(change)}</span>
}

function PriceTable({ prices, initialPrice }) {
  return (
    <table className="orders-table">
      <thead>
        <tr>
          <th>Data</th>
          <th>Kaina</th>
          <th>Pokytis</th>
        </tr>
      </thead>
      <tbody>
        {prices.map((record, index) => {
          const previous = index > 0 ? prices[index - 1].price : initialPrice

          return (
            <tr key={record.id}>
              <td>{formatDate(record.setAt)}</td>
              <td>{formatEuro(record.price)}</td>
              <td>
                <PriceChange change={previous === null ? null : record.price - previous} />
              </td>
            </tr>
          )
        })}
      </tbody>
    </table>
  )
}

function PriceHistoryChart({ history, promotions }) {
  const records = history.prices.map((record) => ({
    id: record.id,
    date: new Date(record.setAt),
    price: record.price,
  }))

  if (history.initialPrice !== null) {
    records.unshift({ id: 'start', date: new Date(`${history.start}T00:00`), price: history.initialPrice })
  }

  const minDate = records[0].date
  const maxDate = new Date(Math.max(new Date(), records[records.length - 1].date))
  const prices = records.map((record) => record.price)
  const minPrice = Math.min(...prices)
  const maxPrice = Math.max(...prices)

  const plotWidth = WIDTH - MARGIN.left - MARGIN.right
  const plotHeight = HEIGHT - MARGIN.top - MARGIN.bottom
  const dateRange = Math.max(maxDate - minDate, 1)
  const priceRange = maxPrice - minPrice || 1

  function getX(date) {
    return MARGIN.left + ((date - minDate) / dateRange) * plotWidth
  }

  function getY(price) {
    return MARGIN.top + plotHeight - ((price - minPrice) / priceRange) * plotHeight
  }

  const points = records.map((record) => ({ ...record, x: getX(record.date), y: getY(record.price) }))
  const last = points[points.length - 1]
  const line = [...points, { x: getX(maxDate), y: last.y }]
    .map((point) => `${point.x},${point.y}`)
    .join(' ')

  const bands = promotions
    .map((promotion) => ({
      id: promotion.id,
      from: Math.max(new Date(promotion.startDate), minDate),
      to: Math.min(new Date(promotion.endDate), maxDate),
      percentage: promotion.percent,
    }))
    .filter((band) => band.from <= band.to)

  return (
    <svg viewBox={`0 0 ${WIDTH} ${HEIGHT}`} role="img" aria-label="Kainos kitimo grafikas">
      {bands.map((band) => (
        <rect
          key={band.id}
          className="price-history-promo-band"
          x={getX(band.from)}
          y={MARGIN.top}
          width={Math.max(getX(band.to) - getX(band.from), 2)}
          height={plotHeight}
        >
          <title>Akcija -{band.percentage}%</title>
        </rect>
      ))}

      <line
        className="price-history-axis"
        x1={MARGIN.left}
        y1={MARGIN.top}
        x2={MARGIN.left}
        y2={HEIGHT - MARGIN.bottom}
      />
      <line
        className="price-history-axis"
        x1={MARGIN.left}
        y1={HEIGHT - MARGIN.bottom}
        x2={WIDTH - MARGIN.right}
        y2={HEIGHT - MARGIN.bottom}
      />

      <text className="price-history-axis-label" x={8} y={getY(maxPrice) + 4}>
        {formatEuro(maxPrice)}
      </text>
      {minPrice !== maxPrice && (
        <text className="price-history-axis-label" x={8} y={getY(minPrice) + 4}>
          {formatEuro(minPrice)}
        </text>
      )}

      <text className="price-history-axis-label" x={MARGIN.left} y={HEIGHT - MARGIN.bottom + 18}>
        {toDateInput(minDate)}
      </text>
      <text
        className="price-history-axis-label"
        x={WIDTH - MARGIN.right}
        y={HEIGHT - MARGIN.bottom + 18}
        textAnchor="end"
      >
        {toDateInput(maxDate)}
      </text>

      <polyline className="price-history-line" points={line} />

      {points.map((point) => (
        <circle key={point.id} className="price-history-point" cx={point.x} cy={point.y} r={4.5}>
          <title>{`${toDateInput(point.date)}: ${formatEuro(point.price)}`}</title>
        </circle>
      ))}
    </svg>
  )
}

function PriceHistoryContent({ data, start }) {
  if (data.totalRecords === 0) {
    return <div className="price-history-empty"><h2>Kainų istorijos nėra</h2></div>
  }

  if (data.totalRecords === 1) {
    return (
      <>
        <div className="price-history-empty">
          <h2>Kaina nesikeitė</h2>
          <p>Šiai daliai užregistruota tik viena kaina.</p>
        </div>
        {data.prices.length > 0 && <PriceTable prices={data.prices} initialPrice={null} />}
      </>
    )
  }

  if (data.prices.length === 0) {
    return (
      <div className="price-history-empty">
        <h2>Kaina nesikeitė</h2>
        <p>Pasirinktu laikotarpiu kaina nebuvo keista. Pasirinkite ilgesnį laikotarpį.</p>
      </div>
    )
  }

  // ALT [kaina nesikeitė]: decided by the number of different amounts, not by the number of records.
  const amounts = new Set(data.prices.map((record) => record.price))
  if (data.initialPrice !== null) amounts.add(data.initialPrice)

  if (amounts.size === 1) {
    return (
      <>
        <div className="price-history-empty">
          <h2>Kaina nesikeitė</h2>
          <p>Pasirinktu laikotarpiu kaina išliko {formatEuro(data.prices[0].price)}.</p>
        </div>
        <PriceTable prices={data.prices} initialPrice={data.initialPrice} />
      </>
    )
  }

  return (
    <>
      <div className="price-history-chart-container">
        <PriceHistoryChart
          history={{ prices: data.prices, initialPrice: data.initialPrice, start }}
          promotions={data.promotions}
        />

        {data.promotions.length > 0 && (
          <div className="price-history-legend">
            <span className="price-history-legend-swatch" />
            <span>Pažymėtas laikotarpis rodo, kada dalis dalyvavo akcijoje</span>
          </div>
        )}
      </div>

      <PriceTable prices={data.prices} initialPrice={data.initialPrice} />
    </>
  )
}

function PriceHistoryPage() {
  const { id } = useParams()
  const [period, setPeriod] = useState('all')
  const start = getPeriodStart(period)
  const { data, error, loading, reload } = useApi(
    `/api/catalog/parts/${id}/price-history${start ? `?from=${start}` : ''}`
  )

  return (
    <section className="price-history-page">
      <div className="page-heading">
        <h1>Kainų istorija</h1>
        <p>{data ? `${data.name} – kainos pokyčiai laikui bėgant.` : 'Kainos pokyčiai laikui bėgant.'}</p>
      </div>

      {data?.totalRecords > 1 && (
        <div className="price-history-controls">
          {periods.map((item) => (
            <button
              key={item.id}
              type="button"
              className={`price-history-period-button${period === item.id ? ' is-active' : ''}`}
              onClick={() => setPeriod(item.id)}
            >
              {item.label}
            </button>
          ))}
        </div>
      )}

      {loading || error ? (
        <ApiMessage error={loading ? null : error} onRetry={reload} />
      ) : (
        <PriceHistoryContent data={data} start={start} />
      )}

      <div className="price-history-actions">
        {data && (
          <a href={`/catalog/${id}`} className="secondary-button">
            Grįžti į dalies informaciją
          </a>
        )}
        <a href="/catalog" className="secondary-button">
          Į katalogą
        </a>
      </div>
    </section>
  )
}

export default PriceHistoryPage
