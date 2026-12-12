import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { useApi } from '../../Services/Api/Shared/apiClient'
import { formatDate, formatEuro, formatNumber, formatStars } from '../../Services/Utilities/Shared/format'
import './productLoading.css'
import RatingSummary from '../Shared/RatingSummary'
import ApiMessage from '../Shared/ApiMessage'
import { saveCart } from '../../Services/Data/Orders/cartModel'

function ComponentDetailsPage() {
  const { id } = useParams()
  const [addedQuantity, setAddedQuantity] = useState(null)
  const [selectedQuantity, setSelectedQuantity] = useState(1)
  const { data: component, error, loading, reload } = useApi(`/api/catalog/parts/${id}`)
  const [activeImage, setActiveImage] = useState(0)

  if (!component) {
    return (
      <section className="component-details-page">
        <div className="page-heading">
          <h1>Kompiuterio dalis</h1>
          <p>Peržiūrėkite išsamią kompiuterio dalies informaciją.</p>
        </div>

        {loading ? (
          <div className="component-info-card product-loading" role="status">
            <div className="product-loading-label">Įkeliama prekės informacija…</div>
            <div className="product-loading-preview" aria-hidden="true">
              <span className="product-loading-title" />
              <span className="product-loading-price" />
              <span className="product-loading-action" />
              <span className="product-loading-line" />
              <span className="product-loading-line" />
              <span className="product-loading-line" />
            </div>
          </div>
        ) : <ApiMessage error={error} onRetry={reload} />}

        <div className="price-history-actions">
          <a href="/catalog" className="secondary-button">
            Į katalogą
          </a>
        </div>
      </section>
    )
  }

  const images = component.images
  const price = component.price
  const reviews = component.reviews
  const count = reviews.length

  function HandleSelectConfiguration() {
    var block = document.getElementById("configuration-select-block");
    block.style.display = "block";
  }

  return (
    <section className="component-details-page">
      <div className="page-heading">
        <h1>{component.name}</h1>
        <p>Peržiūrėkite išsamią kompiuterio dalies informaciją.</p>
      </div>

      <div className="component-gallery">
        <div className="component-gallery-thumbs">
          {images.map((image, index) => (
            <button
              key={image.id}
              type="button"
              className={`component-gallery-thumb${index === activeImage ? ' is-active' : ''}`}
              onClick={() => setActiveImage(index)}
            >
              <img src={image.url} alt={image.name} />
            </button>
          ))}
        </div>

        <div className="component-gallery-main">
          {images.length > 0 && (
            <img src={images[activeImage].url} alt={component.name} />
          )}
        </div>
      </div>

      <div className="component-info-card">
        <span className="component-info-manufacturer">{component.manufacturer}</span>
        <h2 className="component-title">{component.name}</h2>

        <div className="component-price-block">
          {price === null ? (
            <span className="catalog-price-unavailable">Kaina nenurodyta</span>
          ) : component.salePrice !== null ? (
            <>
              <span className="catalog-price-old">{formatEuro(price)}</span>
              <span className="catalog-price-new">{formatEuro(component.salePrice)}</span>
              <span className="discount-badge">-{formatNumber(component.discount)}%</span>
            </>
          ) : (
            <span className="catalog-price">{formatEuro(price)}</span>
          )}
        </div>

        <p className="component-stock">
          Sandėlio kiekis: <strong>{component.stock} vnt.</strong>
        </p>

        <div className="order-cancel-actions cart-product-actions">
          <div className="cart-quantity-field">
            <label htmlFor="product-quantity">Kiekis</label>
            <div className="cart-quantity-control">
              <button
                type="button"
                aria-label="Sumažinti kiekį"
                disabled={selectedQuantity <= 1 || component.stock < 1}
                onClick={() => setSelectedQuantity((old) => Math.max(1, old - 1))}
              >−</button>
              <input
                id="product-quantity"
                type="number"
                min="1"
                max={Math.max(1, component.stock)}
                step="1"
                value={selectedQuantity}
                disabled={component.stock < 1}
                onChange={(event) => {
                  const value = Number(event.target.value)
                  if (Number.isFinite(value)) {
                    setSelectedQuantity(Math.min(component.stock, Math.max(1, Math.floor(value))))
                  }
                }}
              />
              <button
                type="button"
                aria-label="Padidinti kiekį"
                disabled={selectedQuantity >= component.stock}
                onClick={() => setSelectedQuantity((old) => Math.min(component.stock, old + 1))}
              >+</button>
            </div>
          </div>
          <button
            type="button"
            className="primary-button"
            disabled={component.stock < 1 || price === null}
            onClick={() => {
              const quantity = Math.min(selectedQuantity, component.stock)
              saveCart(component.id, quantity)
              setAddedQuantity(quantity)
            }}
          >
            Į krepšelį
          </button>

          <button
            type="button"
            className="primary-button"
            onClick={() => HandleSelectConfiguration()}
          >
            Pridėti prie komplektacijos
          </button>

          <a href={`/catalog/${component.id}/price-history`} className="secondary-button">
            Kainų istorija
          </a>
        </div>

        <div id="configuration-select-block" style={{display: "none", marginTop: "15px"}}>
          <table className="orders-table" style={{width: "50%"}}>
            <tbody>
              <tr>
                <td>1</td>
                <td>Žaidimų kompiuteris</td>
              </tr>
            </tbody>
          </table>
          <button
            type="button"
            className="primary-button"
            onClick={() => {
              var block = document.getElementById("configuration-select-block");
              block.style.display = "none";
              alert("Šis veiksmas šiuo metu nepasiekiamas.")
            }}
          >
            Pridėti
          </button>
        </div>

        {addedQuantity !== null && (
          <p role="status" className="component-stock">Įdėta į krepšelį: {addedQuantity} vnt.</p>
        )}

        <p className="component-description">{component.description}</p>

        <h2 className="component-section-heading">Specifikacijos</h2>

        <table className="specs-table">
          <tbody>
            <tr>
              <td>Gamintojas</td>
              <td>{component.manufacturer}</td>
            </tr>
            <tr>
              <td>Modelis</td>
              <td>{component.model}</td>
            </tr>
            <tr>
              <td>Svoris</td>
              <td>{formatNumber(component.weight)} kg</td>
            </tr>
            <tr>
              <td>Matmenys (P × I × G)</td>
              <td>
                {formatNumber(component.width)} × {formatNumber(component.length)} × {formatNumber(component.depth)} mm
              </td>
            </tr>
            <tr>
              <td>Jungtys</td>
              <td>
                {component.connectors.length > 0
                  ? component.connectors.map((item) => `${item.name} (${item.quantity} vnt.)`).join(', ')
                  : 'Nenurodyta'}
              </td>
            </tr>
          </tbody>
        </table>

        <h2 className="component-section-heading">Atsiliepimai</h2>

        <div className="reviews-preview-toolbar">
          <RatingSummary summary={component.ratingSummary} />

          <Link to={`/catalog/${component.id}/reviews`} className="review-link-button">
            Visi atsiliepimai
          </Link>
        </div>

        {count === 0 ? (
          <div className="reviews-empty">„PC Builder“ atsiliepimų apie šią prekę dar nėra.</div>
        ) : (
          <div className="reviews-list">
            {reviews.map((review) => (
              <div key={review.id} className="review-card">
                <div className="review-card-header">
                  <span className="review-card-author">{review.author}</span>
                  <span className="review-card-date">{formatDate(review.publishedAt)}</span>
                </div>

                <span className="rating-stars">{formatStars(review.rating)}</span>

                <p className="review-card-text">{review.text}</p>
              </div>
            ))}
          </div>
        )}
      </div>

      <a href="/catalog" className="secondary-button">
        Į katalogą
      </a>
    </section>
  )
}

export default ComponentDetailsPage
