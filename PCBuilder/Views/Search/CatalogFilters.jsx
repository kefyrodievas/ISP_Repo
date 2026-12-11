import { useEffect, useState } from 'react'
import { formatNumber } from '../../Services/Utilities/Shared/format'
import { CATEGORY_DEPENDENT_KEYS, RANGE_ERROR, connectorTitle, isInvalidRange, setParam, toggleParam } from '../../Services/Utilities/Search/catalogUtilities'

const DEBOUNCE_MS = 400
const VISIBLE_MANUFACTURERS = 5

// Local copy of a URL value while the user types; it follows the URL when the URL changes elsewhere.
function useDraft(urlValue, normalize = (value) => value) {
  const [draft, setDraft] = useState(urlValue)
  const [seenUrlValue, setSeenUrlValue] = useState(urlValue)

  if (urlValue !== seenUrlValue) {
    setSeenUrlValue(urlValue)
    if (normalize(draft) !== urlValue) {
      setDraft(urlValue)
    }
  }

  return [draft, setDraft]
}

function useDebouncedCommit(isPending, commit) {
  useEffect(() => {
    if (!isPending) return undefined

    const timer = setTimeout(commit, DEBOUNCE_MS)
    return () => clearTimeout(timer)
  }, [isPending, commit])
}

function FilterSection({ title, children }) {
  return (
    <details className="catalog-filter-section" open>
      <summary>{title}</summary>
      <div className="catalog-filter-section-body">{children}</div>
    </details>
  )
}

function FilterOption({ type, name, label, count, checked, onChange }) {
  const disabled = count === 0 && !checked

  return (
    <label className={disabled ? 'catalog-filter-option is-empty' : 'catalog-filter-option'}>
      <input type={type} name={name} checked={checked} disabled={disabled} onChange={onChange} />
      <span className="catalog-filter-option-label">{label}</span>
      {count !== undefined && <span className="catalog-filter-count">{count}</span>}
    </label>
  )
}

function SearchFilter({ params, onChange }) {
  const urlValue = params.get('phrase') ?? ''
  const normalize = (value) => value.trim()
  const [draft, setDraft] = useDraft(urlValue, normalize)

  useDebouncedCommit(normalize(draft) !== urlValue, () =>
    onChange((next) => setParam(next, 'phrase', normalize(draft))))

  return (
    <div className="catalog-search-field">
      <svg viewBox="0 0 24 24" aria-hidden="true">
        <circle cx="11" cy="11" r="7" />
        <path d="m20 20-3.5-3.5" />
      </svg>
      <input
        type="search"
        aria-label="Paieška"
        placeholder="Pavadinimas, gamintojas, modelis"
        value={draft}
        onChange={(event) => setDraft(event.target.value)}
      />
    </div>
  )
}

