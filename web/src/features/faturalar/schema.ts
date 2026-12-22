import { z } from 'zod'
import { cariSchema, toCariFormValues, toCariInfo, type CariInfo } from '@/features/cariler'
import { hasAtMostDecimals, parseDecimalInput, todayIstanbul } from '@/shared/utils'
import { DEFAULT_VAT_RATE, OTHER_UNIT, UNIT_NAME_MAX_LENGTH, UNITS, VAT_RATES } from './constants'
import type {
  Invoice,
  InvoiceDirection,
  InvoiceInput,
  InvoiceLineInput,
  InvoiceSource,
} from './types'

const uuidPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

/** Formda sayılar metin olarak tutulur (virgülle yazılabilsin); sunucuya giderken sayıya çevrilir. */
export const invoiceLineSchema = z
  .object({
    description: z
      .string()
      .trim()
      .min(1, 'Açıklama boş olamaz.')
      .max(500, 'En fazla 500 karakter.'),
    quantity: z
      .string()
      .refine((v) => parseDecimalInput(v) > 0, 'Miktar sıfırdan büyük olmalı.')
      .refine((v) => hasAtMostDecimals(v, 4), 'En fazla 4 ondalık.'),
    unitCode: z.string(),
    unitName: z.string().max(UNIT_NAME_MAX_LENGTH, `En fazla ${UNIT_NAME_MAX_LENGTH} karakter.`),
    unitPrice: z
      .string()
      .refine((v) => parseDecimalInput(v) >= 0, 'Geçerli bir fiyat girin.')
      .refine((v) => hasAtMostDecimals(v, 4), 'En fazla 4 ondalık.'),
    discountType: z.enum(['None', 'Rate', 'Amount']),
    discountValue: z.string(),
    vatRate: z.string().refine((v) => (VAT_RATES as readonly number[]).includes(Number(v)), {
      message: 'KDV oranı seçin.',
    }),
  })
  .superRefine((line, ctx) => {
    if (line.unitCode === OTHER_UNIT && line.unitName.trim() === '')
      ctx.addIssue({ code: 'custom', path: ['unitName'], message: 'Birim adı girin.' })
    if (line.discountType === 'None') return
    const value = parseDecimalInput(line.discountValue)
    if (Number.isNaN(value) || value < 0) {
      ctx.addIssue({
        code: 'custom',
        path: ['discountValue'],
        message: 'Geçerli bir iskonto girin.',
      })
    } else if (line.discountType === 'Rate' && value > 100) {
      ctx.addIssue({ code: 'custom', path: ['discountValue'], message: 'Oran en fazla %100.' })
    } else if (line.discountType === 'Amount') {
      const gross = parseDecimalInput(line.quantity) * parseDecimalInput(line.unitPrice)
      if (!Number.isNaN(gross) && value > Math.round(gross * 100) / 100)
        ctx.addIssue({
          code: 'custom',
          path: ['discountValue'],
          message: 'İskonto kalem tutarından büyük olamaz.',
        })
    }
  })

export const invoiceFormSchema = z
  .object({
    cariId: z.string(),
    /** Doluysa cari seçilmez; fatura kaydedilirken bu bilgilerle açılır (K-075). */
    newCari: cariSchema.nullable(),
    direction: z.enum(['Sales', 'Purchase']),
    kind: z.enum(['Normal', 'Return']),
    invoiceNo: z
      .string()
      .trim()
      .min(1, 'Fatura numarası boş olamaz.')
      .max(50, 'En fazla 50 karakter.'),
    ettn: z
      .string()
      .trim()
      .refine((v) => v === '' || uuidPattern.test(v), 'ETTN geçersiz (ör. 3f2b…-…).'),
    invoiceDate: z.string().min(1, 'Fatura tarihi boş olamaz.'),
    dueDate: z.string(),
    withholdingTenths: z.string(),
    lines: z.array(invoiceLineSchema).min(1, 'Faturada en az bir kalem olmalı.'),
  })
  .refine((v) => v.dueDate === '' || v.invoiceDate === '' || v.dueDate >= v.invoiceDate, {
    path: ['dueDate'],
    message: 'Vade, fatura tarihinden önce olamaz.',
  })
  .refine((v) => v.newCari !== null || v.cariId !== '', {
    path: ['cariId'],
    message: 'Cari seçin.',
  })

export type InvoiceLineFormValues = z.infer<typeof invoiceLineSchema>
export type InvoiceFormValues = z.infer<typeof invoiceFormSchema>

