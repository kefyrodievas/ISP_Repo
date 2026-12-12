export function quantityError(quantity, stock, current) {
  if (!Number.isInteger(stock) || stock < 0) return 'Nepavyko nustatyti likučio.'
  if (stock === 0) return 'Šios prekės sandėlyje nebėra.'
  if (!Number.isInteger(quantity) || quantity < 1) return 'Įveskite sveiką skaičių nuo 1.'
  const limit = Math.min(stock, 100)
  if (current > stock) return `Sandėlyje liko ${stock} vnt. Patikrinkite kiekį krepšelyje.`
  if (current >= limit) return `Krepšelyje jau yra maksimalus kiekis (${limit} vnt.).`
  if (quantity + current > limit) {
    return current
      ? `Krepšelyje jau yra ${current} vnt. Galite pridėti dar ${limit - current} vnt.`
      : `Galite įdėti iki ${limit} vnt.`
  }
  return ''
}
