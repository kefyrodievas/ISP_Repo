export function formatEuro(amount) {
  if (amount === null || amount === undefined) {
    return null
  }

  return `${amount.toLocaleString('lt-LT', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  })} €`
}
