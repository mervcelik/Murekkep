import { randomUUID } from 'node:crypto'
import { readFileSync } from 'node:fs'
import { expect, test, type Page } from '@playwright/test'
import { createReadyUser, login, mobileHeaders, uniqueSuffix } from './support.ts'

/**
 * Kritik uçtan uca akışlar (Faz 10). Şirket/kullanıcı açma ve ilk giriş `kimlik.spec.ts`'dedir. Testler arayüzü
 * yayındaki güvenlik başlıkları (CSP) altında çalıştırır; CSP ihlali olursa test kalır.
 */
const shared = new URL('../../tests/shared/', import.meta.url)
const mailpit = process.env.E2E_MAILPIT_URL ?? 'http://localhost:8025'
const smtpHost = process.env.E2E_MAILPIT_SMTP_HOST ?? 'localhost'
const smtpPort = Number(process.env.E2E_MAILPIT_SMTP_PORT ?? '1025')
const thisYear = Number(
  new Intl.DateTimeFormat('en-CA', { timeZone: 'Europe/Istanbul', year: 'numeric' }).format(
    new Date(),
  ),
)
const pdf = Buffer.from(
  '%PDF-1.4\n1 0 obj << /Type /Catalog >> endobj\ntrailer << /Root 1 0 R >>\n%%EOF\n',
)

const violations = new WeakMap<Page, string[]>()
test.beforeEach(({ page }) => {
  const found: string[] = []
  violations.set(page, found)
  // Bağlam düzeyinde: açılan sekmeler de kapsanır.
  page.context().on('console', (m) => {
    if (m.text().includes('Content Security Policy')) found.push(m.text())
  })
})
test.afterEach(({ page }) => {
  expect(violations.get(page)).toEqual([])
})

test('girişten ekstreye: cari → satış faturası → tahsilat → ekstre PDF → panel güncel', async ({
  page,
  request,
}) => {
  const user = await createReadyUser(request, 'Kritik E2E')
  const start = await page.goto('/')
  expect(start?.headers()['content-security-policy']).toContain("script-src 'self'")
  await page.getByRole('link', { name: 'Giriş yap' }).first().click()
  await login(page, user.email, user.password)

  await page.getByRole('link', { name: 'Cari ekle' }).click()
  const cari = page.getByRole('dialog', { name: 'Cari ekle' })
  await cari.getByLabel('Ünvan').fill('Deniz Gıda Ltd.')
  await cari.getByLabel('Vergi No / TCKN').fill('1111111114')
  await cari.getByRole('button', { name: 'Kaydet' }).click()
  await expect(page.getByRole('heading', { name: 'Deniz Gıda Ltd.' })).toBeVisible()
  const cariUrl = page.url()

  await page.getByRole('tab', { name: 'Hareketler' }).click()
  await page.getByRole('link', { name: 'Satış faturası' }).click()
  await page.getByLabel('Fatura no').fill('KRT-0001')
  await page.getByLabel('1. kalem açıklama').fill('Danışmanlık')
  await page.getByLabel('1. kalem birim fiyat').fill('1000')
  await page.getByRole('button', { name: 'Kaydet' }).click()
  await expect(page.getByRole('heading', { name: 'Fatura KRT-0001' })).toBeVisible()
  await expect(page.getByLabel('Genel toplam')).toHaveText('1.200,00 ₺')

  await page.goto(cariUrl)
  await page.getByRole('tab', { name: 'Hareketler' }).click()
  await page.getByRole('button', { name: 'Tahsilat al' }).click()
  const collection = page.getByRole('dialog', { name: 'Tahsilat al' })
  await collection.getByLabel(/Tutar/).fill('450')
  await collection.getByRole('button', { name: 'Kaydet' }).click()
  await expect(collection).toBeHidden()
  await expect(page.getByLabel('Cari bakiyesi')).toContainText('750,00 ₺ (B)')

  await page.getByRole('button', { name: 'Ekstre PDF' }).click()
  const [download] = await Promise.all([
    page.waitForEvent('download'),
    page.getByRole('dialog').getByRole('button', { name: 'PDF indir' }).click(),
  ])
  expect(
    readFileSync(await download.path())
      .subarray(0, 5)
      .toString(),
  ).toBe('%PDF-')

  await page.goto('/panel')
  await expect(
    page.getByRole('link', { name: 'Toplam alacak: cari bakiye listesi' }),
  ).toContainText('750,00 ₺')
})

