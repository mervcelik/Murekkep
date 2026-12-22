import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import { routes } from '@/app/router'
import { makeSession } from '@/test/fixtures'
import { server } from '@/test/msw/server'
import { renderRoutes } from '@/test/render'
import type { Invoice, InvoiceListItem } from '../types'

const listItems: InvoiceListItem[] = [
  {
    id: 'f1',
    direction: 'Sales',
    kind: 'Normal',
    invoiceNo: 'ABC2026000000001',
    invoiceDate: '2026-12-01',
    dueDate: null,
    cariId: 'c1',
    cariTitle: 'Deniz Gıda Ltd.',
    grandTotal: 219.01,
    payableTotal: 219.01,
    hasOfficialPdf: true,
  },
  {
    id: 'f2',
    direction: 'Purchase',
    kind: 'Return',
    invoiceNo: 'TED-77',
    invoiceDate: '2026-11-20',
    dueDate: null,
    cariId: 'c2',
    cariTitle: 'Beta Tedarik',
    grandTotal: 120,
    payableTotal: 120,
    hasOfficialPdf: false,
  },
]

const invoice: Invoice = {
  id: 'f1',
  cariId: 'c1',
  cariTitle: 'Deniz Gıda Ltd.',
  direction: 'Sales',
  kind: 'Normal',
  source: 'Manual',
  invoiceNo: 'ABC2026000000001',
  ettn: null,
  invoiceDate: '2026-12-01',
  dueDate: '2026-12-31',
  withholdingTenths: null,
  grossTotal: 200.01,
  discountTotal: 10,
  netTotal: 190.01,
  vatTotal: 29,
  grandTotal: 219.01,
  withholdingAmount: 0,
  payableTotal: 219.01,
  currency: 'TRY',
  debitCredit: 'Debit',
  lines: [
    {
      id: 'l1',
      lineNo: 1,
      description: 'Kaşar peyniri',
      quantity: 3,
      unitCode: 'KGM',
      unitName: 'Kg',
      unitPrice: 33.335,
      discountType: 'None',
      discountValue: 0,
      vatRate: 20,
      grossAmount: 100.01,
      discountAmount: 0,
      netAmount: 100.01,
      vatAmount: 20,
      lineTotal: 120.01,
    },
    {
      id: 'l2',
      lineNo: 2,
      description: 'Nakliye',
      quantity: 1,
      unitCode: null,
      unitName: 'Sefer',
      unitPrice: 100,
      discountType: 'Rate',
      discountValue: 10,
      vatRate: 10,
      grossAmount: 100,
      discountAmount: 10,
      netAmount: 90,
      vatAmount: 9,
      lineTotal: 99,
    },
  ],
  vatBreakdown: [
    { vatRate: 10, netAmount: 90, vatAmount: 9 },
    { vatRate: 20, netAmount: 100.01, vatAmount: 20 },
  ],
  notes: [
    {
      id: 'n1',
      text: 'Ödeme 15 gün içinde.',
      authorName: 'Ayşe Yılmaz',
      createdAt: '2026-12-01T09:00:00Z',
    },
  ],
  officialPdf: null,
  createdAt: '2026-12-01T09:00:00Z',
  updatedAt: null,
}

const paged = <T,>(items: T[]) => ({
  items,
  page: 1,
  pageSize: 20,
  totalCount: items.length,
  totalPages: 1,
  hasPrevious: false,
  hasNext: false,
})

describe('Faturalar ekranları', () => {
  it('liste: tür, tutar ve resmi PDF göstergesi; yön filtresi sunucuya gider', async () => {
    const directions: (string | null)[] = []
    server.use(
      http.get('/api/v1/invoices', ({ request }) => {
        const direction = new URL(request.url).searchParams.get('direction')
        directions.push(direction)
        return HttpResponse.json(
          paged(direction ? listItems.filter((i) => i.direction === direction) : listItems),
        )
      }),
    )
    renderRoutes(routes, '/panel/faturalar', { session: makeSession() })

    const table = await screen.findByRole('table', { name: 'Fatura listesi' })
    const rows = within(table).getAllByRole('row').slice(1)
    expect(rows).toHaveLength(2)
    expect(within(rows[0]!).getByText('Satış faturası')).toBeInTheDocument()
    expect(within(rows[0]!).getAllByText('219,01 ₺')).toHaveLength(2)
    expect(within(rows[0]!).getByLabelText('Resmi PDF var')).toBeInTheDocument()
    expect(within(rows[1]!).getByText('Alış iade faturası')).toBeInTheDocument()
    expect(within(rows[1]!).getByLabelText('Resmi PDF yok')).toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Alış' }))
    expect(await screen.findByText('Beta Tedarik')).toBeInTheDocument()
    expect(screen.queryByText('Deniz Gıda Ltd.')).not.toBeInTheDocument()
    expect(directions).toContain('Purchase')
  })

  it('detay: kalemler, KDV dökümü, notlar ve resmi PDF yükleme alanı', async () => {
    server.use(http.get('/api/v1/invoices/f1', () => HttpResponse.json(invoice)))
    renderRoutes(routes, '/panel/faturalar/f1', { session: makeSession() })

    expect(
      await screen.findByRole('heading', { name: 'Fatura ABC2026000000001' }),
    ).toBeInTheDocument()
    expect(screen.getByText(/borç olarak işlendi/)).toBeInTheDocument()
    const lines = screen.getByRole('table', { name: 'Fatura kalemleri' })
    expect(within(lines).getByText('Kaşar peyniri')).toBeInTheDocument()
    expect(within(lines).getByText('3 Kg')).toBeInTheDocument()
    expect(within(lines).getByText('33,335 ₺')).toBeInTheDocument()
    expect(screen.getByLabelText('KDV %10 (matrah 90,00 ₺)')).toHaveTextContent('9,00 ₺')
    expect(screen.getByLabelText('Genel toplam')).toHaveTextContent('219,01 ₺')
    expect(screen.getByText('Ödeme 15 gün içinde.')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'PDF yükle' })).toBeInTheDocument()
  })

  it('detay: PDF olmayan dosyayı istemcide reddeder', async () => {
    server.use(http.get('/api/v1/invoices/f1', () => HttpResponse.json(invoice)))
    renderRoutes(routes, '/panel/faturalar/f1', { session: makeSession() })
    await screen.findByRole('heading', { name: 'Fatura ABC2026000000001' })

    const file = new File(['x'], 'fatura.png', { type: 'image/png' })
    await userEvent.upload(screen.getByTestId('official-pdf-input'), file, { applyAccept: false })
    expect(await screen.findByText('Sadece PDF dosyası yüklenebilir.')).toBeInTheDocument()
  })
})
