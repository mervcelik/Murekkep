/// <reference lib="dom" />
import { expect, test } from '@playwright/test'

test.describe('tanıtım sayfası 375 px', () => {
  test.use({ viewport: { width: 375, height: 812 } })

  test('yatay taşma olmadan tüm bölümler görünür', async ({ page }) => {
    const apiCalls: string[] = []
    page.on('request', (r) => {
      if (new URL(r.url()).pathname.startsWith('/api/')) apiCalls.push(r.url())
    })

    await page.goto('/')

    await expect(
      page.getByRole('heading', { name: 'İşinizin hesabı her zaman elinizde' }),
    ).toBeVisible()
    await expect(page.getByRole('link', { name: 'Giriş yap' }).first()).toBeVisible()
    await page
      .getByRole('heading', { name: 'Hesap açtırmak ister misiniz?' })
      .scrollIntoViewIfNeeded()
    await expect(page.locator('a[href^="mailto:"]')).toBeVisible()
    await expect(page.locator('a[href^="tel:"]')).toBeVisible()

    const overflow = await page.evaluate(
      () => document.documentElement.scrollWidth - document.documentElement.clientWidth,
    )
    expect(overflow).toBeLessThanOrEqual(0)
    expect(apiCalls).toEqual([])
  })
})