test("XML'den fatura → resmi PDF → mail", async ({ page, request }) => {
  const user = await createReadyUser(request, 'XML Mail E2E')
  const auth = { ...mobileHeaders, Authorization: `Bearer ${user.accessToken}` }
  const smtp = await request.put('/api/v1/mail/settings', {
    headers: auth,
    data: {
      host: smtpHost,
      port: smtpPort,
      security: 'None',
      fromAddress: 'fatura@sirket.test',
    },
  })
  expect(smtp.ok(), await smtp.text()).toBeTruthy()

  const invoiceNo = `KRT${uniqueSuffix().toUpperCase()}`.slice(0, 16)
  const recipient = `xml-${uniqueSuffix()}@musteri.test`
  const xml = readFileSync(new URL('einvoice/efatura-alis-coklu-kdv-iskonto.xml', shared), 'utf8')
    .replace(
      '<cbc:ID schemeID="VKN">1111111114</cbc:ID>',
      `<cbc:ID schemeID="VKN">${user.taxNumber}</cbc:ID>`,
    )
    .replace('TDK2026000000042', invoiceNo)
    .replace('7d4e2b1a-3c5f-4a6b-8e9d-0a1b2c3d4e5f', randomUUID())

  await login(page, user.email, user.password)
  await page.goto('/panel/faturalar/xml')
  await page.getByLabel('Fatura XML dosyasını buraya bırakın').setInputFiles({
    name: `${invoiceNo}.xml`,
    mimeType: 'application/xml',
    buffer: Buffer.from(xml),
  })
  await expect(page.getByLabel('Fatura no')).toHaveValue(invoiceNo)
  await page.getByRole('button', { name: 'Faturayı kaydet' }).click()
  await expect(page).toHaveURL(/\/panel\/faturalar\/[0-9a-f-]{36}$/)

  await page.getByTestId('official-pdf-input').setInputFiles({
    name: `${invoiceNo}.pdf`,
    mimeType: 'application/pdf',
    buffer: pdf,
  })
  await expect(page.getByRole('button', { name: 'Görüntüle' })).toBeVisible() // yükleme bitti

  // Derin bağlantı: fatura sayfası yenilenince oturum ve sayfa geri gelir.
  await page.reload()
  await expect(page.getByRole('heading', { name: `Fatura ${invoiceNo}` })).toBeVisible()

  // Resmi PDF yeni sekmede blob adresinden açılır (başsız tarayıcı göstermek yerine indirir; CSP ihlali afterEach'te).
  const [file] = await Promise.all([
    page.waitForResponse((r) => r.url().includes('/official-pdf?inline=true')),
    page.getByRole('button', { name: 'Görüntüle' }).click(),
  ])
  expect(file.status()).toBe(200)
  expect(file.headers()['content-type']).toContain('application/pdf')

  await page.getByRole('button', { name: 'Mail gönder' }).click()
  const dialog = page.getByRole('dialog', { name: /Faturayı mail ile gönder/ })
  await dialog.getByLabel('Alıcılar').fill(recipient)
  await dialog.getByRole('button', { name: 'Gönder' }).click()
  await expect(dialog.getByText(/kuyruğuna alındı|Mail gönderildi/)).toBeVisible()
  await expect
    .poll(
      async () => {
        const r = await request.get(`${mailpit}/api/v1/search`, {
          params: { query: `to:"${recipient}"` },
        })
        const { messages } = (await r.json()) as {
          messages: { Subject: string; Attachments: number }[]
        }
        return messages.map((m) => [m.Subject, m.Attachments])
      },
      { timeout: 30_000 },
    )
    .toEqual([[`${invoiceNo} numaralı faturanız`, 1]])
})

test("Excel'den 10 cari tek seferde aktarılır", async ({ page, request }) => {
  const user = await createReadyUser(request, 'Excel10 E2E')
  await login(page, user.email, user.password)
  await page.goto('/panel/cariler/excel')
  await page.getByLabel('Doldurduğunuz Excel dosyasını buraya bırakın').setInputFiles({
    name: 'cariler-10.xlsx',
    mimeType: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',
    buffer: readFileSync(new URL('excel/cariler-10.xlsx', shared)),
  })
  await expect(page.getByText('Hata yok')).toBeVisible()
  await page.getByRole('button', { name: 'Onayla ve kaydet' }).click()
  await expect(page.getByText('10 cari eklendi.')).toBeVisible()

  const list = await request.get('/api/v1/cariler', {
    headers: { ...mobileHeaders, Authorization: `Bearer ${user.accessToken}` },
  })
  expect(((await list.json()) as { totalCount: number }).totalCount).toBe(10)
})

