import { screen } from '@testing-library/react'
import { afterEach, describe, expect, it } from 'vitest'
import { routes } from '@/app/router'
import { SESSION_HINT_KEY } from '@/shared/auth/slice'
import { server } from '@/test/msw/server'
import { renderRoutes } from '@/test/render'
import { setViewportWidth } from '@/test/viewport'
import { tanitimContent } from '../content'

/** Sayfa açılırken yapılan tüm ağ istekleri. */
function trackRequests() {
  const urls: string[] = []
  const listener = ({ request }: { request: Request }) => urls.push(request.url)
  server.events.on('request:start', listener)
  return urls
}

afterEach(() => {
  server.events.removeAllListeners()
  localStorage.clear()
})

describe('Tanıtım sayfası', () => {
  it('API çağırmadan açılır ve "Giriş yap" gösterir', async () => {
    const requests = trackRequests()
    renderRoutes(routes, '/')

    expect(
      await screen.findByRole('heading', { name: tanitimContent.hero.slogan }),
    ).toBeInTheDocument()
    const loginLinks = screen.getAllByRole('link', { name: 'Giriş yap' })
    expect(loginLinks.length).toBeGreaterThan(0)
    loginLinks.forEach((l) => expect(l).toHaveAttribute('href', '/giris'))
    expect(screen.queryByRole('link', { name: 'Panele git' })).not.toBeInTheDocument()
    expect(requests).toEqual([])
  })

  it('bu tarayıcıda oturum varsa "Panele git" gösterir (yine API çağırmadan)', async () => {
    localStorage.setItem(SESSION_HINT_KEY, '1')
    const requests = trackRequests()
    renderRoutes(routes, '/')

    const links = await screen.findAllByRole('link', { name: 'Panele git' })
    links.forEach((l) => expect(l).toHaveAttribute('href', '/panel'))
    expect(screen.queryByRole('link', { name: 'Giriş yap' })).not.toBeInTheDocument()
    expect(requests).toEqual([])
  })

  it('iletişim bağlantıları mailto: ve tel: biçimindedir', async () => {
    renderRoutes(routes, '/')

    const mail = await screen.findByRole('link', { name: new RegExp(tanitimContent.contact.email) })
    expect(mail).toHaveAttribute('href', `mailto:${tanitimContent.contact.email}`)
    const phone = screen
      .getByText(tanitimContent.contact.phoneDisplay, { exact: false })
      .closest('a')
    expect(phone?.getAttribute('href')).toBe('tel:+902120000000')
  })

  it('mobil genişlikte (375px) tüm bölümler görünür', async () => {
    setViewportWidth(375)
    renderRoutes(routes, '/')

    expect(
      await screen.findByRole('heading', { name: tanitimContent.hero.slogan }),
    ).toBeInTheDocument()
    for (const feature of tanitimContent.features) {
      expect(screen.getByRole('heading', { name: feature.title })).toBeInTheDocument()
    }
    expect(screen.getByRole('heading', { name: tanitimContent.contact.title })).toBeInTheDocument()
  })
})
