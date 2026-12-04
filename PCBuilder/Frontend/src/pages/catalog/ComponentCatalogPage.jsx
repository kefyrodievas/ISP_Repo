import { useState } from 'react'
import { useApi } from '../../api/apiClient'
import { formatEuro, formatNumber, formatStars } from '../../api/format'
import ApiMessage from '../../components/common/ApiMessage'

const emptyFilters = {
  phrase: '',
  category: '',
  manufacturer: '',
  minPrice: '',
  maxPrice: '',
  connector: '',
}

const PRICE_RANGE_ERROR = 'Neteisingas kainų intervalas'

function buildUrl(filters, sorting) {
  const values = {
    'frazė': filters.phrase.trim(),
    kategorija: filters.category,
    gamintojas: filters.manufacturer,
    kainaNuo: filters.minPrice,
    kainaIki: filters.maxPrice,
    jungtiesTipas: filters.connector,
    rusiavimas: sorting,
  }
  const params = new URLSearchParams(Object.entries(values).filter(([, value]) => value !== ''))

  return `/api/paieska/dalys?${params}`
}

function ComponentCard({ component }) {
  return (
    <a href={`/catalog/${component.id}`} className="catalog-card">
      <div className="catalog-card-image">
        {component.nuotrauka && <img src={component.nuotrauka} alt={component.pavadinimas} />}
        <span className="category-badge">{component.kategorija}</span>
        {component.akcijosKaina !== null && (
          <span className="discount-badge">-{formatNumber(component.nuolaida)}%</span>
        )}
      </div>

      <div className="catalog-card-body">
        <span className="catalog-card-manufacturer">{component.gamintojas}</span>
        <h3 className="catalog-card-title">{component.pavadinimas}</h3>

        <span className="rating-stars">
          {formatStars(component.reitingas)}
          <span>
            {component.atsiliepimuKiekis > 0 ? `(${component.atsiliepimuKiekis})` : '(nėra atsiliepimų)'}
          </span>
        </span>

        <div className="catalog-card-price">
          {component.kaina === null ? (
            <span className="catalog-price-unavailable">Kaina nenurodyta</span>
          ) : component.akcijosKaina !== null ? (
            <>
              <span className="catalog-price-old">{formatEuro(component.kaina)}</span>
              <span className="catalog-price-new">{formatEuro(component.akcijosKaina)}</span>
            </>
          ) : (
            <span className="catalog-price">{formatEuro(component.kaina)}</span>
          )}
        </div>
      </div>
    </a>
  )
}

function FilterSelect({ id, label, emptyLabel, options, value, onChange }) {
  return (
    <div className="catalog-filter-group">
      <label htmlFor={id}>{label}</label>
      <select id={id} value={value} onChange={(event) => onChange(event.target.value)}>
        <option value="">{emptyLabel}</option>
        {options.map((option) => (
          <option key={option} value={option}>
            {option}
          </option>
        ))}
      </select>
    </div>
  )
}

function ComponentCatalogPage() {
  const [filters, setFilters] = useState(emptyFilters)
  const [appliedFilters, setAppliedFilters] = useState(emptyFilters)
  const [sorting, setSorting] = useState('naujausi')
  const [formError, setFormError] = useState('')

  const options = useApi('/api/paieska/filtrai')
  const components = useApi(buildUrl(appliedFilters, sorting))

  const priceError =
    formError || (components.error?.message === PRICE_RANGE_ERROR ? PRICE_RANGE_ERROR : '')

  function updateFilter(name, value) {
    setFilters((current) => ({ ...current, [name]: value }))
  }

  function handleSearch(event) {
    event.preventDefault()

    if (
      filters.minPrice !== '' &&
      filters.maxPrice !== '' &&
      Number(filters.minPrice) > Number(filters.maxPrice)
    ) {
      setFormError(PRICE_RANGE_ERROR)
      return
    }

    setFormError('')
    setAppliedFilters(filters)
  }

  function handleClear() {
    setFilters(emptyFilters)
    setAppliedFilters(emptyFilters)
    setFormError('')
  }

  return (
    <section className="catalog-page">
      <div className="page-heading">
        <h1>Kompiuterio dalys</h1>
        <p>Rask ir palygink kompiuterio komponentus pagal kategoriją, gamintoją ir kainą.</p>
      </div>

      <div className="catalog-layout">
        <form className="catalog-filters" onSubmit={handleSearch}>
          <h2>Paieška ir filtrai</h2>

          <div className="catalog-filter-group">
            <label htmlFor="phrase">Paieškos frazė</label>
            <input
              id="phrase"
              type="text"
              placeholder="Pavadinimas, gamintojas, modelis"
              value={filters.phrase}
              onChange={(event) => updateFilter('phrase', event.target.value)}
            />
          </div>

          <FilterSelect
            id="category"
            label="Kategorija"
            emptyLabel="Visos kategorijos"
            options={options.data?.kategorijos ?? []}
            value={filters.category}
            onChange={(value) => updateFilter('category', value)}
          />

          <FilterSelect
            id="manufacturer"
            label="Gamintojas"
            emptyLabel="Visi gamintojai"
            options={options.data?.gamintojai ?? []}
            value={filters.manufacturer}
            onChange={(value) => updateFilter('manufacturer', value)}
          />

          <div className="catalog-filter-group">
            <label htmlFor="min-price">Kaina (€)</label>
            <div className="catalog-price-range">
              <input
                id="min-price"
                type="number"
                min="0"
                step="any"
                placeholder="Nuo"
                value={filters.minPrice}
                onChange={(event) => updateFilter('minPrice', event.target.value)}
              />
              <span>–</span>
              <input
                type="number"
                min="0"
                step="any"
                aria-label="Kaina iki"
                placeholder="Iki"
                value={filters.maxPrice}
                onChange={(event) => updateFilter('maxPrice', event.target.value)}
              />
            </div>
            {priceError && <p className="catalog-field-error" role="alert">{priceError}</p>}
          </div>

          <FilterSelect
            id="connector"
            label="Jungties tipas"
            emptyLabel="Visi jungčių tipai"
            options={options.data?.jungciuTipai ?? []}
            value={filters.connector}
            onChange={(value) => updateFilter('connector', value)}
          />

          <div className="catalog-filter-actions">
            <button type="submit" className="primary-button">
              Ieškoti
            </button>
            <button type="button" className="secondary-button" onClick={handleClear}>
              Išvalyti
            </button>
          </div>
        </form>

        <div>
          <div className="catalog-toolbar">
            <span className="catalog-results-count">
              Rasta dalių: {components.data?.length ?? '–'}
            </span>

            <div className="catalog-sort">
              <label htmlFor="sorting">Rūšiuoti</label>
              <select id="sorting" value={sorting} onChange={(event) => setSorting(event.target.value)}>
                <option value="naujausi">Naujausi</option>
                <option value="kaina-didejanciai">Kaina didėjančiai</option>
                <option value="kaina-mazejanciai">Kaina mažėjančiai</option>
                <option value="reitingas">Reitingas</option>
              </select>
            </div>
          </div>

          {components.loading || components.error ? (
            <ApiMessage
              error={components.loading ? null : components.error}
              onRetry={() => {
                components.reload()
                options.reload()
              }}
            />
          ) : components.data.length === 0 ? (
            <div className="catalog-empty">Kompiuterio dalių nėra</div>
          ) : (
            <div className="catalog-grid">
              {components.data.map((component) => (
                <ComponentCard key={component.id} component={component} />
              ))}
            </div>
          )}
        </div>
      </div>
    </section>
  )
}

export default ComponentCatalogPage
