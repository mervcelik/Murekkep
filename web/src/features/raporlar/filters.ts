import type { InvoiceDirection } from '@/features/faturalar'
import type {
  BalanceSide,
  CariBalanceParams,
  DueKind,
  DueReportParams,
  DueSide,
  InvoiceKind,
  InvoiceReportParams,
  UnitPriceParams,
} from './types'

/**
 * Rapor filtreleri adres çubuğunda Türkçe parametrelerle tutulur (paylaşılabilir, ana ekran kartları doğrudan
 * filtreli rapora bağlanır). `read*` adresi API parametrelerine, `*Search` API parametrelerini adrese çevirir.
 */
export const RAPORLAR_PATH = '/panel/raporlar'

export const reportPaths = {
  cariBakiye: `${RAPORLAR_PATH}/cari-bakiye`,
  faturalar: `${RAPORLAR_PATH}/faturalar`,
  aylik: `${RAPORLAR_PATH}/aylik`,
  kdv: `${RAPORLAR_PATH}/kdv`,
  vade: `${RAPORLAR_PATH}/vade`,
  /** Sık kullanıldığı için menüde ayrı; raporlar altında değil. */
  birimFiyat: '/panel/birim-fiyat',
  ekstre: `${RAPORLAR_PATH}/ekstre`,
} as const

const isoPattern = /^\d{4}-\d{2}-\d{2}$/

const isIso = (value: string | null): value is string =>
  !!value && isoPattern.test(value) && !Number.isNaN(Date.parse(value))

/** "yyyy-MM-dd" tarihine gün ekler (takvim günü, saat dilimi etkisi yok). */
export function addDays(iso: string, days: number): string {
  const date = new Date(`${iso}T00:00:00Z`)
  date.setUTCDate(date.getUTCDate() + days)
  return date.toISOString().slice(0, 10)
}

export const yearStart = (iso: string) => `${iso.slice(0, 4)}-01-01`
export const monthStart = (iso: string) => `${iso.slice(0, 7)}-01`

function withQuery(path: string, entries: [string, string | undefined | false][]): string {
  const search = new URLSearchParams()
  for (const [key, value] of entries) if (value) search.set(key, value)
  const query = search.toString()
  return query ? `${path}?${query}` : path
}

// ---------- Cari bakiye ----------

const balanceSides: Record<string, BalanceSide> = { borclu: 'Debit', alacakli: 'Credit' }

export function readCariBalance(sp: URLSearchParams): CariBalanceParams {
  const asOf = sp.get('tarih')
  return {
    asOf: isIso(asOf) ? asOf : undefined,
    side: balanceSides[sp.get('bakiye') ?? ''] ?? 'All',
    includeZero: sp.get('sifir') === '1',
    search: sp.get('ara') ?? undefined,
  }
}

export function cariBalanceLink(p: Partial<CariBalanceParams>): string {
  return withQuery(reportPaths.cariBakiye, [
    ['tarih', p.asOf],
    ['bakiye', p.side === 'Debit' ? 'borclu' : p.side === 'Credit' ? 'alacakli' : undefined],
    ['sifir', p.includeZero && '1'],
    ['ara', p.search],
  ])
}

// ---------- Fatura listesi ----------

const kinds: Record<string, InvoiceKind> = { normal: 'Normal', iade: 'Return' }

export function readInvoiceReport(sp: URLSearchParams, today: string): InvoiceReportParams {
  const from = sp.get('bas')
  const to = sp.get('bit')
  return {
    direction: sp.get('yon') === 'alis' ? 'Purchase' : 'Sales',
    from: isIso(from) ? from : yearStart(today),
    to: isIso(to) ? to : today,
    cariId: sp.get('cari') ?? undefined,
    kind: kinds[sp.get('tur') ?? ''],
  }
}

