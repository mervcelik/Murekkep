import {
  createApi,
  fetchBaseQuery,
  type BaseQueryApi,
  type BaseQueryFn,
  type FetchArgs,
  type FetchBaseQueryError,
} from '@reduxjs/toolkit/query/react'
import { sessionEnded, sessionStarted } from '@/shared/auth/slice'
import type { AuthResponse } from '@/shared/auth/types'

/** Store'un baseApi'nin ihtiyaç duyduğu kısmı (döngüsel import olmasın diye burada tanımlı). */
interface StateWithAuth {
  auth: { accessToken: string | null }
}

// Mutlak adres: tarayıcıda göreli ile aynıdır; testlerde (Node fetch) göreli URL çözülemez.
export const API_BASE_URL = `${window.location.origin}/api/v1`

export const rawBaseQuery = fetchBaseQuery({
  baseUrl: API_BASE_URL,
  // Refresh token httpOnly cookie'de (Path=/api/v1/auth) taşınır.
  credentials: 'include',
  prepareHeaders: (headers, { getState }) => {
    const token = (getState() as StateWithAuth).auth.accessToken
    if (token && !headers.has('Authorization')) headers.set('Authorization', `Bearer ${token}`)
    headers.set('X-Client-Type', 'web')
    // CSRF: refresh/logout uçları bu başlığı ister (02-MIMARI.md §3).
    headers.set('X-Requested-With', 'XMLHttpRequest')
    return headers
  },
})

const SESSION_EXPIRED_NOTICE = 'Oturumunuzun süresi doldu. Lütfen tekrar giriş yapın.'
const REFRESH_LOCK = 'murekkep-auth-refresh'

/** Token yenilemeyi tetiklememesi gereken uçlar (kendileri oturum uçlarıdır). */
const isAuthEndpoint = (args: string | FetchArgs) => {
  const url = typeof args === 'string' ? args : args.url
  return /^\/?auth\/(login|refresh|logout|forgot-password|reset-password)$/.test(url)
}

let refreshInFlight: Promise<boolean> | null = null

/** Aynı anda birden fazla sekme yenileme yapmasın (refresh token rotasyonu tekrar kullanım sayılmasın). */
function withCrossTabLock<T>(work: () => Promise<T>): Promise<T> {
  const locks = typeof navigator !== 'undefined' ? navigator.locks : undefined
  return locks ? (locks.request(REFRESH_LOCK, work) as Promise<T>) : work()
}

/**
 * Oturumu yeniler (cookie'deki refresh token ile). Aynı anda gelen tüm çağrılar TEK isteği bekler (mutex).
 * Başarılıysa yeni access token store'a yazılır; değilse oturum kapatılır.
 */
export function refreshSession(
  api: Pick<
    BaseQueryApi,
    'dispatch' | 'getState' | 'signal' | 'abort' | 'extra' | 'endpoint' | 'type'
  >,
  options?: { silent?: boolean },
): Promise<boolean> {
  refreshInFlight ??= withCrossTabLock(async () => {
    const result = await rawBaseQuery(
      { url: '/auth/refresh', method: 'POST', body: {} },
      api as BaseQueryApi,
      {},
    )
    if (result.data) {
      api.dispatch(sessionStarted(result.data as AuthResponse))
      return true
    }
    api.dispatch(sessionEnded(options?.silent ? undefined : { notice: SESSION_EXPIRED_NOTICE }))
    return false
  }).finally(() => {
    refreshInFlight = null
  })
  return refreshInFlight
}

/**
 * 401 gelirse tek seferlik (mutex'li) `/auth/refresh` yapıp isteği tekrarlar (02-MIMARI.md §12 Kurallar).
 * Yenileme başarısızsa (süre doldu, kullanıcı/şirket pasifleştirildi) oturum kapanır.
 */
export const baseQueryWithReauth: BaseQueryFn<
  string | FetchArgs,
  unknown,
  FetchBaseQueryError
> = async (args, api, extraOptions) => {
  // Devam eden bir yenileme varsa bitmesini bekle; yoksa eski token'la boşuna 401 alınır.
  if (refreshInFlight && !isAuthEndpoint(args)) await refreshInFlight

  let result = await rawBaseQuery(args, api, extraOptions)
  if (result.error?.status === 401 && !isAuthEndpoint(args)) {
    const hadSession = (api.getState() as StateWithAuth).auth.accessToken !== null
    if (hadSession && (await refreshSession(api))) {
      result = await rawBaseQuery(args, api, extraOptions)
    }
  }
  return result
}

/**
 * Tüm API çağrılarının tek kaynağı. Feature'lar `baseApi.injectEndpoints` ile kendi
 * endpoint'lerini kendi `api.ts` dosyalarında ekler.
 */
export const baseApi = createApi({
  reducerPath: 'api',
  baseQuery: baseQueryWithReauth,
  tagTypes: [
    'Me',
    'MyCompany',
    'AdminCompanies',
    'AdminCompany',
    'AdminUsers',
    'Cariler',
    'Cari',
    'CariTransactions',
    'Invoices',
    'Invoice',
    'CarryOvers',
    'MailSettings',
    'MailTemplates',
    'MailLogs',
  ],
  endpoints: (build) => ({
    /** Sayfa açılışında sessiz oturum yenileme (cookie varsa). Sonuç: oturum açıldı mı? */
    restoreSession: build.mutation<boolean, void>({
      queryFn: async (_arg, api) => ({ data: await refreshSession(api, { silent: true }) }),
    }),
  }),
})

export const { useRestoreSessionMutation } = baseApi
