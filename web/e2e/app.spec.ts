import { expect, test } from '@playwright/test'

test('uygulama açılıyor: tanıtım sayfası logo, slogan ve giriş butonuyla görünür', async ({
  page,
}) => {
  await page.goto('/')

  await expect(page).toHaveTitle('Mürekkep — Ön Muhasebe')
  await expect(page.getByRole('img', { name: 'Mürekkep' }).first()).toBeVisible()
  await expect(
    page.getByRole('heading', { name: 'İşinizin hesabı her zaman elinizde' }),
  ).toBeVisible()

  await page.getByRole('link', { name: 'Giriş yap' }).first().click()
  await expect(page).toHaveURL(/\/giris$/)
})

test('bilinmeyen adres "Sayfa bulunamadı" gösterir', async ({ page }) => {
  await page.goto('/olmayan-sayfa')
  await expect(page.getByRole('heading', { name: 'Sayfa bulunamadı' })).toBeVisible()
})
