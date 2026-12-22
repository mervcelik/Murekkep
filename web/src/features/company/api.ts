import { baseApi } from '@/shared/api/baseApi'
import type { Company, CompanyInfo } from './types'

export const companyApi = baseApi.injectEndpoints({
  endpoints: (build) => ({
    getMyCompany: build.query<Company, void>({
      query: () => '/company',
      providesTags: ['MyCompany'],
    }),
    updateMyCompany: build.mutation<Company, CompanyInfo>({
      query: (body) => ({ url: '/company', method: 'PUT', body }),
      invalidatesTags: ['MyCompany', 'Me'],
    }),
    uploadCompanyLogo: build.mutation<Company, File>({
      query: (file) => {
        const body = new FormData()
        body.append('file', file)
        return { url: '/company/logo', method: 'PUT', body }
      },
      invalidatesTags: ['MyCompany'],
    }),
    deleteCompanyLogo: build.mutation<void, void>({
      query: () => ({ url: '/company/logo', method: 'DELETE' }),
      invalidatesTags: ['MyCompany'],
    }),
    /** Logo önizlemesi: geçici nesne adresi (çağıran URL.revokeObjectURL ile bırakır). */
    fetchCompanyLogoUrl: build.mutation<string, void>({
      query: () => ({
        url: '/company/logo',
        responseHandler: async (response) =>
          response.ok ? URL.createObjectURL(await response.blob()) : response.json(),
      }),
    }),
  }),
})

export const {
  useGetMyCompanyQuery,
  useUpdateMyCompanyMutation,
  useUploadCompanyLogoMutation,
  useDeleteCompanyLogoMutation,
  useFetchCompanyLogoUrlMutation,
} = companyApi
