import { expect, test, type Page } from '@playwright/test'
import { e2eAdmin, uniqueSuffix, uniqueVkn } from './support.ts'

async function login(page: Page, email: string, password: string) {
  await page.getByLabel('E-posta').fill(email)
  await page.getByLabel('Şifre', { exact: true }).fill(password)
  await page.getByRole('button', { name: 'Giriş yap' }).click()
}

async function logout(page: Page) {
  await page.getByRole('button', { name: 'Kullanıcı menüsü' }).click()
  await page.getByRole('menuitem', { name: 'Çıkış yap' }).click()
  await expect(page).toHaveURL(/\/giris$/)
}

test('admin şirket ve kullanıcı açar; kullanıcı girip şifresini değiştirir', async ({ page }) => {
  const suffix = uniqueSuffix()
  const companyTitle = `E2E Ticaret ${suffix}`
  const userEmail = `kullanici-${suffix}@ornek.test`
  const tempPassword = 'Gecici123'
  const newPassword = 'YeniSifre456'

  // Tanıtım → Giriş
  await page.goto('/')
  await page.getByRole('link', { name: 'Giriş yap' }).first().click()
  await expect(page).toHaveURL(/\/giris$/)

  // Admin girer → /admin
  await login(page, e2eAdmin.email, e2eAdmin.password)
  await expect(page).toHaveURL(/\/admin$/)
  await expect(page.getByRole('heading', { name: 'Şirketler' })).toBeVisible()

  // Şirket oluşturur → detay sayfası
  await page.getByRole('button', { name: 'Şirket ekle' }).click()
  const companyDialog = page.getByRole('dialog', { name: 'Şirket ekle' })
  await companyDialog.getByLabel('Ünvan').fill(companyTitle)
  await companyDialog.getByLabel('Vergi No / TCKN').fill(uniqueVkn())
  await companyDialog.getByRole('button', { name: 'Oluştur' }).click()
  await expect(page).toHaveURL(/\/admin\/sirketler\/[\w-]+$/)
  await expect(page.getByRole('heading', { name: companyTitle })).toBeVisible()

  // Kullanıcı ekler
  await page.getByRole('button', { name: 'Kullanıcı ekle' }).click()
  const userDialog = page.getByRole('dialog', { name: 'Kullanıcı ekle' })
  await userDialog.getByLabel('Ad soyad').fill('Ayşe Yılmaz')
  await userDialog.getByLabel('E-posta').fill(userEmail)
  await userDialog.getByLabel('Geçici şifre').fill(tempPassword)
  await userDialog.getByRole('button', { name: 'Ekle' }).click()
  await expect(userDialog).toBeHidden()
  await expect(page.getByText(userEmail).first()).toBeVisible()

  // Çıkar
  await logout(page)

  // Kullanıcı geçici şifreyle girer → şifre değiştirmeye zorlanır (K-051)
  await login(page, userEmail, tempPassword)
  await expect(page).toHaveURL(/\/sifre-degistir$/)
  await page.goto('/panel')
  await expect(page).toHaveURL(/\/sifre-degistir$/)

  await page.getByLabel('Geçici şifre').fill(tempPassword)
  await page.getByLabel('Yeni şifre', { exact: true }).fill(newPassword)
  await page.getByLabel('Yeni şifre (tekrar)').fill(newPassword)
  await page.getByRole('button', { name: 'Şifreyi değiştir' }).click()

  // /panel açılır
  await expect(page).toHaveURL(/\/panel$/)
  await expect(page.getByRole('heading', { name: 'Ana ekran' })).toBeVisible()
  await expect(page.getByText(companyTitle).first()).toBeVisible()

  // Sayfa yenilense de oturum (httpOnly cookie ile) korunur
  await page.reload()
  await expect(page.getByRole('heading', { name: 'Ana ekran' })).toBeVisible()

  // Çıkıp yeni şifreyle tekrar girebilir
  await logout(page)
  await login(page, userEmail, newPassword)
  await expect(page).toHaveURL(/\/panel$/)
})

test('oturum yokken korunan sayfa girişe yönlenir', async ({ page }) => {
  await page.goto('/admin')
  await expect(page).toHaveURL(/\/giris$/)
  await expect(page.getByRole('heading', { name: 'Giriş yap' })).toBeVisible()
})

test('hatalı şifrede uyarı gösterilir', async ({ page }) => {
  await page.goto('/giris')
  await login(page, e2eAdmin.email, 'YanlisSifre1')
  await expect(page.getByRole('alert')).toBeVisible()
  await expect(page).toHaveURL(/\/giris$/)
})

test('"Beni hatırla": işaretsiz giriş oturum çerezi, işaretli giriş 14 günlük cookie (K-063)', async ({
  page,
}, testInfo) => {
  const refreshCookie = async () =>
    (await page.context().cookies()).find((c) => c.name === 'murekkep_rt')

  await page.goto('/giris')
  await expect(page.getByRole('checkbox', { name: /Beni hatırla/ })).not.toBeChecked()
  await page.screenshot({ path: testInfo.outputPath('giris.png'), fullPage: true })
  await login(page, e2eAdmin.email, e2eAdmin.password)
  await expect(page).toHaveURL(/\/admin$/)
  expect((await refreshCookie())?.expires).toBe(-1) // tarayıcı kapanınca silinir
  await logout(page)

  await page.getByRole('checkbox', { name: /Beni hatırla/ }).check()
  await login(page, e2eAdmin.email, e2eAdmin.password)
  await expect(page).toHaveURL(/\/admin$/)
  const days = (((await refreshCookie())?.expires ?? 0) * 1000 - Date.now()) / 86_400_000
  expect(days).toBeGreaterThan(13.9)
  expect(days).toBeLessThan(14.1)
})
