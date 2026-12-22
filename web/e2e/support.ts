import { expect, type APIRequestContext, type Page } from '@playwright/test'

/** E2E'de API'nin oluşturduğu SystemAdmin (playwright.config.ts ortam değişkenleriyle verir). */
export const e2eAdmin = { email: 'admin@murekkep.e2e', password: 'E2eAdmin123' }

/** Her çalıştırmada benzersiz, kontrol hanesi geçerli 10 haneli VKN üretir. */
export function uniqueVkn(): string {
  const first9 = String(Date.now() * 1000 + Math.floor(Math.random() * 1000)).slice(-9)
  let sum = 0
  for (let i = 0; i < 9; i++) {
    const tmp = (Number(first9[i]) + 9 - i) % 10
    if (tmp === 0) continue
    const weighted = (tmp * 2 ** (9 - i)) % 9
    sum += weighted === 0 ? 9 : weighted
  }
  return `${first9}${(10 - (sum % 10)) % 10}`
}

export const uniqueSuffix = () =>
  `${Date.now().toString(36)}${Math.random().toString(36).slice(2, 6)}`

export const mobileHeaders = { 'X-Client-Type': 'mobile' }

/** API üzerinden şirket + kullanıcı açar ve geçici şifreyi değiştirir; giriş bilgilerini döner. */
export async function createReadyUser(request: APIRequestContext, label = 'E2E') {
  const suffix = uniqueSuffix()
  const login = await request.post('/api/v1/auth/login', { headers: mobileHeaders, data: e2eAdmin })
  const admin = (await login.json()) as { accessToken: string }
  const auth = { ...mobileHeaders, Authorization: `Bearer ${admin.accessToken}` }

  const taxNumber = uniqueVkn()
  const company = await request.post('/api/v1/admin/companies', {
    headers: auth,
    data: { title: `${label} ${suffix}`, taxNumber },
  })
  const { id } = (await company.json()) as { id: string }
  const email = `cari-${suffix}@ornek.test`
  const created = await request.post(`/api/v1/admin/companies/${id}/users`, {
    headers: auth,
    data: { fullName: 'Cari Kullanıcı', email, temporaryPassword: 'Gecici123' },
  })
  const { id: userId } = (await created.json()) as { id: string }
  const first = (await (
    await request.post('/api/v1/auth/login', {
      headers: mobileHeaders,
      data: { email, password: 'Gecici123' },
    })
  ).json()) as { accessToken: string }
  await request.post('/api/v1/auth/change-password', {
    headers: { ...mobileHeaders, Authorization: `Bearer ${first.accessToken}` },
    data: { currentPassword: 'Gecici123', newPassword: 'YeniSifre456' },
  })
  const session = (await (
    await request.post('/api/v1/auth/login', {
      headers: mobileHeaders,
      data: { email, password: 'YeniSifre456' },
    })
  ).json()) as { accessToken: string }
  return {
    email,
    password: 'YeniSifre456',
    accessToken: session.accessToken,
    taxNumber,
    userId,
    /** Admin isteği başlıkları (ör. kullanıcıyı pasifleştirmek için). */
    adminHeaders: auth,
  }
}

export async function login(page: Page, email: string, password: string) {
  await page.goto('/giris')
  await page.getByLabel('E-posta').fill(email)
  await page.getByLabel('Şifre', { exact: true }).fill(password)
  await page.getByRole('button', { name: 'Giriş yap' }).click()
  await expect(page).toHaveURL(/\/panel$/)
}
