import type { CariInfo } from '@/features/cariler'
import type { InvoiceDraft } from '@/features/faturalar'

export interface ImportWarning {
  code: string
  message: string
}

export interface XmlTotals {
  netTotal: number
  vatTotal: number
  grandTotal: number
  withholdingAmount: number
  payableTotal: number
}

/** POST /imports/invoice-xml/preview — kaydetmez. */
export interface InvoiceXmlPreview {
  fileId: string
  fileName: string
  profileId: string
  typeCode: string
  draft: InvoiceDraft
  xmlTotals: XmlTotals
  calculatedTotals: XmlTotals
  notes: string[]
  warnings: ImportWarning[]
}

export type CariImportErrorCode = 'INVALID' | 'DUPLICATE' | 'EXISTS'

export interface CariImportFieldError {
  field: string
  code: CariImportErrorCode
  message: string
}

export interface CariImportRow {
  rowNo: number
  values: CariInfo
  errors: CariImportFieldError[]
}

/** POST /imports/cari-excel/preview — kaydetmez. */
export interface CariExcelPreview {
  fileId: string
  fileName: string
  maxRows: number
  errorRowCount: number
  rows: CariImportRow[]
}
