import { FILTER_KEYS } from '../../Utilities/Search/catalogUtilities'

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
