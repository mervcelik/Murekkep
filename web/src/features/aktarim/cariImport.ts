import {
  cariSchema,
  toCariFormValues,
  toCariInfo,
  type CariFormValues,
  type CariInfo,
} from '@/features/cariler'
import type { CariImportRow } from './types'

export type CariField = keyof CariFormValues

/** Ekranda düzenlenen aktarım satırı. */
export interface EditableCariRow {
  key: string
  /** Excel'deki satır numarası. */
  rowNo: number
  values: CariFormValues
  /**
   * Sunucunun bildirdiği ama istemcinin kendi hesaplayamadığı hatalar ("zaten kayıtlı").
   * Alan değeri değişince düşer.
   */
  serverErrors: { field: CariField; message: string; value: string }[]
}

export type RowErrors = Partial<Record<CariField, string>>

export const DUPLICATE_MESSAGE = 'Bu vergi numarası listede birden fazla kez geçiyor.'

export function toEditableRows(rows: CariImportRow[]): EditableCariRow[] {
  return rows.map((row) => {
    const values = toCariFormValues(row.values)
    return {
      key: `r${row.rowNo}`,
      rowNo: row.rowNo,
      values,
      serverErrors: row.errors
        .filter((e) => e.code === 'EXISTS' && e.field in values)
        .map((e) => ({
          field: e.field as CariField,
          message: e.message,
          value: values[e.field as CariField],
        })),
    }
  })
}

/**
 * Satır hataları: alan kuralları (cari formuyla aynı şema), listede tekrar eden vergi numarası ve sunucudan gelen
 * "zaten kayıtlı" hatası. Sunucu kayıtta aynı kuralları tekrar uygular (K-076).
 */
export function validateRows(rows: EditableCariRow[]): Map<string, RowErrors> {
  const counts = new Map<string, number>()
  for (const row of rows) {
    const tax = row.values.taxNumber.trim()
    if (tax) counts.set(tax, (counts.get(tax) ?? 0) + 1)
  }

  const result = new Map<string, RowErrors>()
  for (const row of rows) {
    const errors: RowErrors = {}
    const parsed = cariSchema.safeParse(row.values)
    if (!parsed.success)
      for (const issue of parsed.error.issues) {
        const field = issue.path[0] as CariField
        errors[field] ??= issue.message
      }
    const tax = row.values.taxNumber.trim()
    if (!errors.taxNumber && tax && (counts.get(tax) ?? 0) > 1) errors.taxNumber = DUPLICATE_MESSAGE
    for (const e of row.serverErrors)
      if (!errors[e.field] && row.values[e.field] === e.value) errors[e.field] = e.message
    if (Object.keys(errors).length > 0) result.set(row.key, errors)
  }
  return result
}

/** Kayıt isteğindeki "rows[3].taxNumber" hatalarını satırlara geri yazar. */
export function applyCommitErrors(
  rows: EditableCariRow[],
  fieldErrors: Record<string, string>,
): EditableCariRow[] {
  const byIndex = new Map<number, { field: CariField; message: string }[]>()
  for (const [key, message] of Object.entries(fieldErrors)) {
    const match = /^rows\[(\d+)\]\.(\w+)$/.exec(key)
    if (!match) continue
    const index = Number(match[1])
    const list = byIndex.get(index) ?? []
    list.push({ field: match[2] as CariField, message })
    byIndex.set(index, list)
  }
  return rows.map((row, i) => {
    const errors = byIndex.get(i)
    if (!errors) return row
    return {
      ...row,
      serverErrors: [
        ...row.serverErrors,
        ...errors
          .filter((e) => e.field in row.values)
          .map((e) => ({ ...e, value: row.values[e.field] })),
      ],
    }
  })
}

export const toCommitRows = (rows: EditableCariRow[]): CariInfo[] =>
  rows.map((r) => toCariInfo(r.values))

export const COLUMN_LABELS: Record<CariField, string> = {
  title: 'Ünvan',
  taxNumber: 'Vergi No / TCKN',
  taxOffice: 'Vergi dairesi',
  email: 'E-posta',
  phone: 'Telefon',
  address: 'Adres',
  city: 'İl',
  district: 'İlçe',
  contactPerson: 'Yetkili',
  note: 'Not',
}
