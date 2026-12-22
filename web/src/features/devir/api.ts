import { baseApi } from '@/shared/api/baseApi'
import type { PagedList } from '@/shared/api/types'
import type { CarryOver, CarryOverStatus, ManualCarryOverInput, RunCarryOverResult } from './types'

/**
 * Devir uçları. Hareket ve fatura değişiklikleri devri "güncel değil" yapabildiği için onlar da `CarryOvers`
 * etiketini düşürür; devir işlemleri de hareketleri (elle devir hareketi) yeniler.
 */
export const devirApi = baseApi.injectEndpoints({
  endpoints: (build) => ({
    getCarryOverStatus: build.query<CarryOverStatus, number | void>({
      query: (year) => ({ url: '/carry-overs/status', params: year ? { year } : undefined }),
      providesTags: ['CarryOvers'],
    }),
    getCarryOvers: build.query<
      PagedList<CarryOver>,
      { year: number; search?: string; page: number; pageSize: number }
    >({
      query: (params) => ({ url: '/carry-overs', params }),
      providesTags: ['CarryOvers'],
    }),
    runCarryOver: build.mutation<RunCarryOverResult, { year: number; overwriteManual?: boolean }>({
      query: ({ year, overwriteManual }) => ({
        url: `/carry-overs/${year}/run`,
        method: 'POST',
        body: { overwriteManual: overwriteManual ?? false },
      }),
      invalidatesTags: ['CarryOvers', 'CariTransactions'],
    }),
    setManualCarryOver: build.mutation<CarryOver, ManualCarryOverInput>({
      query: (body) => ({ url: '/carry-overs/manual', method: 'PUT', body }),
      invalidatesTags: ['CarryOvers', 'CariTransactions'],
    }),
    deleteManualCarryOver: build.mutation<void, string>({
      query: (id) => ({ url: `/carry-overs/${id}`, method: 'DELETE' }),
      invalidatesTags: ['CarryOvers', 'CariTransactions'],
    }),
  }),
})

export const {
  useGetCarryOverStatusQuery,
  useGetCarryOversQuery,
  useRunCarryOverMutation,
  useSetManualCarryOverMutation,
  useDeleteManualCarryOverMutation,
} = devirApi
