import { expect, test } from '@playwright/test'
import { createReadyUser, login, mobileHeaders } from './support.ts'

/**
 * Faz 4 kabul: bir cari için hareket türleri girilir, bakiye elle hesaplananla aynı çıkar.
 * Satış 1.000 + tahsilat 400 + alınan çek 300 → 300 (B); sonra borç dekontu 50 → 350 (B).
 */
test('tahsilat, çek ve dekont girilir; yürüyen bakiye ve cari bakiyesi doğru', async ({
  page,
  request,
}, testInfo) => {
  const user = await createReadyUser(request, 'Hareket E2E')
  const auth = { ...mobileHeaders, Authorization: `Bearer ${user.accessToken}` }
  const cariResponse = await request.post('/api/v1/cariler', {
    headers: auth,
    data: { title: 'Deniz Gıda Ltd.', taxNumber: '1111111114' },
  })
  expect(cariResponse.ok()).toBeTruthy()
  const cari = (await cariResponse.json()) as { id: string }
  const invoice = await request.post('/api/v1/invoices', {
    headers: auth,
    data: {
      cariId: cari.id,
      direction: 'Sales',
      kind: 'Normal',
      invoiceNo: 'SAT2026000000001',
      invoiceDate: '2026-12-01',
      lines: [
        {
          description: 'Mal',
          quantity: 1,
          unitCode: 'C62',
          unitPrice: 1000,
          discountType: 'None',
          discountValue: 0,
          vatRate: 0,
        },
      ],
    },
  })
  expect(invoice.ok()).toBeTruthy()

  await login(page, user.email, user.password)
  await page.goto(`/panel/cariler/${cari.id}`)
  await expect(page.getByLabel('Cari bakiyesi')).toContainText('1.000,00 ₺ (B)')
  await page.getByRole('tab', { name: 'Hareketler' }).click()

  // Tahsilat: cari sabit, ödeme şekli banka
  await page.getByRole('button', { name: 'Tahsilat al' }).click()
  const collection = page.getByRole('dialog', { name: 'Tahsilat al' })
  await collection.getByLabel(/Tutar/).fill('400')
  await collection.getByLabel(/Ödeme şekli/).selectOption('BankTransfer')
  await collection.getByLabel('Belge no').fill('DK-1')
  await collection.getByRole('button', { name: 'Kaydet' }).click()
  await expect(collection).toBeHidden()
  await expect(page.getByLabel('Cari bakiyesi')).toContainText('600,00 ₺ (B)')

  // Alınan çek: türe özel alanlar
  await page.getByRole('button', { name: 'Çek / senet / dekont' }).click()
  const cheque = page.getByRole('dialog', { name: 'Hareket ekle' })
  await expect(cheque.getByLabel(/Hareket türü/)).toHaveValue('ReceivedCheque')
  await cheque.getByLabel(/Tutar/).fill('300')
  await cheque.getByRole('button', { name: 'Kaydet' }).click()
  await expect(cheque.getByText('Çek numarası boş olamaz.')).toBeVisible()
  await cheque.getByLabel(/Çek no/).fill('CEK-001')
  await cheque.getByLabel(/Banka/).fill('Ziraat Bankası')
  await cheque.getByLabel('Keşideci').fill('Ali Veli')
  await cheque.getByLabel(/Vade tarihi/).fill('2027-02-28')
  await page.screenshot({ path: testInfo.outputPath('cek-formu.png'), fullPage: true })
  await cheque.getByRole('button', { name: 'Kaydet' }).click()
  await expect(cheque).toBeHidden()
  await expect(page.getByLabel('Cari bakiyesi')).toContainText('300,00 ₺ (B)')

  // Borç dekontu
  await page.getByRole('button', { name: 'Çek / senet / dekont' }).click()
  const note = page.getByRole('dialog', { name: 'Hareket ekle' })
  await note.getByLabel(/Hareket türü/).selectOption('DebitNote')
  await expect(note.getByLabel(/Çek no/)).toHaveCount(0)
  await note.getByLabel(/Tutar/).fill('50')
  await note.getByLabel('Açıklama').fill('Vade farkı')
  await note.getByRole('button', { name: 'Kaydet' }).click()
  await expect(note).toBeHidden()
  await expect(page.getByLabel('Cari bakiyesi')).toContainText('350,00 ₺ (B)')

  const mobile = testInfo.project.name === 'mobil'
  const movements = page.getByRole(mobile ? 'list' : 'table', { name: 'Cari hareketleri' })
  if (mobile) {
    await expect(movements.getByText('Bakiye 350,00 ₺ (B)')).toBeVisible()
    await expect(movements.getByText('Bakiye 1.000,00 ₺ (B)')).toBeVisible()
  } else {
    // En yeni üstte; her satırın bakiyesi kronolojik
    const balances = movements.locator('tbody tr td:last-child')
    await expect(balances).toHaveText([
      '350,00 ₺ (B)',
      '300,00 ₺ (B)',
      '600,00 ₺ (B)',
      '1.000,00 ₺ (B)',
    ])
    await expect(movements.getByRole('row', { name: /CEK-001/ })).toContainText('Alınan çek')
  }
  await page.screenshot({ path: testInfo.outputPath('hareketler.png'), fullPage: true })

  // Düzenle: tahsilat 400 → 500, bakiye 250 (B); sonra sil → 750 (B)
  await movements.getByText('Tahsilat · Banka dekontu (Havale/EFT)').click()
  const edit = page.getByRole('dialog', { name: 'Tahsilat — düzenle' })
  await expect(edit.getByLabel(/Tutar/)).toHaveValue('400')
  await edit.getByLabel(/Tutar/).fill('500')
  await edit.getByRole('button', { name: 'Kaydet' }).click()
  await expect(edit).toBeHidden()
  await expect(page.getByLabel('Cari bakiyesi')).toContainText('250,00 ₺ (B)')

  await movements.getByText('Tahsilat · Banka dekontu (Havale/EFT)').click()
  await page
    .getByRole('dialog', { name: 'Tahsilat — düzenle' })
    .getByRole('button', { name: 'Sil' })
    .click()
  await page
    .getByRole('dialog', { name: 'Hareket silinsin mi?' })
    .getByRole('button', { name: 'Sil' })
    .click()
  await expect(page.getByLabel('Cari bakiyesi')).toContainText('750,00 ₺ (B)')

  // Fatura hareketi düzenleme penceresi açmaz, faturaya gider
  await movements.getByRole('link', { name: 'SAT2026000000001' }).click()
  await expect(page.getByRole('heading', { name: 'Fatura SAT2026000000001' })).toBeVisible()
})

