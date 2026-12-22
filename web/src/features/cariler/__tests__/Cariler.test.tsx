import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { describe, expect, it, vi } from 'vitest'
import { routes } from '@/app/router'
import { makeSession } from '@/test/fixtures'
import { server } from '@/test/msw/server'
import { renderRoutes, renderWithProviders } from '@/test/render'
import { CariForm } from '../components/CariForm'
import type { CariListItem } from '../types'

const items: CariListItem[] = [
  {
    id: 'c1',
    title: 'Deniz Gıda Ltd.',
    taxNumber: '1111111114',
    city: 'İzmir',
    phone: '0232 000 00 00',
    email: null,
    isActive: true,
  },
]

/** Liste ucunu taklit eder ve gelen arama parametrelerini kaydeder. */
function mockList() {
  const searches: (string | null)[] = []
  server.use(
    http.get('/api/v1/cariler', ({ request }) => {
      const search = new URL(request.url).searchParams.get('search')
      searches.push(search)
      const found = search ? items.filter((i) => i.title.toLowerCase().includes(search)) : items
      return HttpResponse.json({
        items: found,
        page: 1,
        pageSize: 20,
        totalCount: found.length,
        totalPages: found.length ? 1 : 0,
        hasPrevious: false,
        hasNext: false,
      })
    }),
  )
  return searches
}

describe('Cari formu', () => {
  const renderForm = () => {
    const onSubmit = vi.fn()
    renderWithProviders(<CariForm submitLabel="Kaydet" onSubmit={onSubmit} />)
    return { onSubmit }
  }

  it('ünvan ve vergi no boşsa hata gösterir, diğer alanlar zorunlu değildir', async () => {
    const { onSubmit } = renderForm()

    await userEvent.click(screen.getByRole('button', { name: 'Kaydet' }))

    expect(await screen.findByText('Ünvan boş olamaz.')).toBeInTheDocument()
    expect(screen.getByText('Vergi No / TCKN boş olamaz.')).toBeInTheDocument()
    expect(screen.queryAllByText(/boş olamaz/)).toHaveLength(2)
    expect(onSubmit).not.toHaveBeenCalled()
  })

  it('geçersiz vergi no ve e-postayı reddeder', async () => {
    const { onSubmit } = renderForm()

    await userEvent.type(screen.getByLabelText(/Ünvan/), 'Deniz Gıda')
    await userEvent.type(screen.getByLabelText(/Vergi No/), '1234567891')
    await userEvent.type(screen.getByLabelText(/E-posta/), 'muhasebe@')
    await userEvent.click(screen.getByRole('button', { name: 'Kaydet' }))

    expect(
      await screen.findByText('Geçerli bir Vergi No (10 hane) veya TCKN (11 hane) girin.'),
    ).toBeInTheDocument()
    expect(screen.getByText('Geçerli bir e-posta adresi girin.')).toBeInTheDocument()
    expect(onSubmit).not.toHaveBeenCalled()
  })

  it('geçerli formu gönderir; boş alanlar null, boşluklar temizlenmiş gider', async () => {
    const { onSubmit } = renderForm()

    await userEvent.type(screen.getByLabelText(/Ünvan/), '  Deniz Gıda  ')
    await userEvent.type(screen.getByLabelText(/Vergi No/), '10000000146')
    await userEvent.type(screen.getByLabelText(/Yetkili kişi/), 'Mehmet Kaya')
    await userEvent.click(screen.getByRole('button', { name: 'Kaydet' }))

    await waitFor(() => expect(onSubmit).toHaveBeenCalledOnce())
    expect(onSubmit.mock.calls[0]?.[0]).toEqual({
      title: 'Deniz Gıda',
      taxNumber: '10000000146',
      taxOffice: null,
      email: null,
      phone: null,
      address: null,
      city: null,
      district: null,
      contactPerson: 'Mehmet Kaya',
      note: null,
    })
  })

  it('sunucunun "vergi no kayıtlı" hatasını gösterir', () => {
    renderWithProviders(
      <CariForm
        submitLabel="Kaydet"
        onSubmit={() => undefined}
        error={{
          status: 409,
          data: {
            errorCode: 'CARI_TAX_NUMBER_EXISTS',
            detail: 'Bu vergi numarasıyla kayıtlı bir cari zaten var.',
          },
        }}
      />,
    )
    expect(screen.getByText('Bu vergi numarasıyla kayıtlı bir cari zaten var.')).toBeInTheDocument()
  })
})

describe('Cari listesi', () => {
  it('aramada her tuşta değil, yazma bitince tek istek atar (debounce)', async () => {
    const searches = mockList()
    renderRoutes(routes, '/panel/cariler', { session: makeSession() })

    expect(await screen.findByText('Deniz Gıda Ltd.')).toBeInTheDocument()
    const before = searches.length

    await userEvent.type(screen.getByRole('textbox', { name: 'Ara' }), 'deniz')

    await waitFor(() => expect(searches).toContain('deniz'))
    const afterTyping = searches.slice(before)
    expect(afterTyping).toEqual(['deniz'])
  })

  it('sonuç yoksa boş durum mesajı gösterir', async () => {
    mockList()
    renderRoutes(routes, '/panel/cariler', { session: makeSession() })
    await screen.findByText('Deniz Gıda Ltd.')

    await userEvent.type(screen.getByRole('textbox', { name: 'Ara' }), 'yok')

    expect(await screen.findByText('Aramaya uyan cari yok.')).toBeInTheDocument()
  })

  it('"Cari ekle" ile kaydedilen cari detay sayfasında açılır', async () => {
    mockList()
    server.use(
      http.post('/api/v1/cariler', async ({ request }) => {
        const body = (await request.json()) as { title: string; taxNumber: string }
        return HttpResponse.json(
          {
            ...body,
            id: 'yeni-1',
            taxOffice: null,
            email: null,
            phone: null,
            address: null,
            city: null,
            district: null,
            contactPerson: null,
            note: null,
            currency: 'TRY',
            isActive: true,
            createdAt: new Date().toISOString(),
          },
          { status: 201 },
        )
      }),
      http.get('/api/v1/cariler/yeni-1', () =>
        HttpResponse.json({
          id: 'yeni-1',
          title: 'Yeni Cari',
          taxNumber: '1234567890',
          taxOffice: null,
          email: null,
          phone: null,
          address: null,
          city: null,
          district: null,
          contactPerson: null,
          note: null,
          currency: 'TRY',
          isActive: true,
          createdAt: new Date().toISOString(),
        }),
      ),
      http.get('/api/v1/cariler/yeni-1/balance', () =>
        HttpResponse.json({
          cariId: 'yeni-1',
          asOf: null,
          debitTotal: 0,
          creditTotal: 0,
          balance: 0,
        }),
      ),
    )
    const { router } = renderRoutes(routes, '/panel/cariler?yeni=1', { session: makeSession() })

    const dialog = await screen.findByRole('dialog', { name: 'Cari ekle' })
    await userEvent.type(within(dialog).getByLabelText(/Ünvan/), 'Yeni Cari')
    await userEvent.type(within(dialog).getByLabelText(/Vergi No/), '1234567890')
    await userEvent.click(within(dialog).getByRole('button', { name: 'Kaydet' }))

    expect(await screen.findByRole('heading', { name: 'Yeni Cari' })).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/panel/cariler/yeni-1')
  })
})
