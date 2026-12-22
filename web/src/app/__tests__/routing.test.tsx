import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import { routes } from '@/app/router'
import { companyUser, makeSession, systemAdmin } from '@/test/fixtures'
import { server } from '@/test/msw/server'
import { renderRoutes } from '@/test/render'

const emptyCompanies = http.get('/api/v1/admin/companies', () =>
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
const noCookie = http.post('/api/v1/auth/refresh', () =>
  HttpResponse.json({ errorCode: 'INVALID_REFRESH_TOKEN' }, { status: 401 }),
)

describe('rol bazlı yönlendirme', () => {
  it('oturum yoksa /panel giriş ekranına yönlenir', async () => {
    server.use(noCookie)
    const { router } = renderRoutes(routes, '/panel')

    expect(await screen.findByRole('heading', { name: 'Giriş yap' })).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/giris')
  })

  it('sayfa yenilendiğinde cookie ile oturum sessizce geri gelir', async () => {
    server.use(http.post('/api/v1/auth/refresh', () => HttpResponse.json(makeSession())))
    const { router } = renderRoutes(routes, '/panel')

    expect(await screen.findByRole('heading', { name: 'Ana ekran' })).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/panel')
  })

  it('şirket kullanıcısı /admin açarsa /panel’e döner', async () => {
    const { router } = renderRoutes(routes, '/admin', { session: makeSession(companyUser) })

    expect(await screen.findByRole('heading', { name: 'Ana ekran' })).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/panel')
  })

  it('SystemAdmin /panel açarsa /admin’e döner', async () => {
    server.use(emptyCompanies)
    const { router } = renderRoutes(routes, '/panel', { session: makeSession(systemAdmin) })

    expect(await screen.findByRole('heading', { name: 'Şirketler' })).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/admin')
  })

  it('şifresini değiştirmesi gereken kullanıcı şifre değiştirme ekranına gider', async () => {
    const { router } = renderRoutes(routes, '/panel', {
      session: makeSession({ ...companyUser, mustChangePassword: true }),
    })

    expect(await screen.findByRole('heading', { name: 'Şifre değiştir' })).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/sifre-degistir')
  })

  it('admin giriş yapınca /admin’e, şirket kullanıcısı /panel’e gider', async () => {
    server.use(
      noCookie,
      emptyCompanies,
      http.post('/api/v1/auth/login', async ({ request }) => {
        const body = (await request.json()) as { email: string }
        return body.email === systemAdmin.email
          ? HttpResponse.json(makeSession(systemAdmin))
          : HttpResponse.json(makeSession(companyUser))
      }),
    )
    const { router } = renderRoutes(routes, '/giris')

    await userEvent.type(await screen.findByLabelText(/E-posta/), systemAdmin.email)
    await userEvent.type(screen.getByLabelText(/Şifre/), 'Admin12345')
    await userEvent.click(screen.getByRole('button', { name: 'Giriş yap' }))

    expect(await screen.findByRole('heading', { name: 'Şirketler' })).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/admin')
  })

  it('"Beni hatırla" varsayılan işaretsiz gider; işaretlenince true gider (K-063)', async () => {
    const bodies: { rememberMe?: boolean }[] = []
    server.use(
      noCookie,
      http.post('/api/v1/auth/login', async ({ request }) => {
        bodies.push((await request.json()) as { rememberMe?: boolean })
        return HttpResponse.json(
          { errorCode: 'INVALID_CREDENTIALS', detail: 'E-posta veya şifre hatalı.' },
          { status: 401 },
        )
      }),
    )
    renderRoutes(routes, '/giris')

    await userEvent.type(await screen.findByLabelText(/E-posta/), 'x@ornek.com')
    await userEvent.type(screen.getByLabelText(/Şifre/), 'yanlis123')
    const remember = screen.getByRole('checkbox', { name: /Beni hatırla/ })
    expect(remember).not.toBeChecked()
    await userEvent.click(screen.getByRole('button', { name: 'Giriş yap' }))
    await screen.findByText('E-posta veya şifre hatalı.')

    await userEvent.click(remember)
    await userEvent.click(screen.getByRole('button', { name: 'Giriş yap' }))
    await waitFor(() => expect(bodies).toHaveLength(2))
    expect(bodies.map((b) => b.rememberMe)).toEqual([false, true])
  })

  it('hatalı girişte sunucunun mesajını gösterir', async () => {
    server.use(
      noCookie,
      http.post('/api/v1/auth/login', () =>
        HttpResponse.json(
          { errorCode: 'INVALID_CREDENTIALS', detail: 'E-posta veya şifre hatalı.' },
          { status: 401 },
        ),
      ),
    )
    renderRoutes(routes, '/giris')

    await userEvent.type(await screen.findByLabelText(/E-posta/), 'x@ornek.com')
    await userEvent.type(screen.getByLabelText(/Şifre/), 'yanlis123')
    await userEvent.click(screen.getByRole('button', { name: 'Giriş yap' }))

    expect(await screen.findByText('E-posta veya şifre hatalı.')).toBeInTheDocument()
  })
})
