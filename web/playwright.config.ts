import { tmpdir } from 'node:os'
import { join } from 'node:path'
import { existsSync } from 'node:fs'
import { defineConfig, devices } from '@playwright/test'
import { e2eAdmin } from './e2e/support.ts'

/**
 * E2E testleri üretim derlemesi (vite preview) + gerçek API + ayrı test veritabanı üzerinde çalışır.
 *
 * Yerelde: `docker compose up -d mssql` yeterli; bağlantı bilgisi kök dizindeki `.env`'den okunur ve
 * veritabanı adı `Murekkep_E2E` olarak değiştirilir (geliştirme verisine dokunulmaz).
 * CI'da: `E2E_CONNECTION_STRING` ortam değişkeni verilir.
 */
if (existsSync('../.env')) process.loadEnvFile('../.env')

const webPort = 4173
const apiPort = 5081
const baseURL = `http://localhost:${webPort}`
const apiURL = `http://localhost:${apiPort}`

const connectionString =
  process.env.E2E_CONNECTION_STRING ??
  process.env.ConnectionStrings__Default?.replace(/Database=[^;]+/i, 'Database=Murekkep_E2E')
if (!connectionString) {
  throw new Error(
    'E2E için veritabanı bağlantısı yok: E2E_CONNECTION_STRING ya da ../.env içinde ConnectionStrings__Default tanımlayın.',
  )
}

const apiProject = '../src/Murekkep/Murekkep.WebAPI'
const persistenceProject = '../src/Murekkep/Murekkep.Persistence'

export default defineConfig({
  testDir: './e2e',
  fullyParallel: true,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 1 : 0,
  reporter: process.env.CI ? [['github'], ['html', { open: 'never' }]] : 'list',
  // API her koşuda soğuk başlar; ilk Excel/PDF isteği yük altında 5 sn varsayılanını aşabiliyor.
  expect: { timeout: 10_000 },
  use: {
    baseURL,
    locale: 'tr-TR',
    timezoneId: 'Europe/Istanbul',
    trace: 'retain-on-failure',
  },
  projects: [
    { name: 'masaustu', use: { ...devices['Desktop Chrome'] } },
    { name: 'mobil', use: { ...devices['Pixel 7'] } },
  ],
  webServer: [
    {
      // Önce migration'lar test veritabanına uygulanır, sonra API açılır.
      command:
        `dotnet ef database update -p ${persistenceProject} -s ${apiProject} --connection "${connectionString}"` +
        ` && dotnet run --project ${apiProject} --no-launch-profile`,
      url: `${apiURL}/health`,
      reuseExistingServer: !process.env.CI,
      timeout: 300_000,
      stdout: 'ignore',
      stderr: 'pipe',
      env: {
        ASPNETCORE_ENVIRONMENT: 'Development',
        ASPNETCORE_URLS: apiURL,
        ConnectionStrings__Default: connectionString,
        TokenOptions__SecurityKey:
          process.env.TokenOptions__SecurityKey ?? 'e2e-icin-en-az-32-karakterlik-gizli-anahtar',
        SystemAdmin__Email: e2eAdmin.email,
        SystemAdmin__Password: e2eAdmin.password,
        SystemAdmin__FullName: 'E2E Yönetici',
        // Testler aynı e-postayla art arda giriş yapar; hız sınırı burada engel olmasın.
        RateLimiting__Auth__PerIpPermitLimit: '10000',
        RateLimiting__Auth__PerEmailPermitLimit: '10000',
        App__WebBaseUrl: baseURL,
        // E2E dosyaları (ekstre ZIP'i, logo) geliştirme deposuna karışmasın.
        FileStorage__RootPath: join(tmpdir(), 'murekkep-e2e-storage'),
        Licenses__MediatR: process.env.Licenses__MediatR ?? '',
        Licenses__AutoMapper: process.env.Licenses__AutoMapper ?? '',
      },
    },
    {
      // vite preview, /api isteklerini (server.proxy ayarıyla) test API'sine yönlendirir.
      command: `npm run build && npx vite preview --port ${webPort} --strictPort`,
      url: baseURL,
      reuseExistingServer: !process.env.CI,
      timeout: 180_000,
      env: { VITE_API_PROXY_TARGET: apiURL },
    },
  ],
})
