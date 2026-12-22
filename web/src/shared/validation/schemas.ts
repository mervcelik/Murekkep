import { z } from 'zod'
import { isValidTaxNumber } from '@/shared/utils/taxNumber'

/** Sunucudaki şifre politikasıyla aynı: en az 8 karakter, harf + rakam (02-MIMARI.md §3). */
export const passwordSchema = z
  .string()
  .min(8, 'Şifre en az 8 karakter olmalı.')
  .max(128, 'Şifre en fazla 128 karakter olabilir.')
  .refine((v) => /\p{L}/u.test(v), 'Şifre en az bir harf içermeli.')
  .refine((v) => /\d/.test(v), 'Şifre en az bir rakam içermeli.')

export const emailSchema = z
  .string()
  .trim()
  .min(1, 'E-posta boş olamaz.')
  .max(256, 'E-posta en fazla 256 karakter olabilir.')
  .pipe(z.email('Geçerli bir e-posta adresi girin.'))

export const optionalEmailSchema = z
  .string()
  .trim()
  .max(256, 'E-posta en fazla 256 karakter olabilir.')
  .refine((v) => v === '' || z.email().safeParse(v).success, 'Geçerli bir e-posta adresi girin.')

export const taxNumberSchema = z
  .string()
  .trim()
  .min(1, 'Vergi No / TCKN boş olamaz.')
  .refine(isValidTaxNumber, 'Geçerli bir Vergi No (10 hane) veya TCKN (11 hane) girin.')
