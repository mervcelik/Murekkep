import { baseApi } from '@/shared/api/baseApi'
import type { DashboardSummary } from './types'

/** Ana ekran özeti; fatura, hareket veya cari değişince yenilenir. */
export const panelApi = baseApi.injectEndpoints({
  endpoints: (build) => ({
    getDashboardSummary: build.query<DashboardSummary, void>({
      query: () => '/dashboard/summary',
      providesTags: ['Invoices', 'CariTransactions', 'Cariler'],
    }),
  }),
})

export const { useGetDashboardSummaryQuery } = panelApi
