import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { afterEach, describe, expect, it } from 'vitest'
import { server } from '@/test/msw/server'
import { neutralCarryOverStatus } from '@/test/msw/handlers'
import { renderRoutes } from '@/test/render'
import { resetViewport, setViewportWidth } from '@/test/viewport'
import { CarryOverReminder } from '../components/CarryOverReminder'
import DevirPage from '../pages/DevirPage'
import type { CarryOver, CarryOverStatus } from '../types'

const status = (over: Partial<CarryOverStatus>): CarryOverStatus => ({
  ...neutralCarryOverStatus,
  ...over,
})

const emptyPage = {
  items: [],
  page: 1,
  pageSize: 50,
  totalCount: 0,
  totalPages: 0,
  hasPrevious: false,
  hasNext: false,
}

const carryOver = (over: Partial<CarryOver>): CarryOver => ({
  id: 'co1',
  cariId: 'c1',
  cariTitle: 'Deniz Gıda Ltd.',
  year: 2027,
  amount: 600,
  debitCredit: 'Debit',
  source: 'Calculated',
  isStale: false,
  calculatedAt: '2026-12-17T10:00:00Z',
  updatedAt: null,
  ...over,
})

const renderReminder = () => renderRoutes([{ path: '/', element: <CarryOverReminder /> }], '/')

const renderPage = (path = '/panel/devir?yil=2027') =>
  renderRoutes([{ path: '/panel/devir', element: <DevirPage /> }], path)

afterEach(() => resetViewport())

describe('Devir hatırlatması (K-037) ve güncel değil uyarısı (K-065)', () => {
  it('devir yapılmamış ve önceki yılda hareket varsa "Devir yap" gösterir', async () => {
    server.use(
      http.get('/api/v1/carry-overs/status', () =>
        HttpResponse.json(status({ needsReminder: true })),
      ),
    )
    renderReminder()
    expect(await screen.findByText(/2027 devri henüz yapılmadı/)).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Devir yap' })).toHaveAttribute(
      'href',
      '/panel/devir?yil=2027',
    )
  })

  it('önceki yılda hareket yoksa ya da devir yapıldıysa hiçbir şey göstermez', async () => {
    let calls = 0
    server.use(
      http.get('/api/v1/carry-overs/status', () => {
        calls++
        return HttpResponse.json(status({ isDone: true }))
      }),
    )
    const { container } = renderReminder()
    await waitFor(() => expect(calls).toBe(1))
    expect(container).toBeEmptyDOMElement()
  })

  it('güncel olmayan yıllar için "Yeniden hesapla" gösterir', async () => {
    server.use(
      http.get('/api/v1/carry-overs/status', () =>
        HttpResponse.json(status({ isDone: true, isStale: true, staleYears: [2026, 2027] })),
      ),
    )
    renderReminder()
    expect(await screen.findByText(/2026, 2027 devri güncel değil/)).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Yeniden hesapla' })).toHaveAttribute(
      'href',
      '/panel/devir?yil=2026',
    )
  })
})

