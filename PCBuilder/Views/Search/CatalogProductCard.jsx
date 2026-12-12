import { useState } from 'react'
import { Link } from 'react-router-dom'
import { formatEuro, formatNumber } from '../../Services/Utilities/Shared/format'
import RatingStars from '../Shared/RatingStars'
import { saveCart } from '../../Services/Data/Orders/cartModel'

function CatalogProductCard({ product, view }) {
  const [added, setAdded] = useState(false)
  const link = `/catalog/${product.id}`
  const inStock = product.stock > 0

  function HandleAddToCart() {
    saveCart(product.id, 1)
    setAdded(true)
  }

  return (
    <article className={view === 'list' ? 'catalog-card is-list' : 'catalog-card'}>
      <Link to={link} className="catalog-card-image" tabIndex={-1} aria-hidden="true">
        {product.image && <img src={product.image} alt="" loading="lazy" />}
        {product.salePrice !== null && (
          <span className="discount-badge">-{formatNumber(product.discount)}%</span>
        )}
      </Link>

      <div className="catalog-card-body">
        <span className="catalog-card-category">{product.category}</span>
        <h3 className="catalog-card-title">
          <Link to={link}>{product.name}</Link>
        </h3>
        <span className="catalog-card-manufacturer">{product.manufacturer}</span>

        <div className="catalog-rating">
          <RatingStars average={product.rating || 0} compact />
          {product.rating > 0
            ? <span>{product.rating.toLocaleString('lt-LT', { minimumFractionDigits: 1, maximumFractionDigits: 1 })} iš 5</span>
            : <span>Neįvertinta</span>}
        </div>

        {view === 'list' && (
          <>
            <p className="catalog-card-description">{product.description}</p>
            {product.connectors.length > 0 && (
              <ul className="catalog-card-connectors" aria-label="Jungtys">
                {product.connectors.map((connector) => (
                  <li key={connector}>{connector}</li>
                ))}
              </ul>
            )}
          </>
        )}

        <span className={inStock ? 'catalog-stock is-in-stock' : 'catalog-stock'}>
          {inStock ? 'Sandėlyje' : 'Nėra sandėlyje'}
        </span>
      </div>

      <div className="catalog-card-buy">
        <div className="catalog-card-price">
          {product.price === null ? (
            <span className="catalog-price-unavailable">Kaina nenurodyta</span>
          ) : product.salePrice !== null ? (
            <>
              <span className="catalog-price-old">{formatEuro(product.price)}</span>
              <span className="catalog-price-new">{formatEuro(product.salePrice)}</span>
            </>
          ) : (
            <span className="catalog-price">{formatEuro(product.price)}</span>
          )}
        </div>

        <button
          type="button"
          className="primary-button catalog-cart-button"
          disabled={!inStock || product.price === null}
          onClick={HandleAddToCart}
        >
          {added ? 'Pridėta ✓' : 'Į krepšelį'}
        </button>
      </div>
    </article>
  )
}

export default CatalogProductCard
