/** Kullanıcının yazdığı sayıyı okur: "1234,5" ve "1234.5" kabul; binlik ayırıcı ve harf geçersiz (NaN). */
export function parseDecimalInput(value: string): number {
  const text = value.trim().replace(',', '.')
  return /^[+-]?(\d+\.?\d*|\.\d+)$/.test(text) ? Number(text) : Number.NaN
}

/** Ondalık hane sayısı en fazla `digits` mi (virgül veya nokta). */
export function hasAtMostDecimals(value: string, digits: number): boolean {
  const fraction = value.trim().replace(',', '.').split('.')[1]
  return fraction === undefined || fraction.length <= digits
}
