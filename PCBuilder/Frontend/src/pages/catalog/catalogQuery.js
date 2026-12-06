// The catalogue keeps its whole state in the URL; the keys match the API query parameters.

export const DIMENSION_KEYS = ['maxWidth', 'maxLength', 'maxDepth', 'weightFrom', 'weightTo']

export const FILTER_KEYS = [
  'phrase',
  'category',
  'priceFrom',
  'priceTo',
  'inStock',
  'onSale',
  'manufacturer',
  'connector',
  'minRating',
  ...DIMENSION_KEYS,
  'newOnly',
]

// Changing the category drops the filters whose values depend on it.
export const CATEGORY_DEPENDENT_KEYS = ['connector', ...DIMENSION_KEYS]

export const SORT_OPTIONS = [
  { value: 'popular', label: 'Populiariausios' },
  { value: 'cheapest', label: 'Pigiausios' },
  { value: 'most-expensive', label: 'Brangiausios' },
  { value: 'newest', label: 'Naujausios' },
  { value: 'name', label: 'Pavadinimas A–Z' },
]

export const PAGE_SIZES = [12, 24, 48]

export const RANGE_ERROR = 'Neteisingas intervalas'

const SOCKET_CATEGORIES = ['Procesorius', 'Motininė plokštė', 'Procesoriaus aušintuvas']

export function connectorTitle(category) {
  if (SOCKET_CATEGORIES.includes(category)) return 'Lizdas'
  if (category === 'Operatyvioji atmintis') return 'Atminties tipas'
  return 'Jungtys'
}

function pick(searchParams, keys) {
  const params = new URLSearchParams()

  for (const [key, value] of searchParams) {
    if (keys.includes(key) && value !== '') params.append(key, value)
  }

  return params
}

export function filtersUrl(searchParams) {
  return `/api/catalog/filters?${pick(searchParams, FILTER_KEYS)}`
}

export function productsUrl(searchParams) {
  return `/api/catalog/parts?${pick(searchParams, [...FILTER_KEYS, 'sort', 'page', 'pageSize'])}`
}

export function setParam(params, key, value) {
  if (value === '' || value === null || value === undefined) {
    params.delete(key)
  } else {
    params.set(key, value)
  }
}

export function toggleParam(params, key, value) {
  const values = params.getAll(key)
  params.delete(key)

  for (const item of values.includes(value) ? values.filter((v) => v !== value) : [...values, value]) {
    params.append(key, item)
  }
}

export function hasActiveFilters(searchParams) {
  return FILTER_KEYS.some((key) => searchParams.has(key))
}

export function isInvalidRange(from, to) {
  return from !== '' && to !== '' && Number(from) > Number(to)
}

export function formatFoundCount(count) {
  const lastTwo = count % 100
  const last = count % 10
  const word = last === 1 && lastTwo !== 11
    ? 'prekė'
    : last >= 2 && last <= 9 && (lastTwo < 12 || lastTwo > 19)
      ? 'prekės'
      : 'prekių'

  return `Rasta ${count} ${word}`
}

// Page numbers with gaps, e.g. 1 … 4 5 6 … 10.
export function pageNumbers(current, total) {
  const pages = []

  for (let page = 1; page <= total; page += 1) {
    if (page === 1 || page === total || Math.abs(page - current) <= 1) {
      pages.push(page)
    } else if (pages.at(-1) !== '…') {
      pages.push('…')
    }
  }

  return pages
}
