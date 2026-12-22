import type { FetchBaseQueryError } from '@reduxjs/toolkit/query'
import type { SerializedError } from '@reduxjs/toolkit'

/** API'nin hata gövdesi (RFC 7807 ProblemDetails + errorCode). */
export interface ProblemDetails {
  title?: string
  detail?: string
  status?: number
  errorCode?: string
  errors?: Record<string, string[]>
}

export type ApiError = FetchBaseQueryError | SerializedError | undefined

export function getProblem(error: ApiError): ProblemDetails | null {
  if (error && 'status' in error && typeof error.data === 'object' && error.data !== null) {
    return error.data as ProblemDetails
  }
  return null
}

export function getErrorCode(error: ApiError): string | undefined {
  return getProblem(error)?.errorCode
}

/** Kullanıcıya gösterilecek mesaj. Ağ hatalarında genel bir metin döner. */
export function getErrorMessage(
  error: ApiError,
  fallback = 'İşlem tamamlanamadı. Lütfen tekrar deneyin.',
): string {
  if (!error) return fallback
  if ('status' in error) {
    if (error.status === 'FETCH_ERROR')
      return 'Sunucuya ulaşılamadı. İnternet bağlantınızı kontrol edin.'
    const problem = getProblem(error)
    if (problem?.errorCode === 'VALIDATION_FAILED') return 'Lütfen işaretli alanları düzeltin.'
    if (problem?.detail) return problem.detail
  }
  return fallback
}

/** Doğrulama hatalarını (`errors: { alan: [mesaj] }`) form alanlarına eşlemek için. */
export function getFieldErrors(error: ApiError): Record<string, string> {
  const errors = getProblem(error)?.errors ?? {}
  return Object.fromEntries(
    Object.entries(errors).map(([field, messages]) => [field, messages[0] ?? '']),
  )
}
