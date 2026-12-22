import type { InvoiceDirection, InvoiceKind } from '@/features/faturalar'

export interface VatSplit {
  net: number
  vat: number
  gross: number
}

export interface DashboardDueItem {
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
  side: 'Receivable' | 'Payable'
  daysLeft: number
}

export interface DashboardDueList {
  from: string
  to: string
  count: number
  receivableTotal: number
  payableTotal: number
  items: DashboardDueItem[]
}

export interface DashboardInvoice {
  id: string
  direction: InvoiceDirection
  kind: InvoiceKind
  invoiceNo: string
  invoiceDate: string
  cariTitle: string
  grandTotal: number
}

/** GET /dashboard/summary (K-040, K-041, K-073). */
export interface DashboardSummary {
  today: string
  totalReceivable: number
  totalPayable: number
  monthStart: string
  monthEnd: string
  monthSales: VatSplit
  monthPurchases: VatSplit
  upcoming: DashboardDueList
  overdue: DashboardDueList
  lastInvoices: DashboardInvoice[]
}
