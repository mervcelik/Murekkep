import type { ComponentType } from 'react'
import { createBrowserRouter, type RouteObject } from 'react-router'
import NotFoundPage from './NotFoundPage'

/** Varsayılan dışa aktarılan component'i React Router'ın lazy biçimine çevirir. */
const page = (load: () => Promise<{ default: ComponentType }>) => async () => ({
  Component: (await load()).default,
})

/**
 * Rotalar (01-PROJE-TANIMI.md §3). Her bölüm ayrı paket olarak yüklenir;
 * tanıtım sayfası muhasebe ekranlarının kodunu indirmez.
 * RequireAuth / RequireAdmin korumaları Faz 1'de eklenecek.
 */
export const routes: RouteObject[] = [
  {
    path: '/',
    lazy: page(() => import('./layouts/PublicLayout')),
    children: [{ index: true, lazy: page(() => import('@/features/tanitim/pages/TanitimPage')) }],
  },
  {
    path: '/giris',
    lazy: page(() => import('./layouts/AuthLayout')),
    children: [{ index: true, lazy: page(() => import('@/features/auth/pages/GirisPage')) }],
  },
  {
    path: '/panel',
    lazy: page(() => import('./layouts/AppLayout')),
    children: [{ index: true, lazy: page(() => import('@/features/panel/pages/PanelPage')) }],
  },
  {
    path: '/admin',
    lazy: page(() => import('./layouts/AdminLayout')),
    children: [{ index: true, lazy: page(() => import('@/features/admin/pages/AdminHomePage')) }],
  },
  { path: '*', Component: NotFoundPage },
]

export const router = createBrowserRouter(routes)
