import { z } from 'zod'
import { optionalEmailSchema, taxNumberSchema } from '@/shared/validation/schemas'
import type { CompanyInfo } from './types'

const optional = (max: number, label: string) =>
  z.string().trim().max(max, `${label} en fazla ${max} karakter olabilir.`)

export const companyInfoSchema = z.object({
  title: z
    .string()
    .trim()
    .min(1, 'Ünvan boş olamaz.')
    .max(250, 'Ünvan en fazla 250 karakter olabilir.'),
  taxNumber: taxNumberSchema,
  taxOffice: optional(100, 'Vergi dairesi'),
  address: optional(500, 'Adres'),
  city: optional(50, 'İl'),
  district: optional(50, 'İlçe'),
  phone: optional(30, 'Telefon'),
  email: optionalEmailSchema,
})
export type CompanyInfoFormValues = z.infer<typeof companyInfoSchema>

export const COMPANY_INFO_FIELDS = [
  'title',
  'taxNumber',
  'taxOffice',
  'address',
  'city',
  'district',
  'phone',
  'email',
] as const

export function toFormValues(company?: Partial<CompanyInfo> | null): CompanyInfoFormValues {
  return {
    title: company?.title ?? '',
    taxNumber: company?.taxNumber ?? '',
    taxOffice: company?.taxOffice ?? '',
    address: company?.address ?? '',
    city: company?.city ?? '',
    district: company?.district ?? '',
    phone: company?.phone ?? '',
    email: company?.email ?? '',
  }
}

/** Boş isteğe bağlı alanları null olarak gönderir. */
export function toCompanyInfo(values: CompanyInfoFormValues): CompanyInfo {
  const orNull = (v: string) => (v.trim() === '' ? null : v.trim())
  return {
    title: values.title.trim(),
    taxNumber: values.taxNumber.trim(),
    taxOffice: orNull(values.taxOffice),
    address: orNull(values.address),
    city: orNull(values.city),
    district: orNull(values.district),
    phone: orNull(values.phone),
    email: orNull(values.email),
  }
}
