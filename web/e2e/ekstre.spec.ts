import { readFileSync } from 'node:fs'
import { expect, test } from '@playwright/test'
import { createReadyUser, login, mobileHeaders } from './support.ts'

const thisYear = Number(
  new Intl.DateTimeFormat('en-CA', { timeZone: 'Europe/Istanbul', year: 'numeric' }).format(
    new Date(),
  ),
)

/** 1×1 piksel PNG. */
const png = Buffer.from(
  'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==',
  'base64',
)

/**
 * Faz 6: şirket logosu yüklenir; cari ekstresi PDF indirilir; tüm ekstreler arka planda (Hangfire) ZIP olarak
 * hazırlanır, ilerleme izlenir ve indirilir.
 */
test('logo → ekstre PDF → toplu ZIP', async ({ page, request }, testInfo) => {
  const user = await createReadyUser(request, 'Ekstre E2E')
  const auth = { ...mobileHeaders, Authorization: `Bearer ${user.accessToken}` }
  const cariIds: string[] = []
  for (const [title, taxNumber] of [
    ['Çağ Deniz Gıda Ltd. Şti.', '1111111114'],
    ['Bora Yapı A.Ş.', '2222222224'],
  ]) {
    const r = await request.post('/api/v1/cariler', { headers: auth, data: { title, taxNumber } })
    expect(r.ok()).toBeTruthy()
    cariIds.push(((await r.json()) as { id: string }).id)
  }
  for (const [cariId, type, amount] of [
    [cariIds[0], 'DebitNote', 1000],
    [cariIds[1], 'CreditNote', 250],
  ] as const) {
    const r = await request.post('/api/v1/transactions', {
      headers: auth,
      data: { cariId, type, date: `${thisYear}-03-01`, amount },
    })
    expect(r.ok()).toBeTruthy()
  }

  await login(page, user.email, user.password)

  // Logo
  await page.goto('/panel/sirket')
  await expect(page.getByText('Logo yok')).toBeVisible()
  await page
    .getByLabel('Logo dosyası')
    .setInputFiles({ name: 'logo.png', mimeType: 'image/png', buffer: png })
  await expect(page.getByRole('img', { name: 'Şirket logosu' })).toBeVisible()
  await expect(page.getByRole('button', { name: 'Logoyu değiştir' })).toBeVisible()
  await page.screenshot({ path: testInfo.outputPath('logo.png'), fullPage: true })

  // Tekli ekstre PDF
  await page.goto(`/panel/cariler/${cariIds[0]}`)
  await page.getByRole('button', { name: 'Ekstre PDF' }).click()
  const pdfDialog = page.getByRole('dialog', { name: 'Ekstre PDF' })
  await expect(pdfDialog.getByLabel('Yıl')).toHaveValue(String(thisYear))
  const [pdf] = await Promise.all([
    page.waitForEvent('download'),
    pdfDialog.getByRole('button', { name: 'PDF indir' }).click(),
  ])
  expect(pdf.suggestedFilename()).toBe(`Ekstre-${thisYear}-Cag-Deniz-Gida-Ltd-Sti.pdf`)
  const pdfBytes = readFileSync(await pdf.path())
  expect(pdfBytes.subarray(0, 5).toString()).toBe('%PDF-')
  await expect(pdfDialog).toBeHidden()

  // Toplu ZIP (arka plan işi)
  await page.goto('/panel/cariler')
  await page.getByRole('button', { name: 'Tüm ekstreler (ZIP)' }).click()
  const zipDialog = page.getByRole('dialog', { name: 'Tüm ekstreleri indir (ZIP)' })
  await zipDialog.getByRole('button', { name: 'Hazırla' }).click()
  await expect(zipDialog.getByText(/2 cari ekstresi hazır/)).toBeVisible({ timeout: 30_000 })
  await page.screenshot({ path: testInfo.outputPath('zip.png'), fullPage: true })
  const [zip] = await Promise.all([
    page.waitForEvent('download'),
    zipDialog.getByRole('button', { name: 'ZIP indir' }).click(),
  ])
  expect(zip.suggestedFilename()).toMatch(new RegExp(`^Ekstreler-${thisYear}-.+[.]zip$`))
  const zipBytes = readFileSync(await zip.path())
  expect(zipBytes.subarray(0, 2).toString()).toBe('PK')
})
