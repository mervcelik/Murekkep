import { expect, test } from '@playwright/test'
import { createReadyUser, login } from './support.ts'

test('cari ekle → listede bul → düzenle → pasifleştir', async ({ page, request }) => {
  const user = await createReadyUser(request)
  await login(page, user.email, user.password)

  // Ana ekrandaki hızlı işlemden ekleme formu açılır
  await page.getByRole('link', { name: 'Cari ekle' }).click()
  const dialog = page.getByRole('dialog', { name: 'Cari ekle' })
  await dialog.getByLabel('Ünvan').fill('Işık İnşaat Ltd. Şti.')
  await dialog.getByLabel('Vergi No / TCKN').fill('1234567890')
  await dialog.getByLabel('İl', { exact: true }).fill('İzmir')
  await dialog.getByRole('button', { name: 'Kaydet' }).click()

  await expect(page.getByRole('heading', { name: 'Işık İnşaat Ltd. Şti.' })).toBeVisible()

  // Aynı vergi no ile ikinci cari engellenir (K-055)
  await page.goto('/panel/cariler?yeni=1')
  const second = page.getByRole('dialog', { name: 'Cari ekle' })
  await second.getByLabel('Ünvan').fill('Kopya Cari')
  await second.getByLabel('Vergi No / TCKN').fill('1234567890')
  await second.getByRole('button', { name: 'Kaydet' }).click()
  await expect(second.getByText('Bu vergi numarasıyla kayıtlı bir cari zaten var.')).toBeVisible()
  await second.getByRole('button', { name: 'Vazgeç' }).click()

  // Türkçe büyük/küçük harf duyarsız arama
  await page.getByRole('textbox', { name: 'Ara' }).fill('IŞIK İNŞAAT')
  await page.getByText('Işık İnşaat Ltd. Şti.').first().click()

  // Düzenle
  await page.getByRole('button', { name: 'Düzenle' }).click()
  const edit = page.getByRole('dialog', { name: 'Cariyi düzenle' })
  await edit.getByLabel('Yetkili kişi').fill('Mehmet Kaya')
  await edit.getByRole('button', { name: 'Kaydet' }).click()
  await expect(page.getByRole('cell', { name: 'Mehmet Kaya' })).toBeVisible()

  // Pasifleştir → aktif listede görünmez
  await page.getByRole('button', { name: 'Pasifleştir' }).click()
  await page.getByRole('dialog').getByRole('button', { name: 'Pasifleştir' }).click()
  await expect(page.getByRole('button', { name: 'Aktifleştir' })).toBeVisible()
  await page.getByRole('link', { name: 'Cariler' }).first().click()
  await expect(page.getByText('Henüz cari eklenmedi.')).toBeVisible()
})
