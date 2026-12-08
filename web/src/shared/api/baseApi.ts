import { createApi, fetchBaseQuery } from '@reduxjs/toolkit/query/react'

/** Store'un baseApi'nin ihtiyaç duyduğu kısmı (döngüsel import olmasın diye burada tanımlı). */
interface StateWithAuth {
  auth: { accessToken: string | null }
}

// Mutlak adres: tarayıcıda göreli ile aynıdır; testlerde (Node fetch) göreli URL çözülemez.
export const API_BASE_URL = `${window.location.origin}/api/v1`

/**
 * Tüm API çağrılarının tek kaynağı. Feature'lar `baseApi.injectEndpoints` ile kendi
 * endpoint'lerini kendi `api.ts` dosyalarında ekler.
 *
 * Faz 0: reauth yok. Faz 1'de `baseQueryWithReauth` (401 → mutex'li /auth/refresh → tekrar) eklenecek.
 */
export const rawBaseQuery = fetchBaseQuery({
  baseUrl: API_BASE_URL,
  // Refresh token httpOnly cookie'de (Path=/api/v1/auth) taşınır.
  credentials: 'include',
  prepareHeaders: (headers, { getState }) => {
    const token = (getState() as StateWithAuth).auth.accessToken
    if (token) headers.set('Authorization', `Bearer ${token}`)
    headers.set('X-Client-Type', 'web')
    headers.set('X-Requested-With', 'XMLHttpRequest')
    return headers
  },
})

export const baseApi = createApi({
  reducerPath: 'api',
  baseQuery: rawBaseQuery,
  tagTypes: [],
  endpoints: () => ({}),
})
