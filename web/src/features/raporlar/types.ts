import type { InvoiceDirection } from '@/features/faturalar'

export type InvoiceKind = 'Normal' | 'Return'
export type BalanceSide = 'All' | 'Debit' | 'Credit'
export type DueSide = 'All' | 'Receivable' | 'Payable'
export type DueKind = 'All' | 'Invoice' | 'Cheque' | 'Note'
export type DiscountType = 'None' | 'Rate' | 'Amount'

/** Sayfalı rapor yanıtı: liste alanları + filtrelenmiş kümenin tamamından hesaplanan özet. */
export interface ReportPage<TRow, TSummary> {
  items: TRow[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
  hasPrevious: boolean
  hasNext: boolean
  summary: TSummary
}

export interface CariBalanceRow {
  cariId: string
  title: string
  taxNumber: string
  isActive: boolean
  totalDebit: number
  totalCredit: number
  balance: number
}

export interface CariBalanceSummary {
  cariCount: number
  totalReceivable: number
  totalPayable: number
  netBalance: number
}

export interface InvoiceReportRow {
  id: string
  invoiceDate: string
  invoiceNo: string
  kind: InvoiceKind
  dueDate: string | null
  cariId: string
  cariTitle: string
  netTotal: number
  vatTotal: number
  grandTotal: number
  withholdingAmount: number
  payableTotal: number
}

export interface InvoiceReportSummary {
  count: number
  returnCount: number
  netTotal: number
  vatTotal: number
  grandTotal: number
  withholdingTotal: number
  payableTotal: number
}

/** KDV hariç (matrah), KDV, KDV dahil; iadeler düşülmüş. */
export interface VatSplit {
  net: number
  vat: number
  gross: number
}

export interface MonthlyReport {
  year: number
  months: { month: number; sales: VatSplit; purchases: VatSplit }[]
  salesTotal: VatSplit
  purchasesTotal: VatSplit
}

export interface VatReport {
  from: string
  to: string
  rows: { direction: InvoiceDirection; vatRate: number; net: number; vat: number }[]
  totals: { direction: InvoiceDirection; net: number; vat: number; withholding: number }[]
}

export interface DueReportRow {
  transactionId: string
  type: string
  sourceType: 'Invoice' | 'Manual' | 'CarryOver'
  sourceId: string
  dueDate: string
  date: string
  documentNo: string | null
  cariId: string
  cariTitle: string
  amount: number
  side: Exclude<DueSide, 'All'>
  daysLeft: number
}

export interface DueReportSummary {
  count: number
  receivableTotal: number
  payableTotal: number
  overdueCount: number
  overdueTotal: number
}

export interface UnitPriceRow {
  lineId: string
  invoiceId: string
  invoiceDate: string
  invoiceNo: string
  direction: InvoiceDirection
  kind: InvoiceKind
  cariId: string
  cariTitle: string
  description: string
  quantity: number
  unitName: string
  unitPrice: number
  discountType: DiscountType
  discountValue: number
  vatRate: number
}

export interface UnitPriceSummary {
  count: number
  minPrice: number | null
  maxPrice: number | null
  averagePrice: number | null
  lastPrice: number | null
  lastDate: string | null
  totalQuantity: number
}

// ---------- Sorgu parametreleri (API adlarıyla) ----------

export interface Paging {
  page: number
  pageSize: number
}

export interface CariBalanceParams {
  asOf?: string
  side: BalanceSide
  includeZero: boolean
  search?: string
}

export interface InvoiceReportParams {
  direction: InvoiceDirection
  from: string
  to: string
  cariId?: string
  kind?: InvoiceKind
}

export interface DueReportParams {
  from: string
  to: string
  side: DueSide
  kind: DueKind
  cariId?: string
}

export interface UnitPriceParams {
  q: string
  direction?: InvoiceDirection
  from?: string
  to?: string
  cariId?: string
}