describe('Devir ekranı', () => {
  it('devir yapılmamış yılda "Devir yap" onaylanınca çalışır, sonuç ve liste güncellenir', async () => {
    setViewportWidth(1280)
    let done = false
    let runBody: unknown
    server.use(
      http.get('/api/v1/carry-overs/status', () =>
        HttpResponse.json(
          done
            ? status({ isDone: true, lastRunAt: '2026-12-17T10:00:00Z', carryOverCount: 1 })
            : status({ needsReminder: true }),
        ),
      ),
      http.get('/api/v1/carry-overs', () =>
        HttpResponse.json(
          done ? { ...emptyPage, items: [carryOver({})], totalCount: 1, totalPages: 1 } : emptyPage,
        ),
      ),
      http.post('/api/v1/carry-overs/2027/run', async ({ request }) => {
        runBody = await request.json()
        done = true
        return HttpResponse.json({
          year: 2027,
          yearsProcessed: [2027],
          created: 1,
          updated: 0,
          removed: 0,
          manualConflicts: [],
        })
      }),
    )
    renderPage()

    expect(await screen.findByText('2027 devri henüz yapılmadı')).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Devir yap' }))
    const confirm = await screen.findByRole('dialog')
    await userEvent.click(within(confirm).getByRole('button', { name: 'Devir yap' }))

    expect(await screen.findByText(/Devir tamamlandı: 1 yeni/)).toBeInTheDocument()
    expect(runBody).toEqual({ overwriteManual: false })
    const table = await screen.findByRole('table', { name: 'Devirler' })
    expect(within(table).getByText('600,00 ₺ (B)')).toBeInTheDocument()
    expect(screen.getByText('2027 devri yapıldı')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Yeniden hesapla' })).toBeInTheDocument()
  })

  it('güncel değilse uyarı bandı gösterir; elle devir çakışmasında onayla üzerine yazar', async () => {
    setViewportWidth(1280)
    const bodies: unknown[] = []
    server.use(
      http.get('/api/v1/carry-overs/status', () =>
        HttpResponse.json(
          status({ isDone: true, isStale: true, staleCount: 1, staleYears: [2027] }),
        ),
      ),
      http.get('/api/v1/carry-overs', () =>
        HttpResponse.json({
          ...emptyPage,
          items: [carryOver({ source: 'Manual', isStale: true, amount: 1000 })],
          totalCount: 1,
          totalPages: 1,
        }),
      ),
      http.post('/api/v1/carry-overs/2027/run', async ({ request }) => {
        const body = (await request.json()) as { overwriteManual: boolean }
        bodies.push(body)
        return HttpResponse.json({
          year: 2027,
          yearsProcessed: [2027],
          created: 0,
          updated: body.overwriteManual ? 1 : 0,
          removed: 0,
          manualConflicts: body.overwriteManual
            ? []
            : [
                {
                  carryOverId: 'co1',
                  cariId: 'c1',
                  cariTitle: 'Deniz Gıda Ltd.',
                  year: 2027,
                  manualAmount: 1000,
                  manualDebitCredit: 'Debit',
                  calculatedAmount: 250,
                  calculatedDebitCredit: 'Credit',
                },
              ],
        })
      }),
    )
    renderPage()

    const banner = await screen.findByText(/2027 devri güncel değil/)
    expect(banner).toBeInTheDocument()
    const table = await screen.findByRole('table', { name: 'Devirler' })
    expect(within(table).getByText('Güncel değil')).toBeInTheDocument()
    expect(within(table).getByText('Elle girilen')).toBeInTheDocument()

    await userEvent.click(
      within(screen.getByRole('alert')).getByRole('button', { name: 'Yeniden hesapla' }),
    )
    await userEvent.click(
      within(await screen.findByRole('dialog')).getByRole('button', { name: 'Yeniden hesapla' }),
    )

    const conflicts = await screen.findByRole('dialog', {
      name: 'Elle girilen devirler farklı çıktı',
    })
    expect(within(conflicts).getByText('1.000,00 ₺ (B)')).toBeInTheDocument()
    expect(within(conflicts).getByText('250,00 ₺ (A)')).toBeInTheDocument()
    await userEvent.click(within(conflicts).getByRole('button', { name: 'Hesaplananla değiştir' }))

    await waitFor(() =>
      expect(bodies).toEqual([{ overwriteManual: false }, { overwriteManual: true }]),
    )
    await waitFor(() =>
      expect(
        screen.queryByRole('dialog', { name: 'Elle girilen devirler farklı çıktı' }),
      ).not.toBeInTheDocument(),
    )
  })

  it('elle devir gönderir; önceki yıl verisi olan carinin hatasını gösterir', async () => {
    setViewportWidth(375)
    let body: unknown
    server.use(
      http.get('/api/v1/carry-overs', () => HttpResponse.json(emptyPage)),
      http.get('/api/v1/cariler', () =>
        HttpResponse.json({
          ...emptyPage,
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
          totalCount: 1,
          totalPages: 1,
        }),
      ),
      http.put('/api/v1/carry-overs/manual', async ({ request }) => {
        body = await request.json()
        return HttpResponse.json(
          {
            title: 'Çakışma',
            status: 409,
            errorCode: 'CARRY_OVER_HAS_PRIOR_DATA',
            detail: 'Bu carinin 2027 öncesinde hareketi var; devri "Devir yap" ile hesaplayın.',
          },
          { status: 409, headers: { 'Content-Type': 'application/problem+json' } },
        )
      }),
    )
    renderPage()

    await userEvent.click(await screen.findByRole('button', { name: 'Elle devir gir' }))
    const dialog = await screen.findByRole('dialog', { name: 'Elle devir gir' })
    await userEvent.type(within(dialog).getByLabelText('Cari'), 'Deniz')
    await userEvent.click(await screen.findByRole('option', { name: /Deniz Gıda/ }))
    await userEvent.type(within(dialog).getByLabelText(/Tutar/), '1500,25')
    await userEvent.selectOptions(within(dialog).getByLabelText('Yön'), 'Credit')
    await userEvent.click(within(dialog).getByRole('button', { name: 'Kaydet' }))

    expect(await within(dialog).findByText(/öncesinde hareketi var/)).toBeInTheDocument()
    expect(body).toEqual({ cariId: 'c1', year: 2027, amount: 1500.25, debitCredit: 'Credit' })
  })
})
