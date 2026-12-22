import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { server } from '@/test/msw/server'
import { renderWithProviders } from '@/test/render'
import { resetViewport, setViewportWidth } from '@/test/viewport'
import { InvoiceForm } from '../components/InvoiceForm'
import { emptyInvoice } from '../schema'

function mockCariler() {
  server.use(
    http.get('/api/v1/cariler', () =>
      HttpResponse.json({
        items: [
          {
            id: 'c1',
            title: 'Deniz Gıda Ltd.',
            taxNumber: '1111111114',
            city: null,
            phone: null,
            email: null,
            isActive: true,
          },
        ],
        page: 1,
        pageSize: 20,
        totalCount: 1,
        totalPages: 1,
        hasPrevious: false,
        hasNext: false,
      }),
    ),
  )
}

const renderForm = () => {
  mockCariler()
  const onSubmit = vi.fn()
  renderWithProviders(
    <InvoiceForm
      initial={{ ...emptyInvoice('Sales'), invoiceDate: '2026-12-01' }}
      initialCari={null}
      submitLabel="Kaydet"
      busy={false}
      error={undefined}
      onSubmit={onSubmit}
      onCancel={() => {}}
    />,
  )
  return { onSubmit }
}

const lineRows = () => screen.getAllByTestId('invoice-line')
const field = (line: number, name: string) => screen.getByLabelText(`${line}. kalem ${name}`)

afterEach(() => resetViewport())

