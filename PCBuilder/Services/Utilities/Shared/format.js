const euroFormat = new Intl.NumberFormat('lt-LT', { style: 'currency', currency: 'EUR' })
const numberFormat = new Intl.NumberFormat('lt-LT')

export function formatEuro(amount) {
  if (amount === null || amount === undefined) {
    return null
  }

  return euroFormat.format(amount)
}

export function formatNumber(value) {
  return numberFormat.format(value)
}

export function formatDate(value) {
  return value.slice(0, 10)
}

export function toDateInput(date) {
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')

  return `${date.getFullYear()}-${month}-${day}`
}

export function formatStars(rating) {
  const full = Math.round(rating)

  return '★'.repeat(full) + '☆'.repeat(5 - full)
}
