import { baseApi } from '@/shared/api/baseApi'
import type { PagedList } from '@/shared/api/types'
import type { Cari, CariInfo, CariListItem, CariListParams } from './types'

export const carilerApi = baseApi.injectEndpoints({
  endpoints: (build) => ({
    getCariler: build.query<PagedList<CariListItem>, CariListParams>({
      query: ({ search, isActive, page, pageSize }) => ({
        url: '/cariler',
        params: {
          ...(search ? { search } : {}),
          ...(isActive === undefined ? {} : { isActive }),
          page,
          pageSize,
        },
      }),
      providesTags: ['Cariler'],
    }),
    getCari: build.query<Cari, string>({
      query: (id) => `/cariler/${id}`,
      providesTags: (_r, _e, id) => [{ type: 'Cari', id }],
    }),
    createCari: build.mutation<Cari, CariInfo>({
      query: (body) => ({ url: '/cariler', method: 'POST', body }),
      invalidatesTags: ['Cariler'],
    }),
    updateCari: build.mutation<Cari, { id: string } & CariInfo>({
      query: ({ id, ...body }) => ({ url: `/cariler/${id}`, method: 'PUT', body }),
      invalidatesTags: (_r, _e, { id }) => ['Cariler', { type: 'Cari', id }],
    }),
    setCariActive: build.mutation<void, { id: string; active: boolean }>({
      query: ({ id, active }) => ({
        url: `/cariler/${id}/${active ? 'activate' : 'deactivate'}`,
        method: 'POST',
      }),
      invalidatesTags: (_r, _e, { id }) => ['Cariler', { type: 'Cari', id }],
    }),
    deleteCari: build.mutation<void, string>({
      query: (id) => ({ url: `/cariler/${id}`, method: 'DELETE' }),
      invalidatesTags: ['Cariler'],
    }),
  }),
})

export const {
  useGetCarilerQuery,
  useGetCariQuery,
  useCreateCariMutation,
  useUpdateCariMutation,
  useSetCariActiveMutation,
  useDeleteCariMutation,
} = carilerApi
