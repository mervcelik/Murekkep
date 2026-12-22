/** VKN (10 hane) kontrol hanesi doğrulaması — sunucudaki TaxNumber ile aynı algoritma. */
export function isValidVkn(value: string): boolean {
  if (!/^\d{10}$/.test(value)) return false
  let sum = 0
  for (let i = 0; i < 9; i++) {
    const tmp = (Number(value[i]) + 9 - i) % 10
    if (tmp === 0) continue
    const weighted = (tmp * 2 ** (9 - i)) % 9
    sum += weighted === 0 ? 9 : weighted
  }
  return Number(value[9]) === (10 - (sum % 10)) % 10
}

/** TCKN (11 hane) doğrulaması. */
export function isValidTckn(value: string): boolean {
  if (!/^[1-9]\d{10}$/.test(value)) return false
  const d = [...value].map(Number)
  const at = (i: number) => d[i] ?? 0
  const odd = at(0) + at(2) + at(4) + at(6) + at(8)
  const even = at(1) + at(3) + at(5) + at(7)
  const tenth = (((odd * 7 - even) % 10) + 10) % 10
  if (d[9] !== tenth) return false
  return d[10] === d.slice(0, 10).reduce((a, b) => a + b, 0) % 10
}

export function isValidTaxNumber(value: string): boolean {
  return isValidVkn(value) || isValidTckn(value)
}
