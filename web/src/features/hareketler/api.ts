import { baseApi } from '@/shared/api/baseApi'
import type { PagedList } from '@/shared/api/types'
import type {
  CariBalance,
  CariTransaction,
  CariTransactionInput,
  CariTransactionListItem,
} from './types'

/**
 * Cari hareketler. Fatura uçları da `CariTransactions` etiketini düşürür; böylece fatura kaydedince
 * hareket listesi ve bakiye yenilenir.
 */
export const hareketlerApi = baseApi.injectEndpoints({
  endpoints: (build) => ({
    getCariTransactions: build.query<
      PagedList<CariTransactionListItem>,
      { cariId: string; page: number; pageSize: number; descending?: boolean }
    >({
      query: ({ cariId, page, pageSize, descending }) => ({
        url: `/cariler/${cariId}/transactions`,
        params: { page, pageSize, descending: descending ?? false },
      }),
      providesTags: ['CariTransactions'],
    }),
    getCariBalance: build.query<CariBalance, { cariId: string; asOf?: string }>({
      query: ({ cariId, asOf }) => ({
        url: `/cariler/${cariId}/balance`,
        params: asOf ? { asOf } : undefined,
      }),
      providesTags: ['CariTransactions'],
    }),
    getCariTransaction: build.query<CariTransaction, string>({
      query: (id) => `/transactions/${id}`,
      providesTags: ['CariTransactions'],
    }),
    createCariTransaction: build.mutation<CariTransaction, CariTransactionInput>({
      query: (body) => ({ url: '/transactions', method: 'POST', body }),
      invalidatesTags: ['CariTransactions', 'CarryOvers'],
    }),
    updateCariTransaction: build.mutation<
      CariTransaction,
      { id: string; body: CariTransactionInput }
    >({
      query: ({ id, body }) => ({ url: `/transactions/${id}`, method: 'PUT', body }),
      invalidatesTags: ['CariTransactions', 'CarryOvers'],
    }),
    deleteCariTransaction: build.mutation<void, string>({
      query: (id) => ({ url: `/transactions/${id}`, method: 'DELETE' }),
      invalidatesTags: ['CariTransactions', 'CarryOvers'],
    }),
  }),
})

export const {
  useGetCariTransactionsQuery,
  useGetCariBalanceQuery,
  useGetCariTransactionQuery,
  useCreateCariTransactionMutation,
  useUpdateCariTransactionMutation,
  useDeleteCariTransactionMutation,
} = hareketlerApi
