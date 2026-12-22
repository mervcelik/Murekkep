import type { CariInfo } from '@/features/cariler'
import type { PagedList } from '@/shared/api/types'

export type InvoiceDirection = 'Sales' | 'Purchase'
export type InvoiceKind = 'Normal' | 'Return'
export type InvoiceSource = 'Manual' | 'Xml'
export type DiscountType = 'None' | 'Rate' | 'Amount'
export type DebitCredit = 'Debit' | 'Credit'

/** Sunucuya giden kalem. Tutar alanları yoktur: sunucu hesaplar. */
export interface InvoiceLineInput {
  description: string
  quantity: number
  unitCode: string | null
  unitName: string | null
  unitPrice: number
  discountType: DiscountType
  discountValue: number
  vatRate: number
}

export interface InvoiceInput {
  cariId: string
  direction: InvoiceDirection
  kind: InvoiceKind
  invoiceNo: string
  ettn: string | null
  invoiceDate: string
  dueDate: string | null
  withholdingTenths: number | null
  lines: InvoiceLineInput[]
  /** Sadece oluştururken: XML'den girişte "Xml" (K-034). */
  source?: InvoiceSource
  /** Sadece oluştururken: cari bulunamadıysa fatura ile birlikte açılacak cari (K-075). */
  newCari?: CariInfo | null
}

export interface InvoiceLine extends InvoiceLineInput {
  id: string
  lineNo: number
  unitName: string
  grossAmount: number
  discountAmount: number
  netAmount: number
  vatAmount: number
  lineTotal: number
}

export interface InvoiceNote {
  id: string
  text: string
  authorName: string
  createdAt: string
}

export interface VatBreakdownItem {
  vatRate: number
  netAmount: number
  vatAmount: number
}

export interface OfficialPdf {
  fileName: string
  size: number
  uploadedAt: string
}

export interface Invoice {
  id: string
  cariId: string
  cariTitle: string
  direction: InvoiceDirection
  kind: InvoiceKind
  source: InvoiceSource
  invoiceNo: string
  ettn: string | null
  invoiceDate: string
  dueDate: string | null
  withholdingTenths: number | null
  grossTotal: number
  discountTotal: number
  netTotal: number
  vatTotal: number
  grandTotal: number
  withholdingAmount: number
  payableTotal: number
  currency: string
  debitCredit: DebitCredit
  lines: InvoiceLine[]
  vatBreakdown: VatBreakdownItem[]
  notes: InvoiceNote[]
  officialPdf: OfficialPdf | null
  createdAt: string
  updatedAt: string | null
}

export interface InvoiceListItem {
  id: string
  direction: InvoiceDirection
  kind: InvoiceKind
  invoiceNo: string
  invoiceDate: string
  dueDate: string | null
  cariId: string
  cariTitle: string
  grandTotal: number
  payableTotal: number
  hasOfficialPdf: boolean
}

export interface InvoiceListParams {
  direction?: InvoiceDirection
  from?: string
  to?: string
  cariId?: string
  search?: string
  page: number
  pageSize: number
}

export type InvoicePage = PagedList<InvoiceListItem>
