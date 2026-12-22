import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { beforeAll, describe, expect, it, vi } from 'vitest'
import type * as SharedUtils from '@/shared/utils'
import { makeSession } from '@/test/fixtures'
import { server } from '@/test/msw/server'
import { renderRoutes, renderWithProviders } from '@/test/render'
import { MailTemplatesEditor } from '../components/MailTemplatesEditor'
import { SendMailDialog } from '../components/SendMailDialog'
import type { MailDraft, MailLog, MailSettings, MailTemplate } from '../types'

vi.mock('@/shared/utils', async (importOriginal) => ({
  ...(await importOriginal<typeof SharedUtils>()),
  todayIstanbul: () => '2026-12-21',
}))

// ProseMirror jsdom'da olmayan ölçüm API'lerini çağırır.
beforeAll(() => {
  const rect = () => ({
    x: 0,
    y: 0,
    top: 0,
    left: 0,
    right: 0,
    bottom: 0,
    width: 0,
    height: 0,
    toJSON: () => ({}),
  })
  Range.prototype.getBoundingClientRect = rect as never
  Range.prototype.getClientRects = (() => ({
    length: 0,
    item: () => null,
    [Symbol.iterator]: [][Symbol.iterator],
  })) as never
  document.elementFromPoint = () => null
})

const INVOICE_PLACEHOLDERS = [
  'CariUnvan',
  'FaturaNo',
  'FaturaTarihi',
  'VadeTarihi',
  'GenelToplam',
  'SirketUnvan',
  'SirketLogo',
]

const templates: MailTemplate[] = [
  {
    kind: 'Invoice',
    subject: '{{FaturaNo}} numaralı faturanız',
    body: '<p>Sayın {{CariUnvan}},</p>',
    isDefault: true,
    placeholders: INVOICE_PLACEHOLDERS,
  },
  {
    kind: 'Statement',
    subject: '{{Yil}} yılı ekstreniz',
    body: '<p>Bakiye: {{Bakiye}}</p>',
    isDefault: true,
    placeholders: ['CariUnvan', 'Yil', 'Bakiye', 'SirketUnvan', 'SirketLogo'],
  },
  {
    kind: 'Signature',
    subject: null,
    body: '<p>Saygılarımızla, {{SirketUnvan}}</p>',
    isDefault: true,
    placeholders: ['SirketUnvan', 'SirketLogo'],
  },
]

const draft = (over: Partial<MailDraft> = {}): MailDraft => ({
  to: ['muhasebe@deniz.com'],
  subject: 'SAT-1 numaralı faturanız',
  body: '<p>Sayın Deniz Gıda,</p><p>Saygılarımızla, Örnek</p>',
  attachmentName: 'SAT-1.pdf',
  bccSelfByDefault: true,
  fromAddress: 'fatura@ornek.com',
  isConfigured: true,
  remainingToday: 150,
  placeholders: ['SirketLogo'],
  ...over,
})

const log = (over: Partial<MailLog> = {}): MailLog => ({
  id: 'log1',
  kind: 'Invoice',
  status: 'Sent',
  to: ['muhasebe@deniz.com'],
  bccSelf: true,
  subject: 'SAT-1 numaralı faturanız',
  invoiceId: 'inv1',
  invoiceNo: 'SAT-1',
  cariId: null,
  cariTitle: null,
  year: null,
  attempts: 1,
  error: null,
  createdAt: '2026-12-21T09:00:00Z',
  sentAt: '2026-12-21T09:00:02Z',
  ...over,
})