test('ana ekrandaki "Ödeme" kısayolu cari seçtirerek ödeme kaydeder', async ({ page, request }) => {
  const user = await createReadyUser(request, 'Odeme E2E')
  const cari = await request.post('/api/v1/cariler', {
    headers: { ...mobileHeaders, Authorization: `Bearer ${user.accessToken}` },
    data: { title: 'Ege Tedarik A.Ş.', taxNumber: '2222222224' },
  })
  expect(cari.ok()).toBeTruthy()
  const { id } = (await cari.json()) as { id: string }

  await login(page, user.email, user.password)
  await page.getByRole('button', { name: 'Ödeme' }).click()
  const dialog = page.getByRole('dialog', { name: 'Ödeme yap' })
  await dialog.getByRole('button', { name: 'Kaydet' }).click()
  await expect(dialog.getByText('Cari seçin.')).toBeVisible()
  await dialog.getByLabel('Cari', { exact: true }).fill('Ege')
  await page.getByRole('option', { name: /Ege Tedarik/ }).click()
  await dialog.getByLabel(/Tutar/).fill('125,50')
  await dialog.getByRole('button', { name: 'Kaydet' }).click()
  await expect(dialog).toBeHidden()
  await expect(page.getByText('Hareket kaydedildi.')).toBeVisible()

  await page.goto(`/panel/cariler/${id}`)
  await expect(page.getByLabel('Cari bakiyesi')).toContainText('125,50 ₺ (B)')
})
