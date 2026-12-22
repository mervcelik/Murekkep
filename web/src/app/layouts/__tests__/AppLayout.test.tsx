import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { makeSession } from '@/test/fixtures'
import { renderRoutes } from '@/test/render'
import { setViewportWidth } from '@/test/viewport'
import AppLayout from '../AppLayout'

const routes = [
  {
    path: '/panel',
    Component: AppLayout,
    children: [{ index: true, element: <h1>Ana ekran içeriği</h1> }],
  },
]

describe('AppLayout', () => {
  it('mobilde menü kapalı başlar ve menü butonuyla drawer olarak açılır', async () => {
    setViewportWidth(375)
    renderRoutes(routes, '/panel', { session: makeSession() })

    expect(screen.getByRole('heading', { name: 'Ana ekran içeriği' })).toBeInTheDocument()
    expect(screen.queryByRole('navigation', { name: 'Ana menü' })).not.toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Menüyü aç' }))

    const nav = await screen.findByRole('navigation', { name: 'Ana menü' })
    expect(within(nav).getByRole('link', { name: 'Ana ekran' })).toBeInTheDocument()
  })

  it('mobilde menüden bir sayfa seçilince drawer kapanır', async () => {
    setViewportWidth(375)
    renderRoutes(routes, '/panel', { session: makeSession() })

    await userEvent.click(screen.getByRole('button', { name: 'Menüyü aç' }))
    const nav = await screen.findByRole('navigation', { name: 'Ana menü' })
    await userEvent.click(within(nav).getByRole('link', { name: 'Ana ekran' }))

    await waitFor(() =>
      expect(screen.queryByRole('navigation', { name: 'Ana menü' })).not.toBeInTheDocument(),
    )
  })

  it('masaüstünde menü kalıcıdır ve menü butonu yoktur', () => {
    setViewportWidth(1280)
    renderRoutes(routes, '/panel', { session: makeSession() })

    const nav = screen.getByRole('navigation', { name: 'Ana menü' })
    expect(within(nav).getByRole('link', { name: 'Ana ekran' })).toHaveClass('active')
    expect(screen.queryByRole('button', { name: 'Menüyü aç' })).not.toBeInTheDocument()
  })
})
