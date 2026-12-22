import type { CompanyInfo } from '@/features/company'
import { baseApi } from '@/shared/api/baseApi'
import type {
  AdminCompany,
  AdminCompanyListItem,
  AdminUser,
  CompanyListParams,
  CreateUserRequest,
  PagedList,
} from './types'

export const adminApi = baseApi.injectEndpoints({
  endpoints: (build) => ({
    getCompanies: build.query<PagedList<AdminCompanyListItem>, CompanyListParams>({
      query: ({ search, isActive, page, pageSize }) => ({
        url: '/admin/companies',
        params: {
          ...(search ? { search } : {}),
          ...(isActive === undefined ? {} : { isActive }),
          page,
          pageSize,
        },
      }),
      providesTags: ['AdminCompanies'],
    }),
    getCompany: build.query<AdminCompany, string>({
      query: (id) => `/admin/companies/${id}`,
      providesTags: (_r, _e, id) => [{ type: 'AdminCompany', id }],
    }),
    createCompany: build.mutation<AdminCompany, CompanyInfo>({
      query: (body) => ({ url: '/admin/companies', method: 'POST', body }),
      invalidatesTags: ['AdminCompanies'],
    }),
    updateCompany: build.mutation<AdminCompany, { id: string } & CompanyInfo>({
      query: ({ id, ...body }) => ({ url: `/admin/companies/${id}`, method: 'PUT', body }),
      invalidatesTags: (_r, _e, { id }) => ['AdminCompanies', { type: 'AdminCompany', id }],
    }),
    setCompanyActive: build.mutation<void, { id: string; active: boolean }>({
      query: ({ id, active }) => ({
        url: `/admin/companies/${id}/${active ? 'activate' : 'deactivate'}`,
        method: 'POST',
      }),
      invalidatesTags: (_r, _e, { id }) => ['AdminCompanies', { type: 'AdminCompany', id }],
    }),
    getCompanyUsers: build.query<
      PagedList<AdminUser>,
      { companyId: string; page: number; pageSize: number }
    >({
      query: ({ companyId, page, pageSize }) => ({
        url: `/admin/companies/${companyId}/users`,
        params: { page, pageSize },
      }),
      providesTags: (_r, _e, { companyId }) => [{ type: 'AdminUsers', id: companyId }],
    }),
    createCompanyUser: build.mutation<AdminUser, { companyId: string } & CreateUserRequest>({
      query: ({ companyId, ...body }) => ({
        url: `/admin/companies/${companyId}/users`,
        method: 'POST',
        body,
      }),
      invalidatesTags: (_r, _e, { companyId }) => [
        { type: 'AdminUsers', id: companyId },
        { type: 'AdminCompany', id: companyId },
        'AdminCompanies',
      ],
    }),
    setUserActive: build.mutation<void, { id: string; companyId: string; active: boolean }>({
      query: ({ id, active }) => ({
        url: `/admin/users/${id}/${active ? 'activate' : 'deactivate'}`,
        method: 'POST',
      }),
      invalidatesTags: (_r, _e, { companyId }) => [{ type: 'AdminUsers', id: companyId }],
    }),
    resetUserPassword: build.mutation<
      void,
      { id: string; companyId: string; temporaryPassword: string }
    >({
      query: ({ id, temporaryPassword }) => ({
        url: `/admin/users/${id}/reset-password`,
        method: 'POST',
        body: { temporaryPassword },
      }),
      invalidatesTags: (_r, _e, { companyId }) => [{ type: 'AdminUsers', id: companyId }],
    }),
  }),
})

export const {
  useGetCompaniesQuery,
  useGetCompanyQuery,
  useCreateCompanyMutation,
  useUpdateCompanyMutation,
  useSetCompanyActiveMutation,
  useGetCompanyUsersQuery,
  useCreateCompanyUserMutation,
  useSetUserActiveMutation,
  useResetUserPasswordMutation,
} = adminApi
