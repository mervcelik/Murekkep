import { z } from 'zod'
import { optionalEmailSchema, taxNumberSchema } from '@/shared/validation/schemas'
import type { CariInfo } from './types'

const optional = (max: number, label: string) =>
  z.string().trim().max(max, `${label} en fazla ${max} karakter olabilir.`)

/** Sunucudaki CariInfoValidator ile aynı kurallar: sadece ünvan ve vergi no zorunlu. */
export const cariSchema = z.object({
  title: z
    .string()
    .trim()
    .min(1, 'Ünvan boş olamaz.')
    .max(250, 'Ünvan en fazla 250 karakter olabilir.'),
  taxNumber: taxNumberSchema,
  taxOffice: optional(100, 'Vergi dairesi'),
  email: optionalEmailSchema,
  phone: optional(30, 'Telefon'),
  address: optional(500, 'Adres'),
  city: optional(50, 'İl'),
  district: optional(50, 'İlçe'),
  contactPerson: optional(150, 'Yetkili kişi'),
  note: optional(2000, 'Not'),
})
export type CariFormValues = z.infer<typeof cariSchema>

export const CARI_FIELDS = [
  'title',
  'taxNumber',
  'taxOffice',
  'email',
  'phone',
  'address',
  'city',
  'district',
  'contactPerson',
  'note',
] as const

export function toCariFormValues(cari?: Partial<CariInfo> | null): CariFormValues {
  return Object.fromEntries(CARI_FIELDS.map((f) => [f, cari?.[f] ?? ''])) as CariFormValues
}

/** Boşlukları temizler; boş isteğe bağlı alanları null gönderir. */
export function toCariInfo(values: CariFormValues): CariInfo {
  const orNull = (v: string) => (v.trim() === '' ? null : v.trim())
  return {
    title: values.title.trim(),
    taxNumber: values.taxNumber.trim(),
    taxOffice: orNull(values.taxOffice),
    email: orNull(values.email),
    phone: orNull(values.phone),
    address: orNull(values.address),
    city: orNull(values.city),
    district: orNull(values.district),
    contactPerson: orNull(values.contactPerson),
    note: orNull(values.note),
  }
}