function RangeFilter({ params, onChange, fromKey, toKey, unit, bounds, withSlider }) {
  const fromUrl = params.get(fromKey) ?? ''
  const toUrl = params.get(toKey) ?? ''
  const [from, setFrom] = useDraft(fromUrl)
  const [to, setTo] = useDraft(toUrl)
  const invalid = isInvalidRange(from, to)

  function commit() {
    if (isInvalidRange(from, to)) return

    onChange((next) => {
      setParam(next, fromKey, from)
      setParam(next, toKey, to)
    })
  }

  useDebouncedCommit(!invalid && (from !== fromUrl || to !== toUrl), commit)

  const low = from === '' ? bounds?.min : Number(from)
  const high = to === '' ? bounds?.max : Number(to)

  return (
    <div className="catalog-range">
      {withSlider && bounds && bounds.max > bounds.min && (
        <div className="catalog-range-slider">
          <input
            type="range"
            aria-label={`Kaina nuo, ${unit}`}
            min={bounds.min}
            max={bounds.max}
            value={Math.min(Math.max(low, bounds.min), bounds.max)}
            onChange={(event) => {
              const value = Math.min(Number(event.target.value), high)
              setFrom(value <= bounds.min ? '' : String(value))
            }}
            onPointerUp={commit}
          />
          <input
            type="range"
            aria-label={`Kaina iki, ${unit}`}
            min={bounds.min}
            max={bounds.max}
            value={Math.max(Math.min(high, bounds.max), bounds.min)}
            onChange={(event) => {
              const value = Math.max(Number(event.target.value), low)
              setTo(value >= bounds.max ? '' : String(value))
            }}
            onPointerUp={commit}
          />
        </div>
      )}

      <div className="catalog-price-range">
        <input
          type="number"
          min="0"
          step="any"
          aria-label={`Nuo, ${unit}`}
          aria-invalid={invalid}
          placeholder={bounds ? `nuo ${formatNumber(bounds.min)}` : 'nuo'}
          value={from}
          onChange={(event) => setFrom(event.target.value)}
        />
        <span>–</span>
        <input
          type="number"
          min="0"
          step="any"
          aria-label={`Iki, ${unit}`}
          aria-invalid={invalid}
          placeholder={bounds ? `iki ${formatNumber(bounds.max)}` : 'iki'}
          value={to}
          onChange={(event) => setTo(event.target.value)}
        />
        <span>{unit}</span>
      </div>

      {invalid && <p className="catalog-field-error" role="alert">{RANGE_ERROR}</p>}
    </div>
  )
}

function MaxFilter({ params, onChange, paramKey, label, max }) {
  const urlValue = params.get(paramKey) ?? ''
  const [draft, setDraft] = useDraft(urlValue)

  useDebouncedCommit(draft !== urlValue, () =>
    onChange((next) => setParam(next, paramKey, draft)))

  return (
    <label className="catalog-dimension-field">
      <span>{label}</span>
      <input
        type="number"
        min="0"
        step="any"
        placeholder={`iki ${formatNumber(max)}`}
        value={draft}
        onChange={(event) => setDraft(event.target.value)}
      />
    </label>
  )
}

