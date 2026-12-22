import { screen, within } from '@testing-library/react'
import { delay, http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import { routes } from '@/app/router'
import { makeSession } from '@/test/fixtures'
import { emptyDashboardSummary } from '@/test/msw/handlers'
import { server } from '@/test/msw/server'
import { renderRoutes } from '@/test/render'

const filled = {
  ...emptyDashboardSummary,
  totalReceivable: 1370,
  totalPayable: 490,
  monthSales: { net: 900, vat: 180, gross: 1080 },
  monthPurchases: { net: 500, vat: 50, gross: 550 },
  upcoming: {
    ...emptyDashboardSummary.upcoming,
    count: 1,
    receivableTotal: 1200,
    items: [
      {
        transactionId: 't1',
        type: 'SalesInvoice',
        sourceType: 'Invoice',
        sourceId: 'f1',
        dueDate: '2027-01-22',
        date: '2027-01-15',
        documentNo: 'S-1',
        cariId: 'c1',
        cariTitle: 'Deniz Gıda',
        amount: 1200,
        side: 'Receivable',
        daysLeft: 7,
      },
    ],
  },
  overdue: {
    ...emptyDashboardSummary.overdue,
    count: 1,
    receivableTotal: 30,
    items: [
      {
        transactionId: 't2',
        type: 'ReceivedNote',
        sourceType: 'Manual',
        sourceId: 't2',
        dueDate: '2026-12-16',
        date: '2026-12-06',
        documentNo: 'SN-1',
        cariId: 'c1',
        cariTitle: 'Deniz Gıda',
        amount: 30,
        side: 'Receivable',
        daysLeft: -30,
      },
    ],
  },
  lastInvoices: [
    {
      id: 'f1',
      direction: 'Sales',
      kind: 'Normal',
      invoiceNo: 'S-1',
      invoiceDate: '2027-01-15',
      cariTitle: 'Deniz Gıda',
      grandTotal: 1200,
    },
  ],
}

const useSummary = (body: object, wait = false) =>
  server.use(
    http.get('/api/v1/dashboard/summary', async () => {
      if (wait) await delay('infinite')
      return HttpResponse.json(body)
    }),
  )

describe('Ana ekran özeti', () => {
  it('yüklenirken kartlarda iskelet gösterir', async () => {
    useSummary(filled, true)
    renderRoutes(routes, '/panel', { session: makeSession() })
    const region = await screen.findByRole('region', { name: 'Özet' })
    expect(within(region).getAllByLabelText('Yükleniyor')).toHaveLength(4)
  })

  it('boş şirkette sıfırlar ve boş liste metinleri', async () => {
    renderRoutes(routes, '/panel', { session: makeSession() })
    expect(
      await screen.findByText('Önümüzdeki 7 gün içinde vadesi gelen fatura, çek veya senet yok.'),
    ).toBeInTheDocument()
    expect(screen.getByText('Henüz fatura yok.')).toBeInTheDocument()
    const region = screen.getByRole('region', { name: 'Özet' })
    expect(within(region).getAllByText('0,00 ₺').length).toBeGreaterThanOrEqual(4)
    expect(screen.queryByText(/Vadesi geçenler/)).not.toBeInTheDocument()
  })

  it('dolu özet: KDV hariç büyük, KDV dahil alt satırda; kartlar filtreli rapora bağlanır', async () => {
    useSummary(filled)
    renderRoutes(routes, '/panel', { session: makeSession() })

    // Kart veriden önce iskeletle görünür; rakam gelene kadar beklenir.
    await screen.findByText('1.370,00 ₺')
    const receivable = screen.getByRole('link', { name: 'Toplam alacak: cari bakiye listesi' })
    expect(receivable).toHaveTextContent('1.370,00 ₺')
    expect(receivable).toHaveAttribute('href', '/panel/raporlar/cari-bakiye?bakiye=borclu')
    expect(screen.getByRole('link', { name: 'Toplam borç: cari bakiye listesi' })).toHaveAttribute(
      'href',
      '/panel/raporlar/cari-bakiye?bakiye=alacakli',
    )

    const sales = screen.getByRole('link', { name: 'Bu ay satış: fatura listesi' })
    expect(sales).toHaveTextContent('900,00 ₺')
    expect(sales).toHaveTextContent('KDV dahil 1.080,00 ₺ · KDV 180,00 ₺')
    expect(sales).toHaveAttribute(
      'href',
      '/panel/raporlar/faturalar?yon=satis&bas=2027-01-01&bit=2027-01-31',
    )
    expect(screen.getByRole('link', { name: 'Bu ay alış: fatura listesi' })).toHaveAttribute(
      'href',
      '/panel/raporlar/faturalar?yon=alis&bas=2027-01-01&bit=2027-01-31',
    )

    const upcoming = screen.getByRole('list', { name: 'Vadesi yaklaşanlar' })
    expect(within(upcoming).getByText('7 gün kaldı')).toBeInTheDocument()
    expect(within(upcoming).getByRole('link')).toHaveAttribute('href', '/panel/faturalar/f1')
    const overdue = screen.getByRole('list', { name: 'Vadesi geçenler' })
    expect(within(overdue).getByText('30 gün geçti')).toBeInTheDocument()
    expect(screen.getByText(/Vadesi geçenler \(son 30 gün\)/)).toBeInTheDocument()

    const invoices = screen.getByRole('list', { name: 'Son faturalar' })
    expect(within(invoices).getByText('S-1 · 15.01.2027 · Satış faturası')).toBeInTheDocument()
  })
})
