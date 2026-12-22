import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { routes } from '@/app/router'
import type * as SharedUtils from '@/shared/utils'
import { makeSession } from '@/test/fixtures'
import { server } from '@/test/msw/server'
import { renderRoutes } from '@/test/render'
import { resetViewport, setViewportWidth } from '@/test/viewport'

const saved = vi.hoisted(() => [] as { url: string; fileName: string }[])
vi.mock('@/shared/utils', async (importOriginal) => ({
  ...(await importOriginal<typeof SharedUtils>()),
  todayIstanbul: () => '2026-12-21',
  saveDownloadedFile: (file: { url: string; fileName: string }) => saved.push(file),
}))

/** Sunucuya giden rapor isteklerinin sorgu parametreleri. */
let requests: URLSearchParams[] = []

const page = <T, S>(items: T[], summary: S) => ({
  items,
  page: 1,
  pageSize: 20,
  totalCount: items.length,
  totalPages: 1,
  hasPrevious: false,
  hasNext: false,
  summary,
})

const invoiceSummary = {
  count: 2,
  returnCount: 1,
  netTotal: 900,
  vatTotal: 180,
  grandTotal: 1080,
  withholdingTotal: 0,
  payableTotal: 1080,
}

const invoiceRows = [
  {
    id: 'f1',
    invoiceDate: '2026-12-01',
    invoiceNo: 'S-1',
    kind: 'Normal',
    dueDate: null,
    cariId: 'c1',
    cariTitle: 'Deniz Gıda',
    netTotal: 1000,
    vatTotal: 200,
    grandTotal: 1200,
    withholdingAmount: 0,
    payableTotal: 1200,
  },
  {
    id: 'f2',
    invoiceDate: '2026-12-05',
    invoiceNo: 'SR-1',
    kind: 'Return',
    dueDate: null,
    cariId: 'c1',
    cariTitle: 'Deniz Gıda',
    netTotal: -100,
    vatTotal: -20,
    grandTotal: -120,
    withholdingAmount: 0,
    payableTotal: -120,
  },
]

const unitPriceRow = {
  lineId: 'l1',
  invoiceId: 'f1',
  invoiceDate: '2026-02-10',
  invoiceNo: 'S-2',
  direction: 'Sales',
  kind: 'Normal',
  cariId: 'c1',
  cariTitle: 'Deniz Gıda',
  description: 'Portland Çimentosu',
  quantity: 5,
  unitName: 'Adet',
  unitPrice: 120,
  discountType: 'Rate',
  discountValue: 10,
  vatRate: 20,
}

beforeEach(() => {
  requests = []
  saved.length = 0
  const record = (request: Request) => requests.push(new URL(request.url).searchParams)
  server.use(
    http.get('/api/v1/reports/invoices', ({ request }) => {
      const params = new URL(request.url).searchParams
      if (params.get('format') === 'xlsx') {
        record(request)
        return new HttpResponse(new TextEncoder().encode('xlsx'), {
          headers: {
            'Content-Type': 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',
            'Content-Disposition': 'attachment; filename=Fatura-Listesi-Alis.xlsx',
          },
        })
      }
      record(request)
      return HttpResponse.json(page(invoiceRows, invoiceSummary))
    }),
    http.get('/api/v1/reports/unit-prices', ({ request }) => {
      record(request)
      return HttpResponse.json(
        page([unitPriceRow], {
          count: 1,
          minPrice: 70,
          maxPrice: 120,
          averagePrice: 92.5,
          lastPrice: 120,
          lastDate: '2026-02-10',
          totalQuantity: 116,
        }),
      )
    }),
    http.get('/api/v1/reports/due', ({ request }) => {
      record(request)
      return HttpResponse.json(
        page([], {
          count: 0,
          receivableTotal: 0,
          payableTotal: 0,
          overdueCount: 0,
          overdueTotal: 0,
        }),
      )
    }),
    http.get('/api/v1/cariler/:id', () =>
      HttpResponse.json({ id: 'c1', title: 'Deniz Gıda', taxNumber: '1111111114' }),
    ),
  )
})

afterEach(() => resetViewport())

const last = () => requests[requests.length - 1] ?? new URLSearchParams()