function CatalogFilters({ params, facets, onChange, isOpen, onClose }) {
  const [showAllManufacturers, setShowAllManufacturers] = useState(false)

  const category = params.get('category') ?? ''
  const manufacturers = facets?.manufacturers ?? []
  const connectors = facets?.connectors ?? []
  const selectedManufacturers = params.getAll('manufacturer')
  const selectedConnectors = params.getAll('connector')
  const visibleManufacturers = showAllManufacturers
    ? manufacturers
    : manufacturers.slice(0, VISIBLE_MANUFACTURERS)

  function selectCategory(value) {
    onChange((next) => {
      setParam(next, 'category', value)
      CATEGORY_DEPENDENT_KEYS.forEach((key) => next.delete(key))
    })
  }

  return (
    <aside className={isOpen ? 'catalog-filters is-open' : 'catalog-filters'} aria-label="Filtrai">
      <div className="catalog-filters-header">
        <h2>Filtrai</h2>
        <button type="button" className="catalog-filters-close" aria-label="Uždaryti filtrus" onClick={onClose}>
          ×
        </button>
      </div>

      <FilterSection title="Paieška">
        <SearchFilter params={params} onChange={onChange} />
      </FilterSection>

      <FilterSection title="Kategorija">
        <FilterOption
          type="radio"
          name="category"
          label="Visos kategorijos"
          checked={category === ''}
          onChange={() => selectCategory('')}
        />
        {(facets?.categories ?? []).map((item) => (
          <FilterOption
            key={item.value}
            type="radio"
            name="category"
            label={item.value}
            count={item.count}
            checked={category === item.value}
            onChange={() => selectCategory(item.value)}
          />
        ))}
      </FilterSection>

      <FilterSection title="Kaina">
        <RangeFilter
          key={category}
          params={params}
          onChange={onChange}
          fromKey="priceFrom"
          toKey="priceTo"
          unit="€"
          bounds={facets?.price}
          withSlider
        />
      </FilterSection>

      <FilterSection title="Prekių buvimas">
        <FilterOption
          type="radio"
          name="inStock"
          label="Sandėlyje"
          count={facets?.inStock}
          checked={params.has('inStock')}
          onChange={() => onChange((next) => next.set('inStock', 'true'))}
        />
        <FilterOption
          type="radio"
          name="inStock"
          label="Visos"
          count={facets?.all}
          checked={!params.has('inStock')}
          onChange={() => onChange((next) => next.delete('inStock'))}
        />
      </FilterSection>

      <FilterSection title="Akcijos">
        <FilterOption
          type="checkbox"
          label="Tik prekės su nuolaida"
          count={facets?.onSale}
          checked={params.has('onSale')}
          onChange={() => onChange((next) => setParam(next, 'onSale', next.has('onSale') ? '' : 'true'))}
        />
      </FilterSection>

      {manufacturers.length > 0 && (
        <FilterSection title="Gamintojas">
          {visibleManufacturers.map((item) => (
            <FilterOption
              key={item.value}
              type="checkbox"
              label={item.value}
              count={item.count}
              checked={selectedManufacturers.includes(item.value)}
              onChange={() => onChange((next) => toggleParam(next, 'manufacturer', item.value))}
            />
          ))}
          {manufacturers.length > VISIBLE_MANUFACTURERS && (
            <button
              type="button"
              className="catalog-show-more"
              onClick={() => setShowAllManufacturers((current) => !current)}
            >
              {showAllManufacturers ? 'Rodyti mažiau' : `Rodyti daugiau (${manufacturers.length - VISIBLE_MANUFACTURERS})`}
            </button>
          )}
        </FilterSection>
      )}

      {connectors.length > 0 && (
        <FilterSection title={connectorTitle(category)}>
          {connectors.map((item) => (
            <FilterOption
              key={item.value}
              type="checkbox"
              label={item.value}
              count={item.count}
              checked={selectedConnectors.includes(item.value)}
              onChange={() => onChange((next) => toggleParam(next, 'connector', item.value))}
            />
          ))}
        </FilterSection>
      )}

      <FilterSection title="Reitingas">
        <FilterOption
          type="radio"
          name="rating"
          label="Visi"
          checked={!params.has('minRating')}
          onChange={() => onChange((next) => next.delete('minRating'))}
        />
        {(facets?.ratings ?? []).map((item) => (
          <FilterOption
            key={item.value}
            type="radio"
            name="rating"
            label={
              <>
                <span className="catalog-filter-stars">{'★'.repeat(item.value)}</span> ir daugiau
              </>
            }
            count={item.count}
            checked={params.get('minRating') === String(item.value)}
            onChange={() => onChange((next) => next.set('minRating', String(item.value)))}
          />
        ))}
      </FilterSection>

      {facets?.dimensions && (
        <FilterSection title="Matmenys ir svoris">
          <MaxFilter params={params} onChange={onChange} paramKey="maxWidth" label="Plotis, mm" max={facets.dimensions.maxWidth} />
          <MaxFilter params={params} onChange={onChange} paramKey="maxLength" label="Ilgis, mm" max={facets.dimensions.maxLength} />
          <MaxFilter params={params} onChange={onChange} paramKey="maxDepth" label="Gylis, mm" max={facets.dimensions.maxDepth} />
          <span className="catalog-dimension-label">Svoris</span>
          <RangeFilter
            params={params}
            onChange={onChange}
            fromKey="weightFrom"
            toKey="weightTo"
            unit="kg"
            bounds={{ min: facets.dimensions.minWeight, max: facets.dimensions.maxWeight }}
          />
        </FilterSection>
      )}

      <FilterSection title="Naujienos">
        <FilterOption
          type="checkbox"
          label="Pridėtos per 30 d."
          count={facets?.newItems}
          checked={params.has('newOnly')}
          onChange={() => onChange((next) => setParam(next, 'newOnly', next.has('newOnly') ? '' : 'true'))}
        />
      </FilterSection>
    </aside>
  )
}

export default CatalogFilters
