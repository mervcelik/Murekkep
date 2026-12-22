import { useSearchParams } from 'react-router'
import { patchSearch } from '../filters'

/** Adresteki filtreleri değiştirir (geçmişe yeni kayıt eklemeden); sayfa numarası sıfırlanır. */
export function useFilters() {
  const [params, setParams] = useSearchParams()
  const update = (changes: Record<string, string | undefined | null>) =>
    setParams(patchSearch(params, changes), { replace: true })
  return { params, update }
}
