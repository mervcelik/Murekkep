import '@testing-library/jest-dom/vitest'
import { cleanup } from '@testing-library/react'
import { afterAll, afterEach, beforeAll } from 'vitest'
import { server } from './msw/server'
import { resetViewport } from './viewport'

// MSW: tanımsız bir isteğe çıkılırsa test başarısız olsun (gerçek ağa sızma olmasın).
beforeAll(() => server.listen({ onUnhandledFrame: 'error' }))
afterEach(() => {
  cleanup()
  server.resetHandlers()
  resetViewport()
})
afterAll(() => server.close())