describe('Fatura formu', () => {
  it('kalem ekler ve siler; tek kalem kaldığında silme pasiftir', async () => {
    renderForm()
    expect(lineRows()).toHaveLength(1)
    expect(screen.getByRole('button', { name: '1. kalemi sil' })).toBeDisabled()

    await userEvent.click(screen.getByRole('button', { name: 'Kalem ekle' }))
    await userEvent.click(screen.getByRole('button', { name: 'Kalem ekle' }))
    expect(lineRows()).toHaveLength(3)
    expect(field(3, 'açıklama')).toHaveFocus()

    await userEvent.type(field(2, 'açıklama'), 'İkinci')
    await userEvent.click(screen.getByRole('button', { name: '1. kalemi sil' }))
    expect(lineRows()).toHaveLength(2)
    expect(field(1, 'açıklama')).toHaveValue('İkinci')
  })

  it('son kalemde Enter yeni kalem ekler, form gönderilmez', async () => {
    const { onSubmit } = renderForm()
    await userEvent.type(field(1, 'açıklama'), 'Kaşar{Enter}')
    expect(lineRows()).toHaveLength(2)
    expect(field(2, 'açıklama')).toHaveFocus()
    // Önceki kalemde Enter bir sonrakine geçer, yeni kalem eklemez.
    await userEvent.type(field(1, 'miktar'), '{Enter}')
    expect(lineRows()).toHaveLength(2)
    expect(field(2, 'açıklama')).toHaveFocus()
    expect(onSubmit).not.toHaveBeenCalled()
  })

  it('toplamları anlık hesaplar: 3 × 33,335 (%20) + iskontolu kalem, tevkifat', async () => {
    renderForm()
    await userEvent.clear(field(1, 'miktar'))
    await userEvent.type(field(1, 'miktar'), '3')
    await userEvent.type(field(1, 'birim fiyat'), '33,335')

    const totals = screen.getByTestId('invoice-totals')
    expect(within(totals).getByLabelText('Genel toplam')).toHaveTextContent('120,01')
    expect(screen.getAllByTestId('line-total')[0]).toHaveTextContent('120,01')

    await userEvent.click(screen.getByRole('button', { name: 'Kalem ekle' }))
    await userEvent.type(field(2, 'birim fiyat'), '100')
    await userEvent.selectOptions(field(2, 'iskonto türü'), '%')
    await userEvent.type(field(2, 'iskonto'), '10')
    await userEvent.selectOptions(field(2, 'kdv oranı'), '%10')

    expect(within(totals).getByLabelText('Genel toplam')).toHaveTextContent('219,01')
    expect(within(totals).getByLabelText('Toplam KDV')).toHaveTextContent('29,00')

    await userEvent.selectOptions(screen.getByLabelText('Tevkifat'), '5/10')
    expect(within(totals).getByLabelText('Tevkifat (5/10)')).toHaveTextContent('-14,50')
    expect(within(totals).getByLabelText('Ödenecek tutar')).toHaveTextContent('204,51')
  })

  it('boş formda hataları gösterir ve göndermez', async () => {
    const { onSubmit } = renderForm()
    await userEvent.click(screen.getByRole('button', { name: 'Kaydet' }))

    expect(await screen.findByText('Cari seçin.')).toBeInTheDocument()
    expect(screen.getByText('Fatura numarası boş olamaz.')).toBeInTheDocument()
    expect(screen.getByText('Açıklama boş olamaz.')).toBeInTheDocument()
    expect(onSubmit).not.toHaveBeenCalled()
  })

  it('sunucuya sayısal değerleri gönderir, toplam göndermez; "Diğer" birim serbest ad ile gider', async () => {
    const { onSubmit } = renderForm()

    await userEvent.type(screen.getByLabelText('Cari'), 'Deniz')
    await userEvent.click(await screen.findByRole('option', { name: /Deniz Gıda/ }))
    await userEvent.type(screen.getByLabelText('Fatura no'), 'ABC2026000000001')
    await userEvent.type(field(1, 'açıklama'), 'Nakliye')
    await userEvent.clear(field(1, 'miktar'))
    await userEvent.type(field(1, 'miktar'), '1,5')
    await userEvent.selectOptions(field(1, 'birim'), 'Diğer…')
    await userEvent.type(field(1, 'birim adı'), 'Sefer')
    await userEvent.type(field(1, 'birim fiyat'), '200')
    await userEvent.click(screen.getByRole('button', { name: 'Kaydet' }))

    await waitFor(() => expect(onSubmit).toHaveBeenCalledTimes(1))
    const input = onSubmit.mock.calls[0]?.[0]
    expect(input).toEqual({
      cariId: 'c1',
      direction: 'Sales',
      kind: 'Normal',
      invoiceNo: 'ABC2026000000001',
      ettn: null,
      invoiceDate: '2026-12-01',
      dueDate: null,
      withholdingTenths: null,
      lines: [
        {
          description: 'Nakliye',
          quantity: 1.5,
          unitCode: null,
          unitName: 'Sefer',
          unitPrice: 200,
          discountType: 'None',
          discountValue: 0,
          vatRate: 20,
        },
      ],
    })
    expect(JSON.stringify(input)).not.toMatch(/Total|lineTotal/)
  })

  it('tutar iskontosu kalem tutarından büyükse reddeder; vade fatura tarihinden önce olamaz', async () => {
    const { onSubmit } = renderForm()
    await userEvent.type(field(1, 'birim fiyat'), '10')
    await userEvent.selectOptions(field(1, 'iskonto türü'), '₺')
    await userEvent.type(field(1, 'iskonto'), '11')
    await userEvent.type(screen.getByLabelText('Vade tarihi'), '2026-11-01')
    await userEvent.click(screen.getByRole('button', { name: 'Kaydet' }))

    expect(await screen.findByText('İskonto kalem tutarından büyük olamaz.')).toBeInTheDocument()
    expect(screen.getByText('Vade, fatura tarihinden önce olamaz.')).toBeInTheDocument()
    expect(onSubmit).not.toHaveBeenCalled()
  })

  it('küçük ekranda kalemler etiketli kart olarak görünür', () => {
    setViewportWidth(375)
    renderForm()
    const row = lineRows()[0]!
    expect(within(row).getByText('1. kalem')).toBeInTheDocument()
    expect(within(row).getByText('Tutar (KDV dahil)')).toBeInTheDocument()
  })
})
