import type { ReactElement } from 'react'
import { render } from '@testing-library/react'
import { createMemoryRouter, RouterProvider, type RouteObject } from 'react-router'
import { AppProviders } from '@/app/providers'
import { makeStore } from '@/app/store'
import { sessionStarted } from '@/shared/auth/slice'
import type { AuthResponse } from '@/shared/auth/types'

export interface RenderOptions {
  /** Verilirse store bu oturumla açılmış olarak başlar. */
  session?: AuthResponse
}

/** Uygulamanın sağlayıcılarıyla (Redux, tema, tarih) render eder. Her çağrıda temiz store. */
export function renderWithProviders(ui: ReactElement, options: RenderOptions = {}) {
  const store = makeStore()
  if (options.session) store.dispatch(sessionStarted(options.session))
  return { store, ...render(<AppProviders store={store}>{ui}</AppProviders>) }
}

/** Verilen rotalarla, bellek router'ında belirli bir adresten başlayarak render eder. */
export function renderRoutes(routes: RouteObject[], initialPath: string, options?: RenderOptions) {
  const router = createMemoryRouter(routes, { initialEntries: [initialPath] })
  return { router, ...renderWithProviders(<RouterProvider router={router} />, options) }
}
