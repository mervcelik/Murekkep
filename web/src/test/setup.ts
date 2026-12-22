import '@testing-library/jest-dom/vitest'
import { cleanup, configure } from '@testing-library/react'
import { afterAll, afterEach, beforeAll } from 'vitest'
import { server } from './msw/server'
import { resetViewport } from './viewport'

// Rotalar lazy yüklenir; tüm dosyalar paralel koşarken ilk import birkaç saniyeyi aşabiliyor.
// testTimeout (vite.config.ts) 15 sn.
configure({ asyncUtilTimeout: 10_000 })

// MSW: tanımsız bir isteğe çıkılırsa test başarısız olsun (gerçek ağa sızma olmasın).
beforeAll(() => server.listen({ onUnhandledFrame: 'error' }))
afterEach(() => {
  cleanup()
  server.resetHandlers()
  resetViewport()
})
afterAll(() => server.close())
