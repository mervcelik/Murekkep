const numberFormat = new Intl.NumberFormat('tr-TR', {
  minimumFractionDigits: 2,
  maximumFractionDigits: 2,
})

/**
 * Tutarı Türk biçiminde gösterir: 1234.5 → "1.234,50 ₺".
 * Tüm tutarlar TL'dir (K-033). Sembol sonda, aradaki boşluk normal boşluktur;
 * satır kırılmasını engellemek gerekiyorsa gösteren bileşen `white-space: nowrap` kullanır.
 */
export function formatMoney(amount: number): string {
  // -0 ve yuvarlama sonrası -0,00 durumunu "0,00 ₺" olarak göster.
  const value = Object.is(amount, -0) || Math.abs(amount) < 0.005 ? 0 : amount
  return `${numberFormat.format(value)} ₺`
}
