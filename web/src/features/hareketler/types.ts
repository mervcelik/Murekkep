/** Faturayla otomatik oluşan hareket türleri. */
export type InvoiceTransactionType =
  'SalesInvoice' | 'PurchaseInvoice' | 'SalesReturnInvoice' | 'PurchaseReturnInvoice'

/** Elle girilen hareket türleri (01-PROJE-TANIMI.md §5). */
export type ManualTransactionType =
  | 'Collection'
  | 'Payment'
  | 'ReceivedCheque'
  | 'IssuedCheque'
  | 'ReceivedNote'
  | 'IssuedNote'
  | 'DebitNote'
  | 'CreditNote'

/** Elle girilen devir (açılış bakiyesi); devir ekranından yönetilir. */
export type TransactionType = InvoiceTransactionType | ManualTransactionType | 'CarryOver'

/** Tahsilat/ödeme şekli (K-064: kasa/banka hesabı yok). */
export type PaymentMethod = 'Cash' | 'BankTransfer' | 'CreditCard'

export type DebitCredit = 'Debit' | 'Credit'

export type TransactionSourceType = 'Invoice' | 'Manual' | 'CarryOver'

/** Cari hareket listesi satırı; `balance` bu satır dahil yürüyen bakiye (pozitif B, negatif A). */
export interface CariTransactionListItem {
  id: string
  type: TransactionType
  date: string
  dueDate: string | null
  documentNo: string | null
  description: string | null
  debitCredit: DebitCredit
  amount: number
  paymentMethod: PaymentMethod | null
  instrumentNumber: string | null
  sourceType: TransactionSourceType
  sourceId: string
  balance: number
}

/** Çek/senet bilgisi (K-035, sade). Vade hareketin `dueDate` alanındadır. */
export interface Instrument {
  number: string
  bankName: string | null
  branchName: string | null
  partyName: string | null
}

export interface CariTransaction {
  id: string
  cariId: string
  cariTitle: string
  type: TransactionType
  date: string
  dueDate: string | null
  documentNo: string | null
  description: string | null
  debitCredit: DebitCredit
  amount: number
  paymentMethod: PaymentMethod | null
  instrument: Instrument | null
  sourceType: TransactionSourceType
  sourceId: string
  createdAt: string
  updatedAt: string | null
}

export interface CariTransactionInput {
  cariId: string
  type: ManualTransactionType
  date: string
  dueDate: string | null
  documentNo: string | null
  description: string | null
  amount: number
  paymentMethod: PaymentMethod | null
  instrument: Instrument | null
}

/** `balance` = Σ Borç − Σ Alacak. */
export interface CariBalance {
  cariId: string
  asOf: string | null
  debitTotal: number
  creditTotal: number
  balance: number
}