describe('Fatura listesi raporu', () => {
  it('adresteki filtreler sorguya, değişen filtre yeni sorguya yansır; özet ve toplam satırı', async () => {
    const user = userEvent.setup()
    renderRoutes(routes, '/panel/raporlar/faturalar?bas=2026-12-01&bit=2026-12-31&cari=c1', {
      session: makeSession(),
    })

    const table = await screen.findByRole('table', { name: 'Fatura listesi' })
    expect(Object.fromEntries(last())).toEqual({
      direction: 'Sales',
      from: '2026-12-01',
      to: '2026-12-31',
      cariId: 'c1',
      page: '1',
      pageSize: '20',
    })
    expect(within(table).getByText('İade')).toBeInTheDocument()
    expect(within(table).getByText('-100,00 ₺')).toBeInTheDocument()
    expect(within(table).getByText('900,00 ₺')).toBeInTheDocument() // toplam satırı (KDV hariç)
    const summary = screen.getByRole('region', { name: 'Özet' })
    expect(within(summary).getByText('1 iade dahil')).toBeInTheDocument()
    expect(within(summary).getByText('1.080,00 ₺')).toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Alış' }))
    await waitFor(() => expect(last().get('direction')).toBe('Purchase'))
    expect(last().get('cariId')).toBe('c1')

    await user.click(screen.getByRole('combobox', { name: 'Tür' }))
    await user.click(await screen.findByRole('option', { name: 'İade' }))
    await waitFor(() => expect(last().get('kind')).toBe('Return'))
  })

  it("Excel'e aktar aynı filtrelerle format=xlsx ister ve dosyayı kaydeder", async () => {
    const user = userEvent.setup()
    renderRoutes(routes, '/panel/raporlar/faturalar?yon=alis&bas=2026-01-01&bit=2026-06-30', {
      session: makeSession(),
    })
    await screen.findByRole('table', { name: 'Fatura listesi' })

    await user.click(screen.getByRole('button', { name: "Excel'e aktar" }))
    await waitFor(() => expect(saved).toHaveLength(1))
    expect(saved[0]?.fileName).toBe('Fatura-Listesi-Alis.xlsx')
    expect(Object.fromEntries(last())).toEqual({
      direction: 'Purchase',
      from: '2026-01-01',
      to: '2026-06-30',
      format: 'xlsx',
    })
  })

  it('küçük ekranda tablo yerine kart listesi', async () => {
    setViewportWidth(375)
    renderRoutes(routes, '/panel/raporlar/faturalar', { session: makeSession() })
    const list = await screen.findByRole('list', { name: 'Fatura listesi' })
    expect(within(list).getAllByRole('listitem')).toHaveLength(2)
    expect(screen.queryByRole('table')).not.toBeInTheDocument()
  })
})

describe('Birim fiyat arama', () => {
  it('2 karakterden kısa aramada istek atmaz; yazınca arar, istatistik kartlarını gösterir', async () => {
    const user = userEvent.setup()
    renderRoutes(routes, '/panel/birim-fiyat', { session: makeSession() })

    const input = await screen.findByLabelText('Ürün veya hizmet adı')
    await user.type(input, 'ç')
    expect(screen.getByText('Aramak için en az 2 karakter yazın.')).toBeInTheDocument()
    expect(requests).toHaveLength(0)

    await user.type(input, 'imento')
    await screen.findByRole('table', { name: 'Birim fiyat sonuçları' })
    expect(last().get('q')).toBe('çimento')
    const stats = screen.getByRole('region', { name: 'Fiyat özeti' })
    expect(within(stats).getByText('70,00 ₺')).toBeInTheDocument()
    expect(within(stats).getByText('92,50 ₺')).toBeInTheDocument()
    expect(within(stats).getByText('10.02.2026')).toBeInTheDocument()
    expect(screen.getByText('%10')).toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Alış' }))
    await waitFor(() => expect(last().get('direction')).toBe('Purchase'))
    expect(last().get('q')).toBe('çimento')
  })
})

describe('Vade raporu', () => {
  it('varsayılan pencere bugün ±30 gün; kapsam değişince sorgu güncellenir', async () => {
    const user = userEvent.setup()
    renderRoutes(routes, '/panel/raporlar/vade', { session: makeSession() })

    expect(await screen.findByText('Bu aralıkta vadesi gelen kayıt yok.')).toBeInTheDocument()
    expect(last().get('from')).toBe('2026-11-21')
    expect(last().get('to')).toBe('2027-01-20')
    expect(last().get('side')).toBe('All')

    await user.click(screen.getByRole('button', { name: 'Borçlar' }))
    await waitFor(() => expect(last().get('side')).toBe('Payable'))
  })
})

describe('Rapor menüsü', () => {
  it('tüm raporlara bağlantı verir', async () => {
    renderRoutes(routes, '/panel/raporlar', { session: makeSession() })
    const nav = await screen.findByRole('navigation', { name: 'Rapor listesi' })
    expect(within(nav).getAllByRole('link')).toHaveLength(7)
    expect(within(nav).getByRole('link', { name: /Birim fiyat arama/ })).toHaveAttribute(
      'href',
      '/panel/birim-fiyat',
    )
  })
})
