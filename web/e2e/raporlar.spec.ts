import { readFileSync } from 'node:fs'
import { expect, test, type APIRequestContext } from '@playwright/test'
import { createReadyUser, login, mobileHeaders } from './support.ts'

const today = new Intl.DateTimeFormat('en-CA', { timeZone: 'Europe/Istanbul' }).format(new Date())

const addDays = (iso: string, days: number) => {
  const d = new Date(`${iso}T00:00:00Z`)
  d.setUTCDate(d.getUTCDate() + days)
  return d.toISOString().slice(0, 10)
}

async function post(request: APIRequestContext, token: string, url: string, data: object) {
  const r = await request.post(url, {
    headers: { ...mobileHeaders, Authorization: `Bearer ${token}` },
    data,
  })
  expect(r.ok(), await r.text()).toBeTruthy()
  return (await r.json()) as { id: string }
}

const line = (description: string, quantity: number, unitPrice: number, vatRate: number) => ({
  description,
  quantity,
  unitCode: 'C62',
  unitPrice,
  discountType: 'None',
  discountValue: 0,
  vatRate,
})

/**
 * Faz 7: ana ekran özeti gerçek rakamlarla → karttan filtreli fatura raporuna → Excel; birim fiyat arama; cari ekstre
 * ekranda.
 */
test('ana ekran → raporlar → birim fiyat → ekstre', async ({ page, request }, testInfo) => {
  const user = await createReadyUser(request, 'Rapor E2E')
  const token = user.accessToken
  const deniz = await post(request, token, '/api/v1/cariler', {
    title: 'Çağ Deniz Gıda Ltd. Şti.',
    taxNumber: '1111111114',
  })
  const bora = await post(request, token, '/api/v1/cariler', {
    title: 'Bora Yapı A.Ş.',
    taxNumber: '2222222224',
  })
  // Bu ay satış: 1000 + %20 → 1000 / 200 / 1200; alış: 500 + %10 → 500 / 50 / 550
  await post(request, token, '/api/v1/invoices', {
    cariId: deniz.id,
    direction: 'Sales',
    kind: 'Normal',
    invoiceNo: 'S-1',
    invoiceDate: today,
    dueDate: addDays(today, 3),
    lines: [line('ÇİMENTO 50 KG', 10, 100, 20)],
  })
  await post(request, token, '/api/v1/invoices', {
    cariId: bora.id,
    direction: 'Purchase',
    kind: 'Normal',
    invoiceNo: 'P-1',
    invoiceDate: today,
    lines: [line('çimento torba', 5, 100, 10)],
  })

  await login(page, user.email, user.password)

  // Ana ekran
  const receivable = page.getByRole('link', { name: 'Toplam alacak: cari bakiye listesi' })
  await expect(receivable).toContainText('1.200,00 ₺')
  const sales = page.getByRole('link', { name: 'Bu ay satış: fatura listesi' })
  await expect(sales).toContainText('1.000,00 ₺')
  await expect(sales).toContainText('KDV dahil 1.200,00 ₺ · KDV 200,00 ₺')
  await expect(page.getByRole('list', { name: 'Vadesi yaklaşanlar' })).toContainText('3 gün kaldı')
  await expect(page.getByRole('list', { name: 'Son faturalar' })).toContainText('P-1')
  await page.screenshot({ path: testInfo.outputPath('panel.png'), fullPage: true })

  // Karttan filtreli fatura raporu
  await sales.click()
  await expect(page).toHaveURL(/\/panel\/raporlar\/faturalar\?yon=satis/)
  await expect(page.getByRole('heading', { name: 'Fatura listesi' })).toBeVisible()
  await expect(page.getByText('S-1').first()).toBeVisible()
  await page.screenshot({ path: testInfo.outputPath('fatura-raporu.png'), fullPage: true })
  const [xlsx] = await Promise.all([
    page.waitForEvent('download'),
    page.getByRole('button', { name: "Excel'e aktar" }).click(),
  ])
  expect(xlsx.suggestedFilename()).toMatch(/^Fatura-Listesi-Satis-.+\.xlsx$/)
  expect(
    readFileSync(await xlsx.path())
      .subarray(0, 2)
      .toString(),
  ).toBe('PK')

  // Birim fiyat arama: büyük harfle yazılan "ÇİMENTO" küçük harfli kalemi de bulur
  await page.goto('/panel/birim-fiyat')
  await page.getByLabel('Ürün veya hizmet adı').fill('ÇİMENTO')
  const stats = page.getByRole('region', { name: 'Fiyat özeti' })
  await expect(stats).toContainText('2 kalem')
  await expect(stats).toContainText('100,00 ₺')
  await page.screenshot({ path: testInfo.outputPath('birim-fiyat.png'), fullPage: true })

  // Cari bakiye → ekstre
  await page.goto('/panel/raporlar/cari-bakiye')
  await page.getByText('Çağ Deniz Gıda Ltd. Şti.').first().click()
  await expect(page).toHaveURL(/\/panel\/raporlar\/ekstre\?cari=/)
  const summary = page.getByRole('region', { name: 'Ekstre özeti' })
  await expect(summary).toContainText('1.200,00 ₺ (B)')
  await page.screenshot({ path: testInfo.outputPath('ekstre.png'), fullPage: true })

  if (testInfo.project.name === 'masaustu') {
    // Tablet (md)
    await page.setViewportSize({ width: 900, height: 1100 })
    await page.goto('/panel/raporlar/faturalar')
    await expect(page.getByRole('table', { name: 'Fatura listesi' })).toBeVisible()
    await page.screenshot({ path: testInfo.outputPath('tablet-fatura-raporu.png'), fullPage: true })
    await page.goto('/panel')
    await expect(receivable).toContainText('1.200,00 ₺')
    await page.screenshot({ path: testInfo.outputPath('tablet-panel.png'), fullPage: true })
  }
})
