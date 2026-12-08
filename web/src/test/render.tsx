import type { ReactElement } from 'react'
import { render } from '@testing-library/react'
import { createMemoryRouter, RouterProvider, type RouteObject } from 'react-router'
import { AppProviders } from '@/app/providers'
import { makeStore } from '@/app/store'

/** Uygulamanın sağlayıcılarıyla (Redux, tema, tarih) render eder. Her çağrıda temiz store. */
export function renderWithProviders(ui: ReactElement) {
  const store = makeStore()
  return { store, ...render(<AppProviders store={store}>{ui}</AppProviders>) }
}

/** Verilen rotalarla, bellek router'ında belirli bir adresten başlayarak render eder. */
export function renderRoutes(routes: RouteObject[], initialPath: string) {
  const router = createMemoryRouter(routes, { initialEntries: [initialPath] })
  return { router, ...renderWithProviders(<RouterProvider router={router} />) }
}
