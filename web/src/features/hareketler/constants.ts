import type { DebitCredit, ManualTransactionType, PaymentMethod, TransactionType } from './types'

export const TRANSACTION_TYPE_LABELS: Record<TransactionType, string> = {
  SalesInvoice: 'Satış faturası',
  PurchaseInvoice: 'Alış faturası',
  SalesReturnInvoice: 'Satış iade faturası',
  PurchaseReturnInvoice: 'Alış iade faturası',
  Collection: 'Tahsilat',
  Payment: 'Ödeme',
  ReceivedCheque: 'Alınan çek',
  IssuedCheque: 'Verilen çek',
  ReceivedNote: 'Alınan senet',
  IssuedNote: 'Verilen senet',
  DebitNote: 'Borç dekontu',
  CreditNote: 'Alacak dekontu',
  CarryOver: 'Devir (açılış)',
}

/** Tür seçicideki gruplar (01-PROJE-TANIMI.md §5 sırası). */
export const MANUAL_TYPE_GROUPS: { label: string; types: ManualTransactionType[] }[] = [
  { label: 'Tahsilat / Ödeme', types: ['Collection', 'Payment'] },
  { label: 'Çek', types: ['ReceivedCheque', 'IssuedCheque'] },
  { label: 'Senet', types: ['ReceivedNote', 'IssuedNote'] },
  { label: 'Dekont (düzeltme)', types: ['DebitNote', 'CreditNote'] },
]

export const PAYMENT_METHOD_LABELS: Record<PaymentMethod, string> = {
  Cash: 'Nakit',
  BankTransfer: 'Banka dekontu (Havale/EFT)',
  CreditCard: 'Kredi kartı',
}

export const PAYMENT_METHODS = Object.keys(PAYMENT_METHOD_LABELS) as PaymentMethod[]

/** Sunucudaki TransactionRules ile aynı tablo: Borç → cari şirkete borçlanır. */
const DEBIT_TYPES: TransactionType[] = [
  'SalesInvoice',
  'PurchaseReturnInvoice',
  'Payment',
  'IssuedCheque',
  'IssuedNote',
  'DebitNote',
]

export const debitCreditOf = (type: TransactionType): DebitCredit =>
  DEBIT_TYPES.includes(type) ? 'Debit' : 'Credit'

export const hasPaymentMethod = (type: TransactionType) =>
  type === 'Collection' || type === 'Payment'
export const isCheque = (type: TransactionType) =>
  type === 'ReceivedCheque' || type === 'IssuedCheque'
export const isNote = (type: TransactionType) => type === 'ReceivedNote' || type === 'IssuedNote'
export const hasInstrument = (type: TransactionType) => isCheque(type) || isNote(type)
/** Alınan çekte keşideci, alınan senette borçlu girilir. */
export const hasParty = (type: TransactionType) =>
  type === 'ReceivedCheque' || type === 'ReceivedNote'

export const DESCRIPTION_MAX_LENGTH = 500
export const DOCUMENT_NO_MAX_LENGTH = 50