export const emptyLine = (): InvoiceLineFormValues => ({
  description: '',
  quantity: '1',
  unitCode: UNITS[0]?.code ?? OTHER_UNIT,
  unitName: '',
  unitPrice: '',
  discountType: 'None',
  discountValue: '',
  vatRate: String(DEFAULT_VAT_RATE),
})

export function emptyInvoice(
  direction: InvoiceDirection = 'Sales',
  cariId = '',
): InvoiceFormValues {
  return {
    cariId,
    direction,
    kind: 'Normal',
    invoiceNo: '',
    ettn: '',
    invoiceDate: todayIstanbul(),
    dueDate: '',
    withholdingTenths: '',
    newCari: null,
    lines: [emptyLine()],
  }
}

const decimalText = (value: number) => String(value).replace('.', ',')

export function invoiceToForm(invoice: Invoice): InvoiceFormValues {
  return {
    cariId: invoice.cariId,
    direction: invoice.direction,
    kind: invoice.kind,
    invoiceNo: invoice.invoiceNo,
    ettn: invoice.ettn ?? '',
    invoiceDate: invoice.invoiceDate,
    dueDate: invoice.dueDate ?? '',
    withholdingTenths: invoice.withholdingTenths ? String(invoice.withholdingTenths) : '',
    newCari: null,
    lines: linesToForm(invoice.lines),
  }
}

function linesToForm(lines: InvoiceLineInput[]): InvoiceLineFormValues[] {
  return lines.map((line) => ({
    description: line.description,
    quantity: decimalText(line.quantity),
    unitCode: line.unitCode ?? OTHER_UNIT,
    unitName: line.unitCode ? '' : (line.unitName ?? ''),
    unitPrice: decimalText(line.unitPrice),
    discountType: line.discountType,
    discountValue: line.discountType === 'None' ? '' : decimalText(line.discountValue),
    vatRate: String(line.vatRate),
  }))
}

/** XML önizlemesinden gelen taslak (sunucudaki InvoiceXmlDraft). */
export interface InvoiceDraft {
  direction: InvoiceDirection
  kind: Invoice['kind']
  invoiceNo: string
  ettn: string | null
  invoiceDate: string
  dueDate: string | null
  withholdingTenths: number | null
  cariId: string | null
  cariTitle: string | null
  newCari: CariInfo | null
  lines: InvoiceLineInput[]
}

/** XML taslağını forma döker; cari bulunamadıysa "yeni cari" alanları dolu gelir. */
export function draftToForm(draft: InvoiceDraft): InvoiceFormValues {
  return {
    cariId: draft.cariId ?? '',
    direction: draft.direction,
    kind: draft.kind,
    invoiceNo: draft.invoiceNo,
    ettn: draft.ettn ?? '',
    invoiceDate: draft.invoiceDate,
    dueDate: draft.dueDate ?? '',
    withholdingTenths: draft.withholdingTenths ? String(draft.withholdingTenths) : '',
    newCari: draft.cariId ? null : toCariFormValues(draft.newCari),
    lines: linesToForm(draft.lines),
  }
}

const EMPTY_GUID = '00000000-0000-0000-0000-000000000000'

export function formToInput(values: InvoiceFormValues, source?: InvoiceSource): InvoiceInput {
  return {
    ...(source ? { source } : {}),
    ...(values.newCari ? { newCari: toCariInfo(values.newCari) } : {}),
    cariId: values.newCari ? EMPTY_GUID : values.cariId,
    direction: values.direction,
    kind: values.kind,
    invoiceNo: values.invoiceNo.trim(),
    ettn: values.ettn.trim() || null,
    invoiceDate: values.invoiceDate,
    dueDate: values.dueDate || null,
    withholdingTenths: values.withholdingTenths ? Number(values.withholdingTenths) : null,
    lines: values.lines.map((line) => ({
      description: line.description.trim(),
      quantity: parseDecimalInput(line.quantity),
      unitCode: line.unitCode === OTHER_UNIT ? null : line.unitCode,
      unitName: line.unitCode === OTHER_UNIT ? line.unitName.trim() : null,
      unitPrice: parseDecimalInput(line.unitPrice),
      discountType: line.discountType,
      discountValue: line.discountType === 'None' ? 0 : parseDecimalInput(line.discountValue),
      vatRate: Number(line.vatRate),
    })),
  }
}
