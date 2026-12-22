import { z } from 'zod'
import { emailSchema, passwordSchema } from '@/shared/validation/schemas'

export const createUserSchema = z.object({
  fullName: z
    .string()
    .trim()
    .min(1, 'Ad soyad boş olamaz.')
    .max(150, 'Ad soyad en fazla 150 karakter olabilir.'),
  email: emailSchema,
  temporaryPassword: passwordSchema,
})

export const resetUserPasswordSchema = z.object({ temporaryPassword: passwordSchema })
