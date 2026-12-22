import { z } from 'zod'
import { hasAtMostDecimals, parseDecimalInput, todayIstanbul } from '@/shared/utils'
import {
  DESCRIPTION_MAX_LENGTH,
  DOCUMENT_NO_MAX_LENGTH,
  hasInstrument,
  hasParty,
  hasPaymentMethod,
  isCheque,
  PAYMENT_METHODS,
} from './constants'
import type {
  CariTransaction,
  CariTransactionInput,
  ManualTransactionType,
  PaymentMethod,
} from './types'

export const MANUAL_TYPES = [
  'Collection',
  'Payment',
  'ReceivedCheque',
  'IssuedCheque',
  'ReceivedNote',
  'IssuedNote',
  'DebitNote',
  'CreditNote',
] as const satisfies readonly ManualTransactionType[]

const max = (n: number) => z.string().trim().max(n, `En fazla ${n} karakter.`)

/**
 * Hareket formu. Tutar metin olarak tutulur (virgülle yazılabilsin). Türe özel kurallar sunucudakiyle aynıdır:
 * tahsilat/ödemede ödeme şekli; çek ve senette no + vade, çekte banka zorunlu.
 */
export const transactionSchema = z
  .object({
    cariId: z.string().min(1, 'Cari seçin.'),
    type: z.enum(MANUAL_TYPES),
    date: z.string().min(1, 'Tarih boş olamaz.'),
    dueDate: z.string(),
    amount: z
      .string()
      .refine((v) => parseDecimalInput(v) > 0, 'Tutar sıfırdan büyük olmalı.')
      .refine((v) => hasAtMostDecimals(v, 2), 'En fazla 2 ondalık.'),
    paymentMethod: z.string(),
    documentNo: max(DOCUMENT_NO_MAX_LENGTH),
    description: max(DESCRIPTION_MAX_LENGTH),
    instrumentNumber: max(50),
    bankName: max(100),
    branchName: max(100),
    partyName: max(200),
  })
  .superRefine((v, ctx) => {
    const issue = (path: string, message: string) =>
      ctx.addIssue({ code: 'custom', path: [path], message })
    if (hasPaymentMethod(v.type) && !PAYMENT_METHODS.includes(v.paymentMethod as PaymentMethod))
      issue('paymentMethod', 'Ödeme şeklini seçin.')
    if (hasInstrument(v.type)) {
      if (v.instrumentNumber.trim() === '')
        issue(
          'instrumentNumber',
          isCheque(v.type) ? 'Çek numarası boş olamaz.' : 'Senet numarası boş olamaz.',
        )
      if (v.dueDate === '') issue('dueDate', 'Vade tarihi boş olamaz.')
      if (isCheque(v.type) && v.bankName.trim() === '') issue('bankName', 'Banka adı boş olamaz.')
    }
    if (v.dueDate !== '' && v.date !== '' && v.dueDate < v.date)
      issue('dueDate', 'Vade tarihi hareket tarihinden önce olamaz.')
  })

export type TransactionFormValues = z.infer<typeof transactionSchema>

/** Sunucunun alan adları → form alanları. */
export const SERVER_FIELD_MAP: Record<string, keyof TransactionFormValues> = {
  cariId: 'cariId',
  type: 'type',
  date: 'date',
  dueDate: 'dueDate',
  amount: 'amount',
  paymentMethod: 'paymentMethod',
  documentNo: 'documentNo',
  description: 'description',
  instrument: 'instrumentNumber',
  'instrument.number': 'instrumentNumber',
  'instrument.bankName': 'bankName',
  'instrument.branchName': 'branchName',
  'instrument.partyName': 'partyName',
}

const formatAmount = (amount: number) => String(amount).replace('.', ',')

export function emptyTransaction(type: ManualTransactionType, cariId = ''): TransactionFormValues {
  return {
    cariId,
    type,
    date: todayIstanbul(),
    dueDate: '',
    amount: '',
    paymentMethod: hasPaymentMethod(type) ? 'Cash' : '',
    documentNo: '',
    description: '',
    instrumentNumber: '',
    bankName: '',
    branchName: '',
    partyName: '',
  }
}

export function toFormValues(t: CariTransaction): TransactionFormValues {
  return {
    cariId: t.cariId,
    type: t.type as ManualTransactionType,
    date: t.date,
    dueDate: t.dueDate ?? '',
    amount: formatAmount(t.amount),
    paymentMethod: t.paymentMethod ?? '',
    documentNo: t.documentNo ?? '',
    description: t.description ?? '',
    instrumentNumber: t.instrument?.number ?? '',
    bankName: t.instrument?.bankName ?? '',
    branchName: t.instrument?.branchName ?? '',
    partyName: t.instrument?.partyName ?? '',
  }
}

const orNull = (v: string) => (v.trim() === '' ? null : v.trim())

/** Türde kullanılmayan alanlar gönderilmez (tür değiştirilince eski değerler formda kalabilir). */
export function toInput(v: TransactionFormValues): CariTransactionInput {
  const cheque = isCheque(v.type)
  return {
    cariId: v.cariId,
    type: v.type,
    date: v.date,
    dueDate: v.dueDate === '' ? null : v.dueDate,
    documentNo: orNull(v.documentNo),
    description: orNull(v.description),
    amount: parseDecimalInput(v.amount),
    paymentMethod: hasPaymentMethod(v.type) ? (v.paymentMethod as PaymentMethod) : null,
    instrument: hasInstrument(v.type)
      ? {
          number: v.instrumentNumber.trim(),
          bankName: cheque ? orNull(v.bankName) : null,
          branchName: cheque ? orNull(v.branchName) : null,
          partyName: hasParty(v.type) ? orNull(v.partyName) : null,
        }
      : null,
  }
}
