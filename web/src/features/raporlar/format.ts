const priceFormat = new Intl.NumberFormat('tr-TR', {
  minimumFractionDigits: 2,
  maximumFractionDigits: 4,
})
const quantityFormat = new Intl.NumberFormat('tr-TR', { maximumFractionDigits: 4 })

/** Birim fiyat: 2–4 hane ("12,5 → 12,50 ₺", "0,1234 ₺"). Boş değer "—". */
export const formatPrice = (value: number | null | undefined) =>
  value === null || value === undefined ? '—' : `${priceFormat.format(value)} ₺`

export const formatQuantity = (value: number) => quantityFormat.format(value)

/** Vadeye kalan gün: "Bugün", "3 gün kaldı", "5 gün geçti". */
export function daysLabel(days: number): string {
  if (days === 0) return 'Bugün'
  return days > 0 ? `${days} gün kaldı` : `${-days} gün geçti`
}

export const MONTHS = [
  'Ocak',
  'Şubat',
  'Mart',
  'Nisan',
  'Mayıs',
  'Haziran',
  'Temmuz',
  'Ağustos',
  'Eylül',
  'Ekim',
  'Kasım',
  'Aralık',
]

/** Seçilebilir yıllar: gelecek yıl ve geriye 6 yıl. */
export const reportYears = (current: number) => Array.from({ length: 8 }, (_, i) => current + 1 - i)

/** Birim fiyat aramasında en az karakter (sunucudaki kuralla aynı). */
export const MIN_SEARCH = 2