test('devirden sonra yeni yılın ekstresi devir satırıyla başlar', async ({
  page,
  request,
}, testInfo) => {
  const user = await createReadyUser(request, 'Devir Ekstre E2E')
  const auth = { ...mobileHeaders, Authorization: `Bearer ${user.accessToken}` }
  const cari = await request.post('/api/v1/cariler', {
    headers: auth,
    data: { title: 'Deniz Gıda Ltd.', taxNumber: '1111111114' },
  })
  const { id: cariId } = (await cari.json()) as { id: string }
  for (const [date, amount] of [
    [`${thisYear - 1}-06-01`, 1000],
    [`${thisYear}-01-05`, 200],
  ] as const) {
    const r = await request.post('/api/v1/transactions', {
      headers: auth,
      data: { cariId, type: 'DebitNote', date, amount },
    })
    expect(r.ok()).toBeTruthy()
  }

  await login(page, user.email, user.password)
  await page.goto('/panel/devir')
  await page.getByRole('button', { name: 'Devir yap' }).click()
  await page.getByRole('dialog').getByRole('button', { name: 'Devir yap' }).click()
  await expect(page.getByText(/Devir tamamlandı: 1 yeni/)).toBeVisible()

  await page.goto(`/panel/raporlar/ekstre?cari=${cariId}&yil=${thisYear}`)
  const summary = page.getByRole('region', { name: 'Ekstre özeti' })
  await expect(summary).toContainText('1.000,00 ₺ (B)')
  await expect(summary).toContainText('1.200,00 ₺ (B)')
  const mobile = testInfo.project.name === 'mobil'
  const statement = page.getByRole(mobile ? 'list' : 'table', { name: 'Cari ekstre' })
  const first = mobile ? statement.getByRole('listitem').first() : statement.getByRole('row').nth(1) // 0: başlık
  await expect(first).toContainText('Devir')
  await expect(first).toContainText('1.000,00 ₺')
})

test('pasifleştirilen kullanıcının açık oturumu bir sonraki işlemde düşer', async ({
  page,
  request,
}) => {
  const user = await createReadyUser(request, 'Pasif E2E')
  await login(page, user.email, user.password)

  // Ana ekranın kendi istekleri bitsin; oturumu düşüren istek sonraki işlem olsun.
  await expect(page.getByRole('link', { name: 'Toplam alacak: cari bakiye listesi' })).toBeVisible()
  await page.waitForLoadState('networkidle')

  const off = await request.post(`/api/v1/admin/users/${user.userId}/deactivate`, {
    headers: user.adminHeaders,
  })
  expect(off.ok(), await off.text()).toBeTruthy()

  // Sayfa yenilenmeden, açık oturumla sonraki işlem.
  await page.getByRole('link', { name: 'Cari ekle' }).click()
  await expect(page).toHaveURL(/\/giris/)

  await page.getByLabel('E-posta').fill(user.email)
  await page.getByLabel('Şifre', { exact: true }).fill(user.password)
  await page.getByRole('button', { name: 'Giriş yap' }).click()
  await expect(page.getByRole('alert')).toBeVisible()
  await expect(page).toHaveURL(/\/giris/)
})

test('375 px ekranda fatura girişi tamamlanır, yatay taşma olmaz', async ({
  page,
  request,
}, testInfo) => {
  test.skip(testInfo.project.name !== 'mobil', 'Sadece mobil')
  await page.setViewportSize({ width: 375, height: 667 })
  const user = await createReadyUser(request, 'Mobil E2E')
  await request.post('/api/v1/cariler', {
    headers: { ...mobileHeaders, Authorization: `Bearer ${user.accessToken}` },
    data: { title: 'Deniz Gıda Ltd.', taxNumber: '1111111114' },
  })
  await login(page, user.email, user.password)
  await page.getByRole('link', { name: 'Fatura ekle' }).click()
  await page.getByLabel('Cari', { exact: true }).fill('Deniz')
  await page.getByRole('option', { name: /Deniz Gıda/ }).click()
  await page.getByLabel('Fatura no').fill('MOB-0001')
  await page.getByLabel('1. kalem açıklama').fill('Danışmanlık')
  await page.getByLabel('1. kalem birim fiyat').fill('1000')
  const overflow = () =>
    page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)
  expect(await overflow()).toBeLessThanOrEqual(0)
  await page.getByRole('button', { name: 'Kaydet' }).click()

  await expect(page.getByRole('heading', { name: 'Fatura MOB-0001' })).toBeVisible()
  await expect(page.getByLabel('Genel toplam')).toHaveText('1.200,00 ₺')
  expect(await overflow()).toBeLessThanOrEqual(0)
})
