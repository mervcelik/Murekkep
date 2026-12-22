import { randomUUID } from 'node:crypto'
import { readFileSync } from 'node:fs'
import { expect, test } from '@playwright/test'
import { createReadyUser, login, uniqueSuffix } from './support.ts'

const shared = new URL('../../tests/shared/', import.meta.url)

/**
 * Faz 8: e-Fatura XML'i yükle → formda düzenle → kaydet → faturalar listesinde görünür (cari de açılır);
 * Excel ile cari aktarımı: hatalar → düzelt/sil → onayla.
 */
test("XML'den fatura: yükle, düzenle, kaydet", async ({ page, request }, testInfo) => {
  const user = await createReadyUser(request, 'XML E2E')
  const invoiceNo = `TDK${uniqueSuffix().toUpperCase()}`.slice(0, 16)
  // Örnek alış faturasında alıcı = bu şirket olacak şekilde vergi no, numara ve ETTN değiştirilir.
  const xml = readFileSync(new URL('einvoice/efatura-alis-coklu-kdv-iskonto.xml', shared), 'utf8')
    .replace(
      '<cbc:ID schemeID="VKN">1111111114</cbc:ID>',
      `<cbc:ID schemeID="VKN">${user.taxNumber}</cbc:ID>`,
    )
    .replace('TDK2026000000042', invoiceNo)
    .replace('7d4e2b1a-3c5f-4a6b-8e9d-0a1b2c3d4e5f', randomUUID())

  await login(page, user.email, user.password)
  await page.getByRole('link', { name: 'XML yükle' }).first().click()
  await expect(page).toHaveURL(/\/panel\/faturalar\/xml$/)
  await page.screenshot({ path: testInfo.outputPath('xml-bos.png'), fullPage: true })

  await page.getByLabel('Fatura XML dosyasını buraya bırakın').setInputFiles({
    name: `${invoiceNo}.xml`,
    mimeType: 'application/xml',
    buffer: Buffer.from(xml),
  })

  await expect(page.getByLabel('Fatura no')).toHaveValue(invoiceNo)
  await expect(page.getByRole('button', { name: 'Alış', pressed: true })).toBeVisible()
  const newCari = page.getByRole('group', { name: 'Yeni cari' })
  await expect(newCari.getByLabel(/Cari ünvanı/)).toHaveValue('TEDARİK YAPI MALZEMELERİ A.Ş.')
  await expect(page.getByText(/birimi \(NIU\) listede yok/)).toBeVisible()
  await expect(page.getByText('Hesaplanan: 1.612,88 ₺')).toBeVisible()
  await page.screenshot({ path: testInfo.outputPath('xml-form.png'), fullPage: true })

  // Düzenle: kalem açıklaması ve cari ünvanı.
  await page
    .locator('input[name="lines.0.description"]')
    .fill('Portland Çimento 50 kg (kontrol edildi)')
  await newCari.getByLabel(/Cari ünvanı/).fill('Tedarik Yapı Malzemeleri A.Ş.')
  await page.getByRole('button', { name: 'Faturayı kaydet' }).click()

  await expect(page).toHaveURL(/\/panel\/faturalar\/[0-9a-f-]{36}$/)
  await expect(page.getByText('Portland Çimento 50 kg (kontrol edildi)')).toBeVisible()
  await expect(page.getByText('Tedarik Yapı Malzemeleri A.Ş.').first()).toBeVisible()

  await page.goto('/panel/faturalar')
  await expect(page.getByText(invoiceNo).first()).toBeVisible()
  await expect(page.getByText('1.612,88 ₺').first()).toBeVisible()
})

test("Excel'den cari aktarımı: hataları düzelt ve kaydet", async ({ page, request }, testInfo) => {
  const user = await createReadyUser(request, 'Excel E2E')
  const mobile = testInfo.project.name === 'mobil'
  await login(page, user.email, user.password)

  await page.goto('/panel/cariler')
  await page.getByRole('link', { name: "Excel'den aktar" }).click()
  await expect(page).toHaveURL(/\/panel\/cariler\/excel$/)

  const [template] = await Promise.all([
    page.waitForEvent('download'),
    page.getByRole('button', { name: 'Şablonu indir' }).click(),
  ])
  expect(template.suggestedFilename()).toBe('Cari-Aktarim-Sablonu.xlsx')

  await page
    .getByLabel('Doldurduğunuz Excel dosyasını buraya bırakın')
    .setInputFiles(new URL('excel/cariler-ornek.xlsx', shared).pathname.replace(/^\/(\w:)/, '$1'))

  // 999 geçersiz; 1111111114 iki kez geçiyor.
  await expect(page.getByText('3 satırda hata var')).toBeVisible()
  const save = page.getByRole('button', { name: 'Onayla ve kaydet' })
  await expect(save).toBeDisabled()
  await page.screenshot({ path: testInfo.outputPath('excel-hatali.png'), fullPage: true })

  if (mobile) {
    const bora = page.getByRole('listitem').filter({ hasText: 'Bora Yapı A.Ş.' })
    await bora.getByRole('button', { name: 'Düzenle' }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByLabel(/Vergi No/).fill('2222222224')
    await dialog.getByRole('button', { name: 'Tamam' }).click()
    await page
      .getByRole('listitem')
      .filter({ hasText: 'Deniz Gıda (tekrar)' })
      .getByRole('button', { name: 'Sil' })
      .click()
  } else {
    const cell = page.getByRole('gridcell').filter({ hasText: /^999$/ })
    await cell.dblclick()
    await page.keyboard.press('ControlOrMeta+a')
    await page.keyboard.type('2222222224')
    await page.keyboard.press('Enter')
    await page.getByRole('button', { name: '6. satırı sil' }).click()
  }

  await expect(page.getByText('Hata yok')).toBeVisible()
  await page.screenshot({ path: testInfo.outputPath('excel-duzeltilmis.png'), fullPage: true })
  await save.click()
  await expect(page.getByText('3 cari eklendi.')).toBeVisible()

  await page.getByRole('link', { name: 'Carilere git' }).click()
  await expect(page.getByText('Bora Yapı A.Ş.').first()).toBeVisible()
  await expect(page.getByText('Ece Kırtasiye').first()).toBeVisible()
})
