import { useEffect } from 'react'
import type { FieldValues, Path, UseFormSetError } from 'react-hook-form'
import { getFieldErrors, type ApiError } from '@/shared/api/errors'

/** Sunucunun döndüğü alan hatalarını React Hook Form alanlarına yazar. */
export function useServerFormErrors<T extends FieldValues>(
  error: ApiError,
  setError: UseFormSetError<T>,
  fields: readonly Path<T>[],
) {
  useEffect(() => {
    const fieldErrors = getFieldErrors(error)
    for (const field of fields) {
      const message = fieldErrors[field]
      if (message) setError(field, { type: 'server', message })
    }
    // fields sabit dizi olarak verilir
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [error, setError])
}
