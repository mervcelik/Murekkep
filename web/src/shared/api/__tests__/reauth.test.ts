import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import { makeStore } from '@/app/store'
import { baseApi } from '@/shared/api/baseApi'
import { sessionStarted } from '@/shared/auth/slice'
import { makeSession } from '@/test/fixtures'
import { server } from '@/test/msw/server'

const testApi = baseApi.injectEndpoints({
  endpoints: (build) => ({
    secret: build.query<{ ok: boolean }, string>({ query: (id) => `/secret/${id}` }),
  }),
})

/** Sadece `fresh-token` ile 200 dönen korumalı uç. */
const protectedEndpoint = () =>
  http.get('/api/v1/secret/:id', ({ request }) =>
    request.headers.get('authorization') === 'Bearer fresh-token'
      ? HttpResponse.json({ ok: true })
      : HttpResponse.json({ errorCode: 'TOKEN_EXPIRED' }, { status: 401 }),
  )

describe('baseQueryWithReauth', () => {
  it('401 alınca oturumu yeniler ve isteği yeni token ile tekrarlar', async () => {
    let refreshCalls = 0
    server.use(
      protectedEndpoint(),
      http.post('/api/v1/auth/refresh', () => {
        refreshCalls++
        return HttpResponse.json(makeSession(undefined, 'fresh-token'))
      }),
    )
    const store = makeStore()
    store.dispatch(sessionStarted(makeSession(undefined, 'stale-token')))

    const result = await store.dispatch(testApi.endpoints.secret.initiate('a'))

    expect(result.data).toEqual({ ok: true })
    expect(refreshCalls).toBe(1)
    expect(store.getState().auth.accessToken).toBe('fresh-token')
  })

  it('aynı anda gelen 401’lerde tek yenileme isteği yapar (mutex)', async () => {
    let refreshCalls = 0
    server.use(
      protectedEndpoint(),
      http.post('/api/v1/auth/refresh', async () => {
        refreshCalls++
        await new Promise((r) => setTimeout(r, 30))
        return HttpResponse.json(makeSession(undefined, 'fresh-token'))
      }),
    )
    const store = makeStore()
    store.dispatch(sessionStarted(makeSession(undefined, 'stale-token')))

    const results = await Promise.all(
      ['a', 'b', 'c'].map((id) => store.dispatch(testApi.endpoints.secret.initiate(id))),
    )

    expect(results.map((r) => r.data)).toEqual([{ ok: true }, { ok: true }, { ok: true }])
    expect(refreshCalls).toBe(1)
  })

  it('yenileme başarısızsa oturumu kapatır ve açıklama bırakır', async () => {
    server.use(
      protectedEndpoint(),
      http.post('/api/v1/auth/refresh', () =>
        HttpResponse.json({ errorCode: 'INVALID_REFRESH_TOKEN' }, { status: 401 }),
      ),
    )
    const store = makeStore()
    store.dispatch(sessionStarted(makeSession(undefined, 'stale-token')))

    const result = await store.dispatch(testApi.endpoints.secret.initiate('a'))

    expect(result.error).toMatchObject({ status: 401 })
    const auth = store.getState().auth
    expect(auth.status).toBe('anonymous')
    expect(auth.accessToken).toBeNull()
    expect(auth.notice).toBeTruthy()
  })

  it('oturum yokken 401 alınca yenileme denemez', async () => {
    let refreshCalls = 0
    server.use(
      protectedEndpoint(),
      http.post('/api/v1/auth/refresh', () => {
        refreshCalls++
        return HttpResponse.json({}, { status: 401 })
      }),
    )
    const store = makeStore()

    await store.dispatch(testApi.endpoints.secret.initiate('a'))

    expect(refreshCalls).toBe(0)
  })

  it('access token localStorage’a yazılmaz (sadece oturum ipucu)', async () => {
    const store = makeStore()
    store.dispatch(sessionStarted(makeSession(undefined, 'gizli-token')))

    const stored = Object.keys(localStorage).map((k) => localStorage.getItem(k) ?? '')
    expect(stored.join('|')).not.toContain('gizli-token')
  })
})
