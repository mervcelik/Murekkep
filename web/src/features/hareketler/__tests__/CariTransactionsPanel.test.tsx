import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { afterEach, describe, expect, it } from 'vitest'
import { server } from '@/test/msw/server'
import { renderRoutes } from '@/test/render'
import { resetViewport, setViewportWidth } from '@/test/viewport'
import { CariTransactionsPanel } from '../components/CariTransactionsPanel'
import type { CariTransactionListItem } from '../types'

const cari = { id: 'c1', title: 'Deniz Gıda Ltd.' }

const row = (over: Partial<CariTransactionListItem>): CariTransactionListItem => ({
  id: 'x',
  type: 'DebitNote',
  date: '2026-12-01',
  dueDate: null,
  documentNo: null,
  description: null,
  debitCredit: 'Debit',
  amount: 0,
  paymentMethod: null,
  instrumentNumber: null,
  sourceType: 'Manual',
  sourceId: 'x',
  balance: 0,
  ...over,
})

// En yeni üstte (descending=true): bakiye 1000 B → 600 B → 300 B.
const items = [
  row({
    id: 't3',
    type: 'ReceivedCheque',
    date: '2026-12-05',
    debitCredit: 'Credit',
    amount: 300,
    instrumentNumber: 'CEK-001',
    balance: 300,
  }),
  row({
    id: 't2',
    type: 'Collection',
    date: '2026-12-03',
    debitCredit: 'Credit',
    amount: 400,
    paymentMethod: 'Cash',
    balance: 600,
  }),
  row({
    id: 't1',
    sourceId: 'inv1',
    type: 'SalesInvoice',
    sourceType: 'Invoice',
    documentNo: 'SAT001',
    amount: 1000,
    balance: 1000,
  }),
]

function mockList() {
  const requests: URL[] = []
  server.use(
    http.get('/api/v1/cariler/c1/transactions', ({ request }) => {
      requests.push(new URL(request.url))
      return HttpResponse.json({
        items,
        page: 1,
        pageSize: 50,
        totalCount: 3,
        totalPages: 1,
        hasPrevious: false,
        hasNext: false,
      })
    }),
  )
  return requests
}

const renderPanel = (canAdd = true) =>
  renderRoutes([{ path: '/', element: <CariTransactionsPanel cari={cari} canAdd={canAdd} /> }], '/')

afterEach(() => resetViewport())

describe('Cari hareketleri paneli', () => {
  it('en yeniyi üstte, Borç/Alacak ve yürüyen bakiyeyi B/A ile gösterir', async () => {
    setViewportWidth(1280)
    const requests = mockList()
    renderPanel()

    const table = await screen.findByRole('table', { name: 'Cari hareketleri' })
    const rows = within(table).getAllByRole('row').slice(1)
    expect(rows).toHaveLength(3)
    expect(within(rows[0]!).getByText('Alınan çek · CEK-001')).toBeInTheDocument()
    expect(within(rows[0]!).getByText('300,00 ₺ (B)')).toBeInTheDocument()
    expect(within(rows[1]!).getByText('Tahsilat · Nakit')).toBeInTheDocument()
    expect(within(rows[2]!).getByRole('link', { name: 'SAT001' })).toHaveAttribute(
      'href',
      '/panel/faturalar/inv1',
    )
    expect(within(rows[2]!).getByText('1.000,00 ₺ (B)')).toBeInTheDocument()
    expect(requests[0]!.searchParams.get('descending')).toBe('true')
  })

  it('"Tahsilat al" cari sabit pencereyi açar ve hareketi kaydeder', async () => {
    setViewportWidth(1280)
    mockList()
    let posted: unknown
    server.use(
      http.post('/api/v1/transactions', async ({ request }) => {
        posted = await request.json()
        return HttpResponse.json({ id: 'new' }, { status: 201 })
      }),
    )
    renderPanel()

    await userEvent.click(await screen.findByRole('button', { name: 'Tahsilat al' }))
    const dialog = await screen.findByRole('dialog', { name: 'Tahsilat al' })
    expect(within(dialog).getByText('Deniz Gıda Ltd.')).toBeInTheDocument()
    await userEvent.type(within(dialog).getByLabelText(/Tutar/), '250')
    await userEvent.click(within(dialog).getByRole('button', { name: 'Kaydet' }))

    await waitFor(() =>
      expect(screen.queryByRole('dialog', { name: 'Tahsilat al' })).not.toBeInTheDocument(),
    )
    expect(posted).toMatchObject({
      cariId: 'c1',
      type: 'Collection',
      amount: 250,
      paymentMethod: 'Cash',
    })
    expect(await screen.findByText('Hareket kaydedildi.')).toBeInTheDocument()
  })

  it('pasif caride yeni hareket düğmeleri yoktur', async () => {
    setViewportWidth(1280)
    mockList()
    renderPanel(false)
    await screen.findByRole('table', { name: 'Cari hareketleri' })
    expect(screen.queryByRole('button', { name: 'Tahsilat al' })).not.toBeInTheDocument()
  })

  it('küçük ekranda kart listesi gösterir; elle girilen satır düzenlemeyi açar', async () => {
    setViewportWidth(375)
    mockList()
    server.use(
      http.get('/api/v1/transactions/t2', () =>
        HttpResponse.json({
          ...items[1],
          cariId: 'c1',
          cariTitle: 'Deniz Gıda Ltd.',
          instrument: null,
          createdAt: '2026-12-03T10:00:00Z',
          updatedAt: null,
        }),
      ),
    )
    renderPanel()

    const list = await screen.findByRole('list', { name: 'Cari hareketleri' })
    expect(screen.queryByRole('table')).not.toBeInTheDocument()
    expect(within(list).getByText('Bakiye 600,00 ₺ (B)')).toBeInTheDocument()

    await userEvent.click(within(list).getByText('Tahsilat · Nakit'))
    const dialog = await screen.findByRole('dialog', { name: 'Tahsilat — düzenle' })
    expect(await within(dialog).findByLabelText(/Tutar/)).toHaveValue('400')
    expect(within(dialog).getByRole('button', { name: 'Sil' })).toBeInTheDocument()
  })
})
