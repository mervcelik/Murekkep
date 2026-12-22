import { expect, test } from '@playwright/test'
import { createReadyUser, login, mobileHeaders, uniqueSuffix } from './support.ts'

/**
 * Mail akışı (Faz 9): SMTP ayarı → test maili → faturayı resmi PDF ekiyle gönderme → geçmiş.
 * Gönderim geliştirme Mailpit'ine gider (docker compose: SMTP 1025, arayüz/API 8025).
 */
const mailpit = process.env.E2E_MAILPIT_URL ?? 'http://localhost:8025'
const smtpHost = process.env.E2E_MAILPIT_SMTP_HOST ?? 'localhost'
const smtpPort = process.env.E2E_MAILPIT_SMTP_PORT ?? '1025'

const pdf = Buffer.from(
  '%PDF-1.4\n1 0 obj << /Type /Catalog >> endobj\ntrailer << /Root 1 0 R >>\n%%EOF\n',
)

interface MailpitSummary {
  ID: string
  Subject: string
  Attachments: number
}

test('SMTP ayarlanır, fatura resmi PDF ekiyle gönderilir ve geçmişte görünür', async ({
  page,
  request,
}, testInfo) => {
  const user = await createReadyUser(request, 'Mail E2E')
  const auth = { ...mobileHeaders, Authorization: `Bearer ${user.accessToken}` }
  const recipient = `cari-${uniqueSuffix()}@musteri.test`
  const invoiceNo = `MAIL${Date.now().toString().slice(-12)}`

  const cari = await request.post('/api/v1/cariler', {
    headers: auth,
    data: { title: 'Deniz Gıda Ltd.', taxNumber: '1111111114', email: recipient },
  })
  expect(cari.ok()).toBeTruthy()
  const { id: cariId } = (await cari.json()) as { id: string }
  const invoice = await request.post('/api/v1/invoices', {
    headers: auth,
    data: {
      cariId,
      direction: 'Sales',
      kind: 'Normal',
      invoiceNo,
      invoiceDate: '2026-12-10',
      dueDate: null,
      lines: [
        {
          description: 'Danışmanlık',
          quantity: 1,
          unitCode: 'C62',
          unitPrice: 1000,
          discountType: 'None',
          discountValue: 0,
          vatRate: 20,
        },
      ],
    },
  })
  expect(invoice.ok()).toBeTruthy()
  const { id: invoiceId } = (await invoice.json()) as { id: string }

  await login(page, user.email, user.password)

  // SMTP ayarları
  await page.goto('/panel/mail')
  await expect(page.getByRole('heading', { name: 'Mail', exact: true })).toBeVisible()
  await page.getByLabel('SMTP sunucusu').fill(smtpHost)
  await page.getByLabel('Port').fill(smtpPort)
  await page.getByLabel('Güvenlik').click()
  await page.getByRole('option', { name: /Yok/ }).click()
  await page.getByLabel('Kullanıcı adı').fill('fatura@sirket.test')
  await page.getByLabel('Şifre').fill('uygulama-sifresi')
  await page.getByLabel('Gönderen e-posta').fill('fatura@sirket.test')
  await page.getByRole('button', { name: 'Kaydet' }).click()
  await expect(page.getByText('SMTP ayarları kaydedildi.')).toBeVisible()
  await expect(page.getByText(/Kayıtlı şifre var/)).toBeVisible()
  await page.screenshot({ path: testInfo.outputPath('mail-ayarlar.png'), fullPage: true })

  // Resmi PDF yokken gönderim kapalı
  await page.goto(`/panel/faturalar/${invoiceId}`)
  await expect(page.getByRole('button', { name: 'Mail gönder' })).toBeDisabled()
  await page.getByTestId('official-pdf-input').setInputFiles({
    name: `${invoiceNo}.pdf`,
    mimeType: 'application/pdf',
    buffer: pdf,
  })
  await expect(page.getByRole('button', { name: 'Görüntüle' })).toBeVisible()

  // Gönderim penceresi: alıcı cariden, konu şablondan, imza ekli
  await page.getByRole('button', { name: 'Mail gönder' }).click()
  const dialog = page.getByRole('dialog', { name: /Faturayı mail ile gönder/ })
  await expect(dialog.getByLabel('Alıcılar')).toHaveValue(recipient)
  await expect(dialog.getByLabel('Konu')).toHaveValue(`${invoiceNo} numaralı faturanız`)
  await expect(dialog.getByRole('textbox', { name: 'Mail metni' })).toContainText('Saygılarımızla')
  await expect(dialog.getByText(`${invoiceNo}.pdf`)).toBeVisible()
  await page.screenshot({ path: testInfo.outputPath('mail-gonder.png'), fullPage: true })
  await dialog.getByRole('button', { name: 'Gönder' }).click()
  await expect(dialog.getByText(/kuyruğuna alındı|Mail gönderildi/)).toBeVisible()
  await dialog.getByRole('button', { name: 'Kapat' }).click()

  // Mailpit'e ekiyle ulaşır (Hangfire işi)
  let found: MailpitSummary | undefined
  await expect
    .poll(
      async () => {
        const r = await request.get(`${mailpit}/api/v1/search`, {
          params: { query: `to:"${recipient}"` },
        })
        found = ((await r.json()) as { messages: MailpitSummary[] }).messages[0]
        return found?.Subject
      },
      { timeout: 30_000 },
    )
    .toBe(`${invoiceNo} numaralı faturanız`)
  expect(found?.Attachments).toBe(1)

  // Fatura detayındaki geçmişte "Gönderildi"
  await page.reload()
  const history = page.getByRole('region', { name: 'Mail gönderimleri' })
  await expect(history.getByText('Gönderildi')).toBeVisible()
  await expect(history.getByText(recipient)).toBeVisible()
})
