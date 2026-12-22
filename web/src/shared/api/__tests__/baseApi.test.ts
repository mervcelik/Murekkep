import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import { makeStore } from '@/app/store'
import { sessionStarted } from '@/shared/auth/slice'
import { makeSession } from '@/test/fixtures'
import { baseApi } from '@/shared/api/baseApi'
import { server } from '@/test/msw/server'

// Testte geçici endpoint: gerçek feature'lar da aynı şekilde injectEndpoints kullanır.
const testApi = baseApi.injectEndpoints({
  endpoints: (build) => ({
    ping: build.query<{ ok: boolean }, void>({ query: () => '/ping' }),
  }),
})

describe('baseApi', () => {
  it('istekleri /api/v1 altına, token ve istemci başlıklarıyla gönderir', async () => {
    let captured: Headers | undefined
    server.use(
      http.get('/api/v1/ping', ({ request }) => {
        captured = request.headers
        return HttpResponse.json({ ok: true })
      }),
    )
    const store = makeStore()
    store.dispatch(sessionStarted(makeSession(undefined, 'test-token')))

    const result = await store.dispatch(testApi.endpoints.ping.initiate())

    expect(result.data).toEqual({ ok: true })
    expect(captured?.get('authorization')).toBe('Bearer test-token')
    expect(captured?.get('x-client-type')).toBe('web')
    expect(captured?.get('x-requested-with')).toBe('XMLHttpRequest')
  })

  it('token yokken Authorization başlığı göndermez', async () => {
    let captured: Headers | undefined
    server.use(
      http.get('/api/v1/ping', ({ request }) => {
        captured = request.headers
        return HttpResponse.json({ ok: true })
      }),
    )
    const store = makeStore()

    await store.dispatch(testApi.endpoints.ping.initiate())

    expect(captured?.has('authorization')).toBe(false)
  })
})
