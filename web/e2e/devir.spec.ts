import { expect, test } from '@playwright/test'
import { createReadyUser, login, mobileHeaders } from './support.ts'

const thisYear = Number(
  new Intl.DateTimeFormat('en-CA', { timeZone: 'Europe/Istanbul', year: 'numeric' }).format(
    new Date(),
  ),
)
const lastYear = thisYear - 1

/**
 * Faz 5: önceki yılda hareketi olan şirkette ana ekran devir hatırlatması gösterir (K-037); devir yapılınca kaybolur.
 * Devirden sonra önceki yıla kayıt girilirse "güncel değil" uyarısı çıkar, "Yeniden hesapla" düzeltir (K-065).
 */
test('devir hatırlatması → devir yap → eski yıla kayıt → yeniden hesapla', async ({
  page,
  request,
}, testInfo) => {
  const user = await createReadyUser(request, 'Devir E2E')
  const auth = { ...mobileHeaders, Authorization: `Bearer ${user.accessToken}` }
  const cari = await request.post('/api/v1/cariler', {
    headers: auth,
    data: { title: 'Deniz Gıda Ltd.', taxNumber: '1111111114' },
  })
  expect(cari.ok()).toBeTruthy()
  const { id: cariId } = (await cari.json()) as { id: string }
  const addTx = async (amount: number, date: string) => {
    const r = await request.post('/api/v1/transactions', {
      headers: auth,
      data: { cariId, type: 'DebitNote', date, amount },
    })
    expect(r.ok()).toBeTruthy()
  }
  await addTx(1000, `${lastYear}-06-01`)

  await login(page, user.email, user.password)
  await expect(page.getByText(`${thisYear} devri henüz yapılmadı`, { exact: false })).toBeVisible()
  await page.screenshot({ path: testInfo.outputPath('hatirlatma.png'), fullPage: true })
  await page.getByRole('link', { name: 'Devir yap' }).click()

  await expect(page.getByRole('heading', { name: 'Dönem sonu devir' })).toBeVisible()
  await expect(page.getByLabel('Devir yılı')).toHaveValue(String(thisYear))
  await page.getByRole('button', { name: 'Devir yap' }).click()
  await page.getByRole('dialog').getByRole('button', { name: 'Devir yap' }).click()
  await expect(page.getByText(/Devir tamamlandı: 1 yeni/)).toBeVisible()
  await expect(page.getByText(`${thisYear} devri yapıldı`)).toBeVisible()
  const list = page.getByRole(testInfo.project.name === 'mobil' ? 'list' : 'table', {
    name: 'Devirler',
  })
  await expect(list.getByText('1.000,00 ₺ (B)')).toBeVisible()

  // Ana ekranda hatırlatma kalmadı.
  await page.goto('/panel')
  await expect(page.getByRole('heading', { name: 'Ana ekran' })).toBeVisible()
  await expect(page.getByText(/devri henüz yapılmadı/)).toHaveCount(0)

  // Eski yıla kayıt: devir güncel değil.
  await addTx(500, `${lastYear}-12-31`)
  await page.reload()
  await expect(page.getByText(`${thisYear} devri güncel değil`, { exact: false })).toBeVisible()
  await page.getByRole('link', { name: 'Yeniden hesapla' }).click()
  await expect(page.getByText(`${thisYear} devri güncel değil`, { exact: false })).toBeVisible()
  await expect(list.getByText('Güncel değil')).toBeVisible()
  await page.screenshot({ path: testInfo.outputPath('guncel-degil.png'), fullPage: true })
  await page.getByRole('alert').getByRole('button', { name: 'Yeniden hesapla' }).click()
  await page.getByRole('dialog').getByRole('button', { name: 'Yeniden hesapla' }).click()
  await expect(list.getByText('1.500,00 ₺ (B)')).toBeVisible()
  await expect(page.getByText(`${thisYear} devri güncel değil`, { exact: false })).toHaveCount(0)
  await page.screenshot({ path: testInfo.outputPath('devir.png'), fullPage: true })
})
