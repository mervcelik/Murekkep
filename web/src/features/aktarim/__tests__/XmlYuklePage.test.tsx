import { screen, waitFor as vi_waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import { routes } from '@/app/router'
import { makeSession } from '@/test/fixtures'
import { server } from '@/test/msw/server'
import { renderRoutes } from '@/test/render'
import type { InvoiceXmlPreview } from '../types'

const totals = {
  netTotal: 1000,
  vatTotal: 200,
  grandTotal: 1200,
  withholdingAmount: 0,
  payableTotal: 1200,
}

const preview: InvoiceXmlPreview = {
  fileId: 'file1',
  fileName: 'GIB2026000000001.xml',
  profileId: 'EARSIVFATURA',
  typeCode: 'SATIS',
  draft: {
    direction: 'Sales',
    kind: 'Normal',
    invoiceNo: 'GIB2026000000001',
    ettn: '0f3b6a52-8d1e-4c7a-9b2e-5a4c3d2e1f00',
    invoiceDate: '2026-12-18',
    dueDate: null,
    withholdingTenths: null,
    cariId: null,
    cariTitle: null,
    newCari: {
      title: 'ÖRNEK PLASTİK LTD. ŞTİ.',
      taxNumber: '9876543217',
      taxOffice: 'ÖRNEK VD',
      email: null,
      phone: null,
      address: 'Örnek Sokak No:1',
      city: 'Ankara',
      district: null,
      contactPerson: null,
      note: null,
    },
    lines: [
      {
        description: 'Döner Kafa Tamiratı',
        quantity: 2,
        unitCode: 'C62',
        unitName: null,
        unitPrice: 500,
        discountType: 'None',
        discountValue: 0,
        vatRate: 20,
      },
    ],
  },
  xmlTotals: totals,
  calculatedTotals: totals,
  notes: ['Ödeme Koşulu Vade 30 Gün'],
  warnings: [{ code: 'CARI_NOT_FOUND', message: '"ÖRNEK PLASTİK LTD. ŞTİ." carilerinizde yok.' }],
}

async function upload() {
  await userEvent.upload(
    await screen.findByLabelText('Fatura XML dosyasını buraya bırakın'),
    new File(['<Invoice/>'], 'fatura.xml', { type: 'application/xml' }),
  )
}

describe("XML'den fatura", () => {
  it('önizleme formu doldurur; yeni cari ile birlikte source=Xml olarak kaydedilir', async () => {
    let body: Record<string, unknown> | null = null
    server.use(
      http.post('/api/v1/imports/invoice-xml/preview', () => HttpResponse.json(preview)),
      http.post('/api/v1/invoices', async ({ request }) => {
        body = (await request.json()) as Record<string, unknown>
        return HttpResponse.json({ id: 'inv1' }, { status: 201 })
      }),
      http.get('/api/v1/invoices/inv1', () => HttpResponse.json({}, { status: 404 })),
    )
    const user = userEvent.setup()
    const { router } = renderRoutes(routes, '/panel/faturalar/xml', { session: makeSession() })
    await upload()

    expect(await screen.findByLabelText('Fatura no')).toHaveValue('GIB2026000000001')
    expect(screen.getByLabelText('Fatura tarihi')).toHaveValue('2026-12-18')
    expect(screen.getByText(/carilerinizde yok/)).toBeInTheDocument()
    expect(screen.getByText(/e-Arşiv fatura/)).toBeInTheDocument()
    const newCari = screen.getByRole('group', { name: 'Yeni cari' })
    expect(within(newCari).getByLabelText(/Cari ünvanı/)).toHaveValue('ÖRNEK PLASTİK LTD. ŞTİ.')
    expect(within(newCari).getByLabelText(/Vergi No/)).toHaveValue('9876543217')
    expect(screen.getByDisplayValue('Döner Kafa Tamiratı')).toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Faturayı kaydet' }))

    await vi_waitFor(() => expect(router.state.location.pathname).toBe('/panel/faturalar/inv1'))
    expect(body).toMatchObject({
      source: 'Xml',
      cariId: '00000000-0000-0000-0000-000000000000',
      direction: 'Sales',
      invoiceNo: 'GIB2026000000001',
      ettn: '0f3b6a52-8d1e-4c7a-9b2e-5a4c3d2e1f00',
      newCari: {
        title: 'ÖRNEK PLASTİK LTD. ŞTİ.',
        taxNumber: '9876543217',
        taxOffice: 'ÖRNEK VD',
        address: 'Örnek Sokak No:1',
        city: 'Ankara',
      },
      lines: [
        expect.objectContaining({
          description: 'Döner Kafa Tamiratı',
          quantity: 2,
          unitPrice: 500,
        }),
      ],
    })
  })

  it('"Mevcut cari seç" yeni cariyi kaldırır; cari seçilmeden kaydedilemez', async () => {
    server.use(http.post('/api/v1/imports/invoice-xml/preview', () => HttpResponse.json(preview)))
    const user = userEvent.setup()
    renderRoutes(routes, '/panel/faturalar/xml', { session: makeSession() })
    await upload()

    await user.click(await screen.findByRole('button', { name: 'Mevcut cari seç' }))
    expect(screen.queryByRole('group', { name: 'Yeni cari' })).not.toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Faturayı kaydet' }))
    expect(await screen.findByText('Cari seçin.')).toBeInTheDocument()
  })

  it('sunucu hatası (ör. döviz) gösterilir', async () => {
    server.use(
      http.post('/api/v1/imports/invoice-xml/preview', () =>
        HttpResponse.json(
          {
            title: 'İş kuralı ihlali',
            status: 422,
            detail: 'Sadece TL faturalar desteklenir. Bu faturanın para birimi: USD.',
            errorCode: 'INVOICE_XML_CURRENCY',
          },
          { status: 422 },
        ),
      ),
    )
    renderRoutes(routes, '/panel/faturalar/xml', { session: makeSession() })
    await upload()
    expect(await screen.findByText(/Sadece TL faturalar desteklenir/)).toBeInTheDocument()
  })
})
