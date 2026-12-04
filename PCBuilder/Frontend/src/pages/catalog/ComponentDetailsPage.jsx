import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { useApi } from '../../api/apiClient'
import { formatDate, formatEuro, formatNumber, formatStars } from '../../api/format'
import ApiMessage from '../../components/common/ApiMessage'
import { saveCart } from '../../data/demoCart'

function ComponentDetailsPage() {
  const { id } = useParams()
  const [addedQuantity, setAddedQuantity] = useState(null)
  const [selectedQuantity, setSelectedQuantity] = useState(1)
  const { data: component, error, loading, reload } = useApi(`/api/paieska/dalys/${id}`)
  const [activeImage, setActiveImage] = useState(0)

  if (!component) {
    return (
      <section className="component-details-page">
        <div className="page-heading">
          <h1>Kompiuterio dalis</h1>
          <p>Peržiūrėkite išsamią kompiuterio dalies informaciją.</p>
        </div>

        <ApiMessage error={loading ? null : error} onRetry={reload} />

        <div className="price-history-actions">
          <a href="/catalog" className="secondary-button">
            Į katalogą
          </a>
        </div>
      </section>
    )
  }

  const images = component.nuotraukos
  const price = component.kaina
  const reviews = component.atsiliepimai
  const count = reviews.length

  function HandleSelectConfiguration() {
    var block = document.getElementById("configuration-select-block");
    block.style.display = "block";
  }

  return (
    <section className="component-details-page">
      <div className="page-heading">
        <h1>{component.pavadinimas}</h1>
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
              <img src={image.url} alt={image.pavadinimas} />
            </button>
          ))}
        </div>

        <div className="component-gallery-main">
          {images.length > 0 && (
            <img src={images[activeImage].url} alt={component.pavadinimas} />
          )}
        </div>
      </div>

      <div className="component-info-card">
        <span className="component-info-manufacturer">{component.gamintojas}</span>
        <h2 className="component-title">{component.pavadinimas}</h2>

        <div className="component-price-block">
          {price === null ? (
            <span className="catalog-price-unavailable">Kaina nenurodyta</span>
          ) : component.akcijosKaina !== null ? (
            <>
              <span className="catalog-price-old">{formatEuro(price)}</span>
              <span className="catalog-price-new">{formatEuro(component.akcijosKaina)}</span>
              <span className="discount-badge">-{formatNumber(component.nuolaida)}%</span>
            </>
          ) : (
            <span className="catalog-price">{formatEuro(price)}</span>
          )}
        </div>

        <p className="component-stock">
          Sandėlio kiekis: <strong>{component.sandelioKiekis} vnt.</strong>
        </p>

        <div className="order-cancel-actions cart-product-actions">
          <div className="cart-quantity-field">
            <label htmlFor="product-quantity">Kiekis</label>
            <div className="cart-quantity-control">
              <button
                type="button"
                aria-label="Sumažinti kiekį"
                disabled={selectedQuantity <= 1 || component.sandelioKiekis < 1}
                onClick={() => setSelectedQuantity((old) => Math.max(1, old - 1))}
              >−</button>
              <input
                id="product-quantity"
                type="number"
                min="1"
                max={Math.max(1, component.sandelioKiekis)}
                step="1"
                value={selectedQuantity}
                disabled={component.sandelioKiekis < 1}
                onChange={(event) => {
                  const value = Number(event.target.value)
                  if (Number.isFinite(value)) {
                    setSelectedQuantity(Math.min(component.sandelioKiekis, Math.max(1, Math.floor(value))))
                  }
                }}
              />
              <button
                type="button"
                aria-label="Padidinti kiekį"
                disabled={selectedQuantity >= component.sandelioKiekis}
                onClick={() => setSelectedQuantity((old) => Math.min(component.sandelioKiekis, old + 1))}
              >+</button>
            </div>
          </div>
          <button
            type="button"
            className="primary-button"
            disabled={component.sandelioKiekis < 1 || price === null}
            onClick={() => {
              const quantity = Math.min(selectedQuantity, component.sandelioKiekis)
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
              alert("Pridėjimas į komplektaciją bus galimas tik prijungus duomenų bazę.")
            }}
          >
            Pridėti
          </button>
        </div>

        {addedQuantity !== null && (
          <p role="status" className="component-stock">Įdėta į krepšelį: {addedQuantity} vnt.</p>
        )}

        <p className="component-description">{component.aprasymas}</p>

        <h2 className="component-section-heading">Specifikacijos</h2>

        <table className="specs-table">
          <tbody>
            <tr>
              <td>Gamintojas</td>
              <td>{component.gamintojas}</td>
            </tr>
            <tr>
              <td>Modelis</td>
              <td>{component.modelis}</td>
            </tr>
            <tr>
              <td>Svoris</td>
              <td>{formatNumber(component.svoris)} kg</td>
            </tr>
            <tr>
              <td>Matmenys (P × I × G)</td>
              <td>
                {formatNumber(component.plotis)} × {formatNumber(component.ilgis)} × {formatNumber(component.gylis)} mm
              </td>
            </tr>
            <tr>
              <td>Jungtys</td>
              <td>
                {component.jungtys.length > 0
                  ? component.jungtys.map((item) => `${item.pavadinimas} (${item.kiekis} vnt.)`).join(', ')
                  : 'Nenurodyta'}
              </td>
            </tr>
          </tbody>
        </table>

        <h2 className="component-section-heading">Atsiliepimai</h2>

        <div className="reviews-preview-toolbar">
          <div className="reviews-summary">
            {count > 0 ? (
              <>
                <span className="rating-stars">{formatStars(component.reitingas)}</span>
                <span>
                  {component.reitingas.toFixed(1)} iš 5 ({count} atsiliepim{count === 1 ? 'as' : 'ai'})
                </span>
              </>
            ) : (
              <span>Atsiliepimų kol kas nėra</span>
            )}
          </div>

          <Link to={`/catalog/${component.id}/reviews`} className="review-link-button">
            Visi atsiliepimai
          </Link>
        </div>

        {count === 0 ? (
          <div className="reviews-empty">Šiai daliai atsiliepimų kol kas nėra.</div>
        ) : (
          <div className="reviews-list">
            {reviews.map((review) => (
              <div key={review.id} className="review-card">
                <div className="review-card-header">
                  <span className="review-card-author">{review.autorius}</span>
                  <span className="review-card-date">{formatDate(review.paskelbimoData)}</span>
                </div>

                <span className="rating-stars">{formatStars(review.ivertinimas)}</span>

                <p className="review-card-text">{review.tekstas}</p>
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
