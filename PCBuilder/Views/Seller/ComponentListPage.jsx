import { useCallback, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { useApi } from '../../Services/Api/Shared/apiClient'
import { formatNumber } from '../../Services/Utilities/Shared/format'
import ApiMessage from '../Shared/ApiMessage'
import CatalogFilters from '../Search/CatalogFilters'
import CatalogProductCard from './CatalogProductCard'
import { CATEGORY_DEPENDENT_KEYS, FILTER_KEYS, PAGE_SIZES, SORT_OPTIONS, formatFoundCount, hasActiveFilters, pageNumbers, setParam } from '../../Services/Utilities/Search/catalogUtilities'
// import { filtersUrl } from '../../Services/Api/Search/catalogApi'
// import { filtersUrl, productsUrl } from '../../Services/Api/Search/catalogApi'

function pick(searchParams, keys) {
  const params = new URLSearchParams()

  for (const [key, value] of searchParams) {
    if (keys.includes(key) && value !== '') params.append(key, value)
  }

  return params
}

export function filtersUrl(searchParams) {
  return `/api/component/filters?${pick(searchParams, FILTER_KEYS)}`
}

export function productsUrl(searchParams) {
  return `/api/component/components?${pick(searchParams, [...FILTER_KEYS, 'sort', 'page', 'pageSize'])}`
}

function rangeText(from, to, unit) {
  if (from && to) return `${formatNumber(Number(from))}–${formatNumber(Number(to))} ${unit}`
  if (from) return `nuo ${formatNumber(Number(from))} ${unit}`
  return `iki ${formatNumber(Number(to))} ${unit}`
}

// One chip per active filter value; remove() drops exactly that value.
function activeChips(params) {
  const chips = []
  const add = (key, label, remove) => chips.push({ key, label, remove })
  const fraze = params.get('phrase')
  const category = params.get('category')

  if (fraze) add('phrase', `„${fraze}“`, (next) => next.delete('phrase'))
  if (category) {
    add('category', category, (next) => {
      next.delete('category')
      CATEGORY_DEPENDENT_KEYS.forEach((key) => next.delete(key))
    })
  }
  if (params.has('priceFrom') || params.has('priceTo')) {
    add('price', `Kaina: ${rangeText(params.get('priceFrom'), params.get('priceTo'), '€')}`, (next) => {
      next.delete('priceFrom')
      next.delete('priceTo')
    })
  }
  if (params.has('inStock')) add('inStock', 'Sandėlyje', (next) => next.delete('inStock'))
  if (params.has('onSale')) add('onSale', 'Su nuolaida', (next) => next.delete('onSale'))

  for (const key of ['manufacturer', 'connector']) {
    for (const value of params.getAll(key)) {
      add(`${key}-${value}`, value, (next) => {
        const rest = next.getAll(key).filter((item) => item !== value)
        next.delete(key)
        rest.forEach((item) => next.append(key, item))
      })
    }
  }

  if (params.has('minRating')) {
    add('minRating', `${params.get('minRating')}★ ir daugiau`, (next) => next.delete('minRating'))
  }

  const dimensions = [
    ['maxWidth', 'Plotis'],
    ['maxLength', 'Ilgis'],
    ['maxDepth', 'Gylis'],
  ]
  for (const [key, label] of dimensions) {
    if (params.has(key)) add(key, `${label} iki ${formatNumber(Number(params.get(key)))} mm`, (next) => next.delete(key))
  }
  if (params.has('weightFrom') || params.has('weightTo')) {
    add('weight', `Svoris: ${rangeText(params.get('weightFrom'), params.get('weightTo'), 'kg')}`, (next) => {
      next.delete('weightFrom')
      next.delete('weightTo')
    })
  }
  if (params.has('newOnly')) add('newOnly', 'Pridėtos per 30 d.', (next) => next.delete('newOnly'))

  return chips
}

function Pagination({ page, pageCount, onPage }) {
  if (pageCount <= 1) return null

  return (
    <nav className="catalog-pagination" aria-label="Puslapiai">
      <button type="button" aria-label="Ankstesnis puslapis" disabled={page <= 1} onClick={() => onPage(page - 1)}>
        ‹
      </button>
      {pageNumbers(page, pageCount).map((item, index) =>
        item === '…' ? (
          <span key={`gap-${index}`} className="catalog-pagination-gap">…</span>
        ) : (
          <button
            key={item}
            type="button"
            className={item === page ? 'is-active' : undefined}
            aria-current={item === page ? 'page' : undefined}
            onClick={() => onPage(item)}
          >
            {item}
          </button>
        ),
      )}
      <button type="button" aria-label="Kitas puslapis" disabled={page >= pageCount} onClick={() => onPage(page + 1)}>
        ›
      </button>
    </nav>
  )
}

function ViewIcon({ list }) {
  return list ? (
    <svg viewBox="0 0 24 24" aria-hidden="true">
      <path d="M4 6h16M4 12h16M4 18h16" />
    </svg>
  ) : (
    <svg viewBox="0 0 24 24" aria-hidden="true">
      <rect x="4" y="4" width="6.5" height="6.5" rx="1" />
      <rect x="13.5" y="4" width="6.5" height="6.5" rx="1" />
      <rect x="4" y="13.5" width="6.5" height="6.5" rx="1" />
      <rect x="13.5" y="13.5" width="6.5" height="6.5" rx="1" />
    </svg>
  )
}

function ComponentCatalogPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const [filtersOpen, setFiltersOpen] = useState(false)

  const facets = useApi(filtersUrl(searchParams))
  const products = useApi(productsUrl(searchParams))

  const sorting = searchParams.get('sort') ?? 'popular'
  const pageSize = searchParams.get('pageSize') ?? String(PAGE_SIZES[0])
  const view = searchParams.get('view') === 'list' ? 'list' : 'grid'
  const chips = activeChips(searchParams)

  // Every change is a new history entry, so "Back" restores the previous filters.
  const update = useCallback((mutate, { keepPage = false } = {}) => {
    setSearchParams((current) => {
      const next = new URLSearchParams(current)
      mutate(next)
      if (!keepPage) next.delete('page')
      return next
    })
  }, [setSearchParams])

  function clearFilters() {
    update((next) => FILTER_KEYS.forEach((key) => next.delete(key)))
  }

  function goToPage(page) {
    update((next) => setParam(next, 'page', page > 1 ? String(page) : ''), { keepPage: true })
    window.scrollTo({ top: 0, behavior: 'smooth' })
  }

  const data = products.data

  return (
    <section className="catalog-page catalog-search-page">
      <div className="page-heading">
        <h1>Kompiuterio dalys</h1>
        <p>Rask ir palygink kompiuterio komponentus pagal kategoriją, gamintoją ir kainą.</p>
      </div>

      <div className="catalog-layout">
        {filtersOpen && <div className="catalog-filters-backdrop" onClick={() => setFiltersOpen(false)} />}

        <CatalogFilters
          params={searchParams}
          facets={facets.data}
          onChange={update}
          isOpen={filtersOpen}
          onClose={() => setFiltersOpen(false)}
        />

        <div className="catalog-results">
          <div className="catalog-toolbar">
            <button type="button" className="secondary-button catalog-filters-toggle" onClick={() => setFiltersOpen(true)}>
              Filtrai{chips.length > 0 ? ` (${chips.length})` : ''}
            </button>

            <span className="catalog-results-count" role="status">
              {data ? formatFoundCount(data.total) : 'Ieškoma...'}
            </span>
            <a className="register-button" href="/components/new">
              Įkelti dalį
            </a>

            <div className="catalog-toolbar-controls">
              <label className="catalog-sort">
                <span>Rūšiuoti</span>
                <select value={sorting} onChange={(event) => update((next) => next.set('sort', event.target.value))}>
                  {SORT_OPTIONS.map((option) => (
                    <option key={option.value} value={option.value}>{option.label}</option>
                  ))}
                </select>
              </label>

              <label className="catalog-sort">
                <span>Rodyti</span>
                <select value={pageSize} onChange={(event) => update((next) => next.set('pageSize', event.target.value))}>
                  {PAGE_SIZES.map((size) => (
                    <option key={size} value={size}>{size}</option>
                  ))}
                </select>
              </label>

              <div className="catalog-view-toggle" role="group" aria-label="Vaizdas">
                {[['grid', 'Tinklelis'], ['list', 'Sąrašas']].map(([value, label]) => (
                  <button
                    key={value}
                    type="button"
                    title={label}
                    aria-label={label}
                    aria-pressed={view === value}
                    onClick={() => update((next) => setParam(next, 'view', value === 'list' ? value : ''), { keepPage: true })}
                  >
                    <ViewIcon list={value === 'list'} />
                  </button>
                ))}
              </div>
            </div>
          </div>

          {chips.length > 0 && (
            <div className="catalog-active-filters">
              {chips.map((chip) => (
                <button
                  key={chip.key}
                  type="button"
                  className="catalog-chip"
                  aria-label={`Pašalinti filtrą ${chip.label}`}
                  onClick={() => update(chip.remove)}
                >
                  {chip.label} <span aria-hidden="true">×</span>
                </button>
              ))}
              <button type="button" className="catalog-clear-all" onClick={clearFilters}>
                Išvalyti visus
              </button>
            </div>
          )}

          {products.error || !data ? (
            <ApiMessage
              error={products.loading ? null : products.error}
              onRetry={() => {
                products.reload()
                facets.reload()
              }}
            />
          ) : data.items.length === 0 ? (
            <div className="catalog-empty catalog-empty-state">
              {/* ALT [dalių nėra]: without filters the catalog itself is empty. */}
              <p>
                {hasActiveFilters(searchParams)
                  ? 'Pagal pasirinktus filtrus prekių nerasta'
                  : 'Kompiuterio dalių nėra'}
              </p>
              {hasActiveFilters(searchParams) && (
                <button type="button" className="primary-button" onClick={clearFilters}>
                  Išvalyti filtrus
                </button>
              )}
            </div>
          ) : (
            <>
              <div
                className={view === 'list' ? 'catalog-grid is-list' : 'catalog-grid'}
                aria-busy={products.loading}
              >
                {data.items.map((product) => (
                  <CatalogProductCard key={product.id} product={product} view={view} />
                ))}
              </div>
              <Pagination page={data.page} pageCount={data.pageCount} onPage={goToPage} />
            </>
          )}
        </div>
      </div>
    </section>
  )
}

export default ComponentCatalogPage