describe('Mail şablonları', () => {
  it('yer tutucu menüden eklenir, önizlemede örnek değerle görünür ve kaydedilir', async () => {
    let saved: unknown
    server.use(
      http.get('/api/v1/mail/templates', () => HttpResponse.json(templates)),
      http.put('/api/v1/mail/templates/Invoice', async ({ request }) => {
        saved = await request.json()
        return HttpResponse.json({ ...templates[0], ...(saved as object), isDefault: false })
      }),
    )
    renderWithProviders(<MailTemplatesEditor />, { session: makeSession() })

    const preview = await screen.findByTestId('mail-onizleme')
    // Örnek değer + imza önizlemede.
    expect(preview).toHaveTextContent('Sayın Deniz Gıda Ltd. Şti.,')
    expect(preview).toHaveTextContent('Saygılarımızla, Örnek Ticaret A.Ş.')

    const editor = screen.getByRole('textbox', { name: 'Mail metni' })
    await userEvent.click(editor)
    await userEvent.click(screen.getByRole('button', { name: 'Yer tutucu ekle' }))
    await userEvent.click(await screen.findByRole('menuitem', { name: /Genel toplam/ }))

    await waitFor(() => expect(preview).toHaveTextContent('12.000,00 ₺'))
    expect(editor).toHaveTextContent('{{GenelToplam}}')

    await userEvent.click(screen.getByRole('button', { name: 'Kaydet' }))
    await waitFor(() => expect(saved).toBeDefined())
    expect((saved as { body: string }).body).toContain('{{GenelToplam}}')
    expect((saved as { subject: string }).subject).toBe('{{FaturaNo}} numaralı faturanız')
  })

  it('konudaki bilinmeyen yer tutucu kaydı engeller', async () => {
    server.use(http.get('/api/v1/mail/templates', () => HttpResponse.json(templates)))
    renderWithProviders(<MailTemplatesEditor />, { session: makeSession() })

    const subject = await screen.findByRole('textbox', { name: 'Konu' })
    await userEvent.clear(subject)
    // userEvent'te { özel karakterdir; {{ ile yazılır.
    await userEvent.type(subject, 'Fatura {{{{Bakiye}}')
    expect(await screen.findByText('Bilinmeyen yer tutucu: {{Bakiye}}.')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Kaydet' })).toBeDisabled()
  })

  it('ekstre sekmesinde ekstre yer tutucuları, imza sekmesinde konu yok', async () => {
    server.use(http.get('/api/v1/mail/templates', () => HttpResponse.json(templates)))
    renderWithProviders(<MailTemplatesEditor />, { session: makeSession() })

    await userEvent.click(await screen.findByRole('tab', { name: 'Ekstre maili' }))
    expect(await screen.findByTestId('mail-onizleme')).toHaveTextContent('Bakiye: 4.250,00 ₺ (B)')

    await userEvent.click(screen.getByRole('tab', { name: 'İmza' }))
    await waitFor(() =>
      expect(screen.queryByRole('textbox', { name: 'Konu' })).not.toBeInTheDocument(),
    )
    expect(screen.getByRole('textbox', { name: 'İmza' })).toBeInTheDocument()
  })
})

describe('Mail gönderim penceresi', () => {
  it('taslağı doldurur; geçersiz alıcı gönderimi engeller; gönderim isteği doğru gövdeyle gider', async () => {
    let sent: unknown
    server.use(
      http.get('/api/v1/invoices/inv1/mail-draft', () => HttpResponse.json(draft())),
      http.post('/api/v1/invoices/inv1/send-mail', async ({ request }) => {
        sent = await request.json()
        return HttpResponse.json(log(), { status: 202 })
      }),
    )
    renderWithProviders(
      <SendMailDialog
        open
        target={{ kind: 'invoice', invoiceId: 'inv1', title: 'Fatura SAT-1' }}
        onClose={() => {}}
      />,
      { session: makeSession() },
    )

    const to = await screen.findByRole('textbox', { name: 'Alıcılar' })
    expect(to).toHaveValue('muhasebe@deniz.com')
    expect(screen.getByRole('textbox', { name: 'Konu' })).toHaveValue('SAT-1 numaralı faturanız')
    expect(screen.getByText('SAT-1.pdf')).toBeInTheDocument()
    const bcc = screen.getByRole('checkbox', {
      name: /Bana da gizli kopya gönder \(fatura@ornek.com\)/,
    })
    expect(bcc).toBeChecked()

    await userEvent.type(to, ', yanlis-adres')
    await userEvent.click(screen.getByRole('button', { name: 'Gönder' }))
    expect(await screen.findByText('Geçersiz adres: yanlis-adres')).toBeInTheDocument()
    expect(sent).toBeUndefined()

    await userEvent.clear(to)
    await userEvent.type(to, 'muhasebe@deniz.com; ali@deniz.com')
    await userEvent.click(bcc)
    await userEvent.click(screen.getByRole('button', { name: 'Gönder' }))

    expect(await screen.findByText(/Mail gönderildi/)).toBeInTheDocument()
    expect(sent).toMatchObject({
      to: ['muhasebe@deniz.com', 'ali@deniz.com'],
      subject: 'SAT-1 numaralı faturanız',
      bccSelf: false,
    })
    expect((sent as { body: string }).body).toContain('Sayın Deniz Gıda')
  })

  it('SMTP ayarı yoksa uyarı gösterir ve göndermeye izin vermez', async () => {
    server.use(
      http.get('/api/v1/invoices/inv1/mail-draft', () =>
        HttpResponse.json(draft({ isConfigured: false, fromAddress: null })),
      ),
    )
    renderRoutes(
      [
        {
          path: '/',
          element: (
            <SendMailDialog
              open
              target={{ kind: 'invoice', invoiceId: 'inv1', title: 'F' }}
              onClose={() => {}}
            />
          ),
        },
      ],
      '/',
      { session: makeSession() },
    )
    expect(await screen.findByRole('link', { name: 'SMTP ayarlarını' })).toHaveAttribute(
      'href',
      '/panel/mail',
    )
    expect(screen.getByRole('button', { name: 'Gönder' })).toBeDisabled()
  })

  it('ekstre taslağı seçilen yılla istenir ve sunucu hatası gösterilir', async () => {
    const years: string[] = []
    server.use(
      http.get('/api/v1/cariler/c1/statement/mail-draft', ({ request }) => {
        years.push(new URL(request.url).searchParams.get('year') ?? '')
        return HttpResponse.json(draft({ attachmentName: 'Ekstre-2025.pdf' }))
      }),
      http.post('/api/v1/cariler/c1/statement/send-mail', () =>
        HttpResponse.json(
          {
            title: 'Sınır',
            status: 429,
            detail: 'Bugünkü 200 mail sınırına ulaşıldı.',
            errorCode: 'MAIL_DAILY_LIMIT',
          },
          { status: 429 },
        ),
      ),
    )
    renderWithProviders(
      <SendMailDialog
        open
        target={{ kind: 'statement', cariId: 'c1', title: 'Deniz Gıda' }}
        onClose={() => {}}
      />,
      { session: makeSession() },
    )
    await screen.findByRole('textbox', { name: 'Alıcılar' })
    await userEvent.selectOptions(screen.getByLabelText('Yıl'), '2025')
    expect(await screen.findByText('Ekstre-2025.pdf')).toBeInTheDocument()
    expect(years).toEqual(['2026', '2025'])

    await userEvent.click(screen.getByRole('button', { name: 'Gönder' }))
    expect(await screen.findByText('Bugünkü 200 mail sınırına ulaşıldı.')).toBeInTheDocument()
  })
})

describe('Mail ayarları sayfası', () => {
  const settings: MailSettings = {
    host: 'smtp.ornek.com',
    port: 587,
    security: 'StartTls',
    username: 'fatura@ornek.com',
    hasPassword: true,
    fromName: 'Örnek Ticaret',
    fromAddress: 'fatura@ornek.com',
    bccSelfByDefault: false,
    isConfigured: true,
    dailyLimit: 200,
    remainingToday: 198,
  }

  it('şifre gösterilmez; boş bırakılırsa null gider; test maili formdaki ayarlarla', async () => {
    let put: unknown
    let test: unknown
    server.use(
      http.get('/api/v1/mail/settings', () => HttpResponse.json(settings)),
      http.put('/api/v1/mail/settings', async ({ request }) => {
        put = await request.json()
        return HttpResponse.json(settings)
      }),
      http.post('/api/v1/mail/settings/test', async ({ request }) => {
        test = await request.json()
        return HttpResponse.json(log({ kind: 'Test', to: ['ayse@ornek.com'] }))
      }),
    )
    const { default: MailPage } = await import('../pages/MailPage')
    renderRoutes([{ path: '/panel/mail', element: <MailPage /> }], '/panel/mail', {
      session: makeSession(),
    })

    const host = await screen.findByRole('textbox', { name: /SMTP sunucusu/ })
    expect(host).toHaveValue('smtp.ornek.com')
    expect(screen.getByLabelText('Şifre')).toHaveValue('')
    expect(screen.getByText(/Kayıtlı şifre var/)).toBeInTheDocument()
    expect(screen.getByText(/uygulama şifresi/)).toBeInTheDocument()

    await userEvent.clear(host)
    await userEvent.type(host, 'https://smtp.ornek.com')
    await userEvent.click(screen.getByRole('button', { name: 'Kaydet' }))
    expect(await screen.findByText(/Sadece sunucu adını girin/)).toBeInTheDocument()
    expect(put).toBeUndefined()

    await userEvent.clear(host)
    await userEvent.type(host, 'smtp.yeni.com')
    await userEvent.click(screen.getByRole('button', { name: 'Kaydet' }))
    await waitFor(() => expect(put).toBeDefined())
    expect(put).toMatchObject({
      host: 'smtp.yeni.com',
      port: 587,
      password: null,
      security: 'StartTls',
    })

    const section = screen.getByRole('region', { name: 'Test maili' })
    expect(within(section).getByRole('textbox', { name: 'Alıcı' })).toHaveValue('ayse@ornek.com')
    await userEvent.click(within(section).getByRole('button', { name: 'Test maili gönder' }))
    expect(await within(section).findByText(/Test maili gönderildi/)).toBeInTheDocument()
    expect(test).toMatchObject({ host: 'smtp.yeni.com', to: 'ayse@ornek.com' })
    expect(test).not.toHaveProperty('bccSelfByDefault')
  })
})