export function invoiceReportLink(p: Partial<InvoiceReportParams>): string {
  return withQuery(reportPaths.faturalar, [
    ['yon', p.direction === 'Purchase' ? 'alis' : p.direction === 'Sales' ? 'satis' : undefined],
    ['bas', p.from],
    ['bit', p.to],
    ['cari', p.cariId],
    ['tur', p.kind === 'Return' ? 'iade' : p.kind === 'Normal' ? 'normal' : undefined],
  ])
}

// ---------- Aylık ve KDV ----------

export function readYear(sp: URLSearchParams, today: string): number {
  const year = Number(sp.get('yil'))
  return Number.isInteger(year) && year >= 2000 && year <= 2100 ? year : Number(today.slice(0, 4))
}

export function readRange(sp: URLSearchParams, today: string): { from: string; to: string } {
  const from = sp.get('bas')
  const to = sp.get('bit')
  return { from: isIso(from) ? from : yearStart(today), to: isIso(to) ? to : today }
}

// ---------- Vade ----------

const dueSides: Record<string, DueSide> = { alacak: 'Receivable', borc: 'Payable' }
const dueKinds: Record<string, DueKind> = { fatura: 'Invoice', cek: 'Cheque', senet: 'Note' }

/** Varsayılan pencere: bugün − 30 … bugün + 30. */
export function readDueReport(sp: URLSearchParams, today: string): DueReportParams {
  const from = sp.get('bas')
  const to = sp.get('bit')
  return {
    from: isIso(from) ? from : addDays(today, -30),
    to: isIso(to) ? to : addDays(today, 30),
    side: dueSides[sp.get('kapsam') ?? ''] ?? 'All',
    kind: dueKinds[sp.get('belge') ?? ''] ?? 'All',
    cariId: sp.get('cari') ?? undefined,
  }
}

const reverse = <T extends string>(map: Record<string, T>, value: T | undefined) =>
  Object.entries(map).find(([, v]) => v === value)?.[0]

export function dueReportLink(p: Partial<DueReportParams>): string {
  return withQuery(reportPaths.vade, [
    ['bas', p.from],
    ['bit', p.to],
    ['kapsam', reverse(dueSides, p.side)],
    ['belge', reverse(dueKinds, p.kind)],
    ['cari', p.cariId],
  ])
}

// ---------- Birim fiyat ----------

export function readUnitPrice(sp: URLSearchParams): UnitPriceParams {
  const from = sp.get('bas')
  const to = sp.get('bit')
  const yon = sp.get('yon')
  const direction: InvoiceDirection | undefined =
    yon === 'satis' ? 'Sales' : yon === 'alis' ? 'Purchase' : undefined
  return {
    q: sp.get('ara') ?? '',
    direction,
    from: isIso(from) ? from : undefined,
    to: isIso(to) ? to : undefined,
    cariId: sp.get('cari') ?? undefined,
  }
}

export function unitPriceLink(p: Partial<UnitPriceParams>): string {
  return withQuery(reportPaths.birimFiyat, [
    ['ara', p.q],
    ['yon', p.direction === 'Sales' ? 'satis' : p.direction === 'Purchase' ? 'alis' : undefined],
    ['bas', p.from],
    ['bit', p.to],
    ['cari', p.cariId],
  ])
}

// ---------- Ekstre ----------

export function statementLink(cariId?: string, year?: number): string {
  return withQuery(reportPaths.ekstre, [
    ['cari', cariId],
    ['yil', year ? String(year) : undefined],
  ])
}

/** Bir parametreyi değiştirip diğerlerini koruyan yardımcı (sayfa numarası sıfırlanır). */
export function patchSearch(
  sp: URLSearchParams,
  changes: Record<string, string | undefined | null>,
) {
  const next = new URLSearchParams(sp)
  for (const [key, value] of Object.entries(changes)) {
    if (value === undefined || value === null || value === '') next.delete(key)
    else next.set(key, value)
  }
  next.delete('sayfa')
  return next
}
