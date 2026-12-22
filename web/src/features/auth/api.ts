import { baseApi } from '@/shared/api/baseApi'
import { sessionEnded, sessionStarted, userUpdated } from '@/shared/auth/slice'
import type { AuthResponse, CurrentUser } from '@/shared/auth/types'

export interface LoginRequest {
  email: string
  password: string
  /** "Beni hatırla" (K-063): işaretsizse oturum tarayıcı kapanınca, en geç 12 saatte biter. */
  rememberMe: boolean
}

export interface ChangePasswordRequest {
  currentPassword: string
  newPassword: string
}

export interface ResetPasswordRequest {
  token: string
  newPassword: string
}

/** Hata, hook'un `error` alanıyla ekranda gösterilir; burada yutulmazsa "unhandled rejection" olur. */
const ignoreHandledError = () => undefined

export const authApi = baseApi.injectEndpoints({
  endpoints: (build) => ({
    login: build.mutation<AuthResponse, LoginRequest>({
      query: (body) => ({ url: '/auth/login', method: 'POST', body }),
      async onQueryStarted(_arg, { dispatch, queryFulfilled }) {
        const result = await queryFulfilled.catch(ignoreHandledError)
        if (result) dispatch(sessionStarted(result.data))
      },
    }),
    logout: build.mutation<void, void>({
      query: () => ({ url: '/auth/logout', method: 'POST', body: {} }),
      async onQueryStarted(_arg, { dispatch, queryFulfilled }) {
        await queryFulfilled.catch(ignoreHandledError)
        // Sunucu yanıt vermese de istemcide oturum kapanır; önbellekteki şirket verisi silinir.
        dispatch(sessionEnded())
        dispatch(baseApi.util.resetApiState())
      },
    }),
    me: build.query<CurrentUser, void>({
      query: () => '/auth/me',
      providesTags: ['Me'],
      async onQueryStarted(_arg, { dispatch, queryFulfilled }) {
        const result = await queryFulfilled.catch(ignoreHandledError)
        if (result) dispatch(userUpdated(result.data))
      },
    }),
    /** Başarılı olunca diğer tüm oturumlar düşer; bu cihaz için yeni oturum gelir. */
    changePassword: build.mutation<AuthResponse, ChangePasswordRequest>({
      query: (body) => ({ url: '/auth/change-password', method: 'POST', body }),
      async onQueryStarted(_arg, { dispatch, queryFulfilled }) {
        const result = await queryFulfilled.catch(ignoreHandledError)
        if (result) dispatch(sessionStarted(result.data))
      },
    }),
    forgotPassword: build.mutation<void, { email: string }>({
      query: (body) => ({ url: '/auth/forgot-password', method: 'POST', body }),
    }),
    resetPassword: build.mutation<void, ResetPasswordRequest>({
      query: (body) => ({ url: '/auth/reset-password', method: 'POST', body }),
    }),
  }),
})

export const {
  useLoginMutation,
  useLogoutMutation,
  useMeQuery,
  useChangePasswordMutation,
  useForgotPasswordMutation,
  useResetPasswordMutation,
} = authApi
