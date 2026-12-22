import { useState } from 'react'
import { useSearchParams } from 'react-router'

/** Sayfa adreste (`sayfa`, 1'den), sayfa boyutu bellekte. Filtre değişince `patchSearch` sayfayı sıfırlar. */
export function usePaging() {
  const [params, setParams] = useSearchParams()
  const [pageSize, setPageSize] = useState(20)
  const raw = Number(params.get('sayfa'))
  const page = Number.isInteger(raw) && raw > 1 ? raw - 1 : 0

  const setPage = (next: number) => {
    const sp = new URLSearchParams(params)
    if (next > 0) sp.set('sayfa', String(next + 1))
    else sp.delete('sayfa')
    setParams(sp, { replace: true })
  }

  return {
    page,
    pageSize,
    api: { page: page + 1, pageSize },
    paging: (count: number) => ({
      count,
      page,
      pageSize,
      onPageChange: setPage,
      onPageSizeChange: (size: number) => {
        setPageSize(size)
        setPage(0)
      },
    }),
  }
}
