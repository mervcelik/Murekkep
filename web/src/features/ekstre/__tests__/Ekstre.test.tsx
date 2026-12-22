import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import type * as SharedUtils from '@/shared/utils'
import { server } from '@/test/msw/server'
import { renderWithProviders } from '@/test/render'
import { StatementPdfDialog } from '../components/StatementPdfDialog'
import { StatementsZipDialog } from '../components/StatementsZipDialog'
import type { ExportJob } from '../types'

const saved = vi.hoisted(() => [] as { url: string; fileName: string }[])
vi.mock('@/shared/utils', async (importOriginal) => ({
  ...(await importOriginal<typeof SharedUtils>()),
  todayIstanbul: () => '2026-12-17',
  saveDownloadedFile: (file: { url: string; fileName: string }) => saved.push(file),
}))

const job = (over: Partial<ExportJob>): ExportJob => ({
  id: 'job1',
  kind: 'StatementsZip',
  year: 2026,
  status: 'Queued',
  processed: 0,
  total: 0,
  fileId: null,
  fileName: null,
  error: null,
  createdAt: '2026-12-17T10:00:00Z',
  completedAt: null,
  ...over,
})

beforeEach(() => {
  saved.length = 0
  URL.createObjectURL = vi.fn(() => 'blob:test')
  URL.revokeObjectURL = vi.fn()
})
afterEach(() => vi.restoreAllMocks())

describe('Toplu ekstre ZIP ilerlemesi', () => {
  it('sırada → hazırlanıyor (ilerleme) → hazır; indir dosyayı ister', async () => {
    const states = [
      job({ status: 'Running', total: 3, processed: 1 }),
      job({ status: 'Running', total: 3, processed: 2 }),
      job({
        status: 'Completed',
        total: 3,
        processed: 3,
        fileId: 'file1',
        fileName: 'Ekstreler-2026-Ornek.zip',
      }),
    ]
    let polls = 0
    let startBody: unknown
    let fileRequests = 0
    server.use(
      http.post('/api/v1/exports/statements-zip', async ({ request }) => {
        startBody = await request.json()
        return HttpResponse.json(job({}), { status: 202 })
      }),
      http.get('/api/v1/exports/job1', () =>
        HttpResponse.json(states[Math.min(polls++, states.length - 1)]),
      ),
      http.get('/api/v1/files/file1', () => {
        fileRequests++
        return new HttpResponse(new TextEncoder().encode('zip'), {
          headers: {
            'Content-Type': 'application/zip',
            'Content-Disposition': "attachment; filename*=UTF-8''Ekstreler-2026-Ornek.zip",
          },
        })
      }),
    )
    renderWithProviders(<StatementsZipDialog open onClose={() => {}} pollInterval={30} />)

    await userEvent.selectOptions(screen.getByLabelText('Yıl'), '2026')
    await userEvent.click(screen.getByRole('button', { name: 'Hazırla' }))
    expect(startBody).toEqual({ year: 2026 })

    expect(await screen.findByText(/Hazırlanıyor… [12] \/ 3 cari/)).toBeInTheDocument()
    expect(screen.getByRole('progressbar', { name: 'ZIP hazırlanıyor' })).toBeInTheDocument()
    expect(screen.getByLabelText('Yıl')).toBeDisabled()

    expect(
      await screen.findByText(/3 cari ekstresi hazır: Ekstreler-2026-Ornek.zip/),
    ).toBeInTheDocument()
    const pollsWhenDone = polls
    await userEvent.click(screen.getByRole('button', { name: 'ZIP indir' }))
    await waitFor(() =>
      expect(saved).toEqual([{ url: 'blob:test', fileName: 'Ekstreler-2026-Ornek.zip' }]),
    )
    expect(fileRequests).toBe(1)
    await new Promise((r) => setTimeout(r, 120))
    expect(polls).toBe(pollsWhenDone)
  })

  it('cari yoksa bilgi, iş başarısızsa hata ve "Tekrar dene" gösterir', async () => {
    let attempt = 0
    server.use(
      http.post('/api/v1/exports/statements-zip', () => {
        attempt++
        return HttpResponse.json(
          attempt === 1
            ? job({ status: 'Failed', error: 'Ekstreler hazırlanamadı. Lütfen tekrar deneyin.' })
            : job({ id: 'job2', status: 'Completed' }),
          { status: 202 },
        )
      }),
    )
    renderWithProviders(<StatementsZipDialog open onClose={() => {}} pollInterval={30} />)

    await userEvent.click(screen.getByRole('button', { name: 'Hazırla' }))
    expect(await screen.findByText(/Lütfen tekrar deneyin/)).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Tekrar dene' }))
    expect(await screen.findByText(/hareketi veya devri olan cari yok/)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'ZIP indir' })).not.toBeInTheDocument()
  })
})

describe('Ekstre PDF', () => {
  it('seçilen yılın PDF ekstresini ister ve sunucunun verdiği adla indirir', async () => {
    let url: URL | undefined
    server.use(
      http.get('/api/v1/cariler/c1/statement', ({ request }) => {
        url = new URL(request.url)
        return new HttpResponse(new TextEncoder().encode('%PDF-'), {
          headers: {
            'Content-Type': 'application/pdf',
            'Content-Disposition': 'attachment; filename=Ekstre-2025-Deniz.pdf',
          },
        })
      }),
    )
    const onClose = vi.fn()
    renderWithProviders(
      <StatementPdfDialog open cariId="c1" cariTitle="Deniz Gıda" onClose={onClose} />,
    )
    const dialog = screen.getByRole('dialog', { name: 'Ekstre PDF' })
    await userEvent.selectOptions(within(dialog).getByLabelText('Yıl'), '2025')
    await userEvent.click(within(dialog).getByRole('button', { name: 'PDF indir' }))

    await waitFor(() =>
      expect(saved).toEqual([{ url: 'blob:test', fileName: 'Ekstre-2025-Deniz.pdf' }]),
    )
    expect(url?.searchParams.get('year')).toBe('2025')
    expect(url?.searchParams.get('format')).toBe('pdf')
    expect(onClose).toHaveBeenCalled()
  })

  it('sunucu hatasını gösterir', async () => {
    server.use(
      http.get('/api/v1/cariler/c1/statement', () =>
        HttpResponse.json(
          { title: 'Bulunamadı', status: 404, detail: 'Cari bulunamadı.' },
          { status: 404, headers: { 'Content-Type': 'application/problem+json' } },
        ),
      ),
    )
    renderWithProviders(
      <StatementPdfDialog open cariId="c1" cariTitle="Deniz" onClose={() => {}} />,
    )
    await userEvent.click(screen.getByRole('button', { name: 'PDF indir' }))
    expect(await screen.findByText('Cari bulunamadı.')).toBeInTheDocument()
    expect(saved).toEqual([])
  })
})
