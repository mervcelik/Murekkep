import type { DiscountType, InvoiceDirection, InvoiceKind } from './types'

export const FATURALAR_PATH = '/panel/faturalar'
export const faturaPath = (id: string) => `${FATURALAR_PATH}/${id}`
export const faturaEditPath = (id: string) => `${FATURALAR_PATH}/${id}/duzenle`
export const yeniFaturaPath = (direction?: InvoiceDirection, cariId?: string) => {
  const params = new URLSearchParams()
  if (direction) params.set('yon', direction === 'Sales' ? 'satis' : 'alis')
  if (cariId) params.set('cari', cariId)
  const query = params.toString()
  return `${FATURALAR_PATH}/yeni${query ? `?${query}` : ''}`
}

/** UBL birim kodları — sunucudaki UnitCodes ile aynı liste (K-062). */
export const UNITS: readonly { code: string; name: string }[] = [
  { code: 'C62', name: 'Adet' },
  { code: 'KGM', name: 'Kg' },
  { code: 'HUR', name: 'Saat' },
  { code: 'LTR', name: 'Litre' },
  { code: 'MTR', name: 'Metre' },
  { code: 'MTK', name: 'm²' },
  { code: 'MTQ', name: 'm³' },
  { code: 'DAY', name: 'Gün' },
  { code: 'MON', name: 'Ay' },
  { code: 'PA', name: 'Paket' },
  { code: 'BX', name: 'Kutu' },
  { code: 'SET', name: 'Set' },
  { code: 'TNE', name: 'Ton' },
  { code: 'KWH', name: 'kWh' },
]
/** Formda "Diğer" birim seçimi (sunucuya unitCode = null + serbest unitName gider). */
export const OTHER_UNIT = 'DIGER'
export const UNIT_NAME_MAX_LENGTH = 30

export const VAT_RATES = [0, 1, 10, 20] as const
export const DEFAULT_VAT_RATE = 20
export const WITHHOLDING_TENTHS = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10] as const

export const DIRECTION_LABELS: Record<InvoiceDirection, string> = {
  Sales: 'Satış',
  Purchase: 'Alış',
}

export const KIND_LABELS: Record<InvoiceKind, string> = {
  Normal: 'Normal',
  Return: 'İade',
}

export const DISCOUNT_LABELS: Record<DiscountType, string> = {
  None: 'Yok',
  Rate: '%',
  Amount: '₺',
}

export function invoiceTypeLabel(direction: InvoiceDirection, kind: InvoiceKind): string {
  return `${DIRECTION_LABELS[direction]}${kind === 'Return' ? ' iade' : ''} faturası`
}

export const OFFICIAL_PDF_MAX_BYTES = 10 * 1024 * 1024
