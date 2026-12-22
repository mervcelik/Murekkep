import { expect, test } from '@playwright/test'
import { createReadyUser, login, mobileHeaders } from './support.ts'

/** Basit ama imzası geçerli PDF içeriği (sunucu %PDF- imzasını kontrol eder). */
const pdf = Buffer.from(
  '%PDF-1.4\n1 0 obj << /Type /Catalog >> endobj\ntrailer << /Root 1 0 R >>\n%%EOF\n',
)

test('satış ve alış faturası girilir, carinin hareketlerinde doğru yönde görünür', async ({
  page,
  request,
}, testInfo) => {
  const user = await createReadyUser(request, 'Fatura E2E')
  const cari = await request.post('/api/v1/cariler', {
    headers: { ...mobileHeaders, Authorization: `Bearer ${user.accessToken}` },
    data: { title: 'Deniz Gıda Ltd.', taxNumber: '1111111114' },
  })
  expect(cari.ok()).toBeTruthy()
  await login(page, user.email, user.password)

  // Satış faturası: ana ekrandaki hızlı işlemden
  await page.getByRole('link', { name: 'Fatura ekle' }).click()
  await expect(page.getByRole('heading', { name: 'Yeni satış faturası' })).toBeVisible()
  await page.getByLabel('Cari', { exact: true }).fill('Deniz')
  await page.getByRole('option', { name: /Deniz Gıda/ }).click()
  await page.getByLabel('Fatura no').fill('ABC2026000000001')

  await page.getByLabel('1. kalem açıklama').fill('Kaşar peyniri')
  await page.getByLabel('1. kalem miktar').fill('3')
  await page.getByLabel('1. kalem birim', { exact: true }).selectOption('KGM')
  await page.getByLabel('1. kalem birim fiyat').fill('33,335')
  await page.getByLabel('1. kalem birim fiyat').press('Enter') // klavyeyle yeni kalem
  await expect(page.getByLabel('2. kalem açıklama')).toBeFocused()
  await page.getByLabel('2. kalem açıklama').fill('Nakliye')
  await page.getByLabel('2. kalem birim fiyat').fill('100')
  await page.getByLabel('2. kalem iskonto türü').selectOption('Rate')
  await page.getByLabel('2. kalem iskonto', { exact: true }).fill('10')
  await page.getByLabel('2. kalem kdv oranı').selectOption('10')

  const totals = page.getByTestId('invoice-totals')
  await expect(totals.getByLabel('Genel toplam')).toHaveText('219,01 ₺')
  await page.screenshot({ path: testInfo.outputPath('fatura-formu.png'), fullPage: true })
  await page.getByRole('button', { name: 'Kaydet' }).click()

  // Detay: sunucunun hesapladığı toplamlar
  await expect(page.getByRole('heading', { name: 'Fatura ABC2026000000001' })).toBeVisible()
  await expect(page.getByText('Cari hesaba borç olarak işlendi')).toBeVisible()
  await expect(page.getByLabel('Genel toplam')).toHaveText('219,01 ₺')

  // Not ekle: toplam değişmez
  await page.getByLabel('Not ekle').fill('Ödeme 15 gün içinde.')
  await page.getByRole('button', { name: 'Ekle', exact: true }).click()
  await expect(page.getByText('Ödeme 15 gün içinde.')).toBeVisible()
  await expect(page.getByLabel('Genel toplam')).toHaveText('219,01 ₺')

  // Resmi PDF yükle
  await page.getByTestId('official-pdf-input').setInputFiles({
    name: 'ABC2026000000001.pdf',
    mimeType: 'application/pdf',
    buffer: pdf,
  })
  await expect(page.getByText('ABC2026000000001.pdf')).toBeVisible()
  await expect(page.getByRole('button', { name: 'Görüntüle' })).toBeVisible()
  await page.screenshot({ path: testInfo.outputPath('fatura-detay.png'), fullPage: true })

  // Carinin hareketleri: satış → Borç
  await page.getByRole('link', { name: 'Deniz Gıda Ltd.' }).click()
  await page.getByRole('tab', { name: 'Hareketler' }).click()
  const movements = page.getByRole(testInfo.project.name === 'mobil' ? 'list' : 'table', {
    name: 'Cari hareketleri',
  })
  await expect(movements.getByText('Satış faturası')).toBeVisible()
  await expect(movements.getByText(/219,01 ₺/).first()).toBeVisible()

  // Alış faturası: cari detayından, cari önceden seçili
  await page.getByRole('link', { name: 'Alış faturası' }).click()
  await expect(page.getByRole('heading', { name: 'Yeni alış faturası' })).toBeVisible()
  await expect(page.getByLabel('Cari', { exact: true })).toHaveValue('Deniz Gıda Ltd.')
  await page.getByLabel('Fatura no').fill('TED-0001')
  await page.getByLabel('1. kalem açıklama').fill('Ambalaj')
  await page.getByLabel('1. kalem birim fiyat').fill('50')
  await page.getByRole('button', { name: 'Kaydet' }).click()
  await expect(page.getByText('Cari hesaba alacak olarak işlendi')).toBeVisible()

  await page.getByRole('link', { name: 'Deniz Gıda Ltd.' }).click()
  await page.getByRole('tab', { name: 'Hareketler' }).click()
  await expect(movements.getByText('Alış faturası')).toBeVisible()
  if (testInfo.project.name === 'mobil') {
    await expect(movements.getByText('60,00 ₺ (A)', { exact: true })).toBeVisible()
    await expect(movements.getByText('219,01 ₺ (B)', { exact: true })).toBeVisible()
    await expect(movements.getByText('Bakiye 159,01 ₺ (B)')).toBeVisible()
  } else {
    const purchaseRow = movements.getByRole('row', { name: /TED-0001/ })
    await expect(purchaseRow.getByRole('cell').nth(6)).toHaveText('60,00 ₺') // Alacak sütunu
    const salesRow = movements.getByRole('row', { name: /ABC2026000000001/ })
    await expect(salesRow.getByRole('cell').nth(5)).toHaveText('219,01 ₺') // Borç sütunu
    await expect(salesRow.getByRole('cell').nth(7)).toHaveText('219,01 ₺ (B)') // yürüyen bakiye
    await expect(purchaseRow.getByRole('cell').nth(7)).toHaveText('159,01 ₺ (B)')
  }
  await page.screenshot({ path: testInfo.outputPath('cari-hareketler.png'), fullPage: true })

  // Liste: resmi PDF göstergesi
  await page.goto('/panel/faturalar')
  await expect(page.getByLabel('Resmi PDF var')).toHaveCount(1)
  await expect(page.getByLabel('Resmi PDF yok')).toHaveCount(1)
})
