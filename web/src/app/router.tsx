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
 * Korumalar layout'larda: /panel → şirket kullanıcısı, /admin → SystemAdmin.
 */
export const routes: RouteObject[] = [
  {
    path: '/',
    lazy: page(() => import('./layouts/PublicLayout')),
    children: [{ index: true, lazy: page(() => import('@/features/tanitim/pages/TanitimPage')) }],
  },
  {
    lazy: page(() => import('./layouts/AuthLayout')),
    children: [
      { path: '/giris', lazy: page(() => import('@/features/auth/pages/GirisPage')) },
      {
        path: '/sifremi-unuttum',
        lazy: page(() => import('@/features/auth/pages/ForgotPasswordPage')),
      },
      {
        path: '/sifre-sifirla',
        lazy: page(() => import('@/features/auth/pages/ResetPasswordPage')),
      },
    ],
  },
  {
    path: '/sifre-degistir',
    lazy: page(() => import('./layouts/ChangePasswordLayout')),
    children: [
      { index: true, lazy: page(() => import('@/features/auth/pages/ChangePasswordPage')) },
    ],
  },
  {
    path: '/panel',
    lazy: page(() => import('./layouts/AppLayout')),
    children: [
      { index: true, lazy: page(() => import('@/features/panel/pages/PanelPage')) },
      { path: 'sirket', lazy: page(() => import('@/features/company/pages/CompanyPage')) },
      { path: 'cariler', lazy: page(() => import('@/features/cariler/pages/CarilerPage')) },
      {
        path: 'cariler/excel',
        lazy: page(() => import('@/features/aktarim/pages/CariAktarimPage')),
      },
      {
        path: 'cariler/:id',
        lazy: page(() => import('@/features/cariler/pages/CariDetailPage')),
      },
      { path: 'faturalar', lazy: page(() => import('@/features/faturalar/pages/FaturalarPage')) },
      { path: 'faturalar/xml', lazy: page(() => import('@/features/aktarim/pages/XmlYuklePage')) },
      {
        path: 'faturalar/yeni',
        lazy: page(() => import('@/features/faturalar/pages/InvoiceEditorPage')),
      },
      {
        path: 'faturalar/:id',
        lazy: page(() => import('@/features/faturalar/pages/InvoiceDetailPage')),
      },
      {
        path: 'faturalar/:id/duzenle',
        lazy: page(() => import('@/features/faturalar/pages/InvoiceEditorPage')),
      },
      { path: 'mail', lazy: page(() => import('@/features/mail/pages/MailPage')) },
      { path: 'devir', lazy: page(() => import('@/features/devir/pages/DevirPage')) },
      { path: 'raporlar', lazy: page(() => import('@/features/raporlar/pages/RaporlarPage')) },
      {
        path: 'raporlar/cari-bakiye',
        lazy: page(() => import('@/features/raporlar/pages/CariBalanceReportPage')),
      },
      {
        path: 'raporlar/faturalar',
        lazy: page(() => import('@/features/raporlar/pages/InvoiceReportPage')),
      },
      {
        path: 'raporlar/aylik',
        lazy: page(() => import('@/features/raporlar/pages/MonthlyReportPage')),
      },
      { path: 'raporlar/kdv', lazy: page(() => import('@/features/raporlar/pages/VatReportPage')) },
      {
        path: 'raporlar/vade',
        lazy: page(() => import('@/features/raporlar/pages/DueReportPage')),
      },
      {
        path: 'birim-fiyat',
        lazy: page(() => import('@/features/raporlar/pages/UnitPricePage')),
      },
      {
        path: 'raporlar/ekstre',
        lazy: page(() => import('@/features/raporlar/pages/StatementReportPage')),
      },
      { path: '*', Component: NotFoundPage },
    ],
  },
  {
    path: '/admin',
    lazy: page(() => import('./layouts/AdminLayout')),
    children: [
      { index: true, lazy: page(() => import('@/features/admin/pages/CompaniesPage')) },
      {
        path: 'sirketler/:id',
        lazy: page(() => import('@/features/admin/pages/CompanyDetailPage')),
      },
      { path: '*', Component: NotFoundPage },
    ],
  },
  { path: '*', Component: NotFoundPage },
]

export const router = createBrowserRouter(routes)
