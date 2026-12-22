import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { describe, expect, it, vi } from 'vitest'
import { routes } from '@/app/router'
import { makeSession, systemAdmin } from '@/test/fixtures'
import { server } from '@/test/msw/server'
import { renderRoutes, renderWithProviders } from '@/test/render'
import { CreateUserDialog } from '../components/UserDialogs'

const emptyList = http.get('/api/v1/admin/companies', () =>
  HttpResponse.json({
    items: [],
    page: 1,
    pageSize: 20,
    totalCount: 0,
    totalPages: 0,
    hasPrevious: false,
    hasNext: false,
  }),
)

async function openCreateCompanyDialog() {
  server.use(emptyList)
  renderRoutes(routes, '/admin', { session: makeSession(systemAdmin) })
  await userEvent.click(await screen.findByRole('button', { name: /Şirket ekle/ }))
  return screen.findByRole('dialog', { name: 'Şirket ekle' })
}

describe('Şirket ekleme formu', () => {
  it('boş ünvan ve vergi numarası için hata gösterir, istek göndermez', async () => {
    const post = vi.fn()
    server.use(http.post('/api/v1/admin/companies', post))
    const dialog = await openCreateCompanyDialog()

    await userEvent.click(within(dialog).getByRole('button', { name: 'Oluştur' }))

    expect(await within(dialog).findByText('Ünvan boş olamaz.')).toBeInTheDocument()
    expect(within(dialog).getByText('Vergi No / TCKN boş olamaz.')).toBeInTheDocument()
    expect(post).not.toHaveBeenCalled()
  })

  it('kontrol hanesi tutmayan vergi numarasını reddeder', async () => {
    const dialog = await openCreateCompanyDialog()

    await userEvent.type(within(dialog).getByLabelText(/Ünvan/), 'Deneme Ltd.')
    await userEvent.type(within(dialog).getByLabelText(/Vergi No/), '1234567891')
    await userEvent.click(within(dialog).getByRole('button', { name: 'Oluştur' }))

    expect(
      await within(dialog).findByText('Geçerli bir Vergi No (10 hane) veya TCKN (11 hane) girin.'),
    ).toBeInTheDocument()
  })

  it('geçerli formu gönderir; boş isteğe bağlı alanlar null gider, sunucu hatası alana yazılır', async () => {
    let body: unknown
    server.use(
      http.post('/api/v1/admin/companies', async ({ request }) => {
        body = await request.json()
        return HttpResponse.json(
          {
            errorCode: 'VALIDATION_FAILED',
            errors: { email: ['Bu e-posta adresi kabul edilmedi.'] },
          },
          { status: 400 },
        )
      }),
    )
    const dialog = await openCreateCompanyDialog()

    await userEvent.type(within(dialog).getByLabelText(/Ünvan/), '  Deneme Ltd.  ')
    await userEvent.type(within(dialog).getByLabelText(/Vergi No/), '1234567890')
    await userEvent.click(within(dialog).getByRole('button', { name: 'Oluştur' }))

    expect(await within(dialog).findByText('Bu e-posta adresi kabul edilmedi.')).toBeInTheDocument()
    expect(body).toEqual({
      title: 'Deneme Ltd.',
      taxNumber: '1234567890',
      taxOffice: null,
      address: null,
      city: null,
      district: null,
      phone: null,
      email: null,
    })
  })
})

describe('Kullanıcı ekleme formu', () => {
  const renderDialog = (props: Partial<Parameters<typeof CreateUserDialog>[0]> = {}) => {
    const onSubmit = vi.fn()
    renderWithProviders(
      <CreateUserDialog open onSubmit={onSubmit} onClose={() => undefined} {...props} />,
    )
    return { onSubmit, dialog: screen.getByRole('dialog', { name: 'Kullanıcı ekle' }) }
  }

  it('geçersiz e-posta ve zayıf geçici şifreyi reddeder', async () => {
    const { onSubmit, dialog } = renderDialog()

    await userEvent.type(within(dialog).getByLabelText(/Ad soyad/), 'Ali Veli')
    await userEvent.type(within(dialog).getByLabelText(/E-posta/), 'ali@')
    await userEvent.type(within(dialog).getByLabelText(/Geçici şifre/), 'sadeceharf')
    await userEvent.click(within(dialog).getByRole('button', { name: 'Ekle' }))

    expect(await within(dialog).findByText('Geçerli bir e-posta adresi girin.')).toBeInTheDocument()
    expect(within(dialog).getByText('Şifre en az bir rakam içermeli.')).toBeInTheDocument()
    expect(onSubmit).not.toHaveBeenCalled()
  })

  it('kısa şifreyi reddeder, geçerli formu gönderir', async () => {
    const { onSubmit, dialog } = renderDialog()

    await userEvent.type(within(dialog).getByLabelText(/Ad soyad/), 'Ali Veli')
    await userEvent.type(within(dialog).getByLabelText(/E-posta/), 'ali@ornek.com')
    const password = within(dialog).getByLabelText(/Geçici şifre/)
    await userEvent.type(password, 'a1b2')
    await userEvent.click(within(dialog).getByRole('button', { name: 'Ekle' }))
    expect(await within(dialog).findByText('Şifre en az 8 karakter olmalı.')).toBeInTheDocument()

    await userEvent.clear(password)
    await userEvent.type(password, 'Gecici123')
    await userEvent.click(within(dialog).getByRole('button', { name: 'Ekle' }))

    await vi.waitFor(() => expect(onSubmit).toHaveBeenCalledOnce())
    expect(onSubmit.mock.calls[0]?.[0]).toEqual({
      fullName: 'Ali Veli',
      email: 'ali@ornek.com',
      temporaryPassword: 'Gecici123',
    })
  })

  it('sunucunun "e-posta kullanımda" hatasını gösterir', () => {
    renderDialog({
      error: {
        status: 409,
        data: { errorCode: 'USER_EMAIL_EXISTS', detail: 'Bu e-posta adresi zaten kullanılıyor.' },
      },
    })

    expect(screen.getByText('Bu e-posta adresi zaten kullanılıyor.')).toBeInTheDocument()
  })
})
