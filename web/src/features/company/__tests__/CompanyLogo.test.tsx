import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { server } from '@/test/msw/server'
import { renderWithProviders } from '@/test/render'
import { CompanyLogoCard } from '../components/CompanyLogoCard'

beforeEach(() => {
  URL.createObjectURL = vi.fn(() => 'blob:logo')
  URL.revokeObjectURL = vi.fn()
})

const company = {
  id: 'co1',
  title: 'Örnek',
  taxNumber: '1234567890',
  isActive: true,
  hasLogo: true,
}

describe('Şirket logosu (K-068)', () => {
  it('logo yoksa yükle düğmesi; PNG yükler', async () => {
    let contentType: string | null = null
    server.use(
      http.put('/api/v1/company/logo', ({ request }) => {
        contentType = request.headers.get('Content-Type')
        return HttpResponse.json(company)
      }),
    )
    const onMessage = vi.fn()
    renderWithProviders(<CompanyLogoCard hasLogo={false} onMessage={onMessage} />)
    expect(screen.getByText('Logo yok')).toBeInTheDocument()

    const file = new File([new Uint8Array([0x89, 0x50, 0x4e, 0x47])], 'logo.png', {
      type: 'image/png',
    })
    await userEvent.upload(screen.getByLabelText('Logo dosyası'), file)
    await waitFor(() => expect(onMessage).toHaveBeenCalledWith('Logo kaydedildi.'))
    expect(contentType).toMatch(/^multipart\/form-data/)
  })

  it('PNG/JPG olmayan ve 1 MB üstü dosya gönderilmeden reddedilir', async () => {
    let requests = 0
    server.use(
      http.put('/api/v1/company/logo', () => {
        requests++
        return HttpResponse.json(company)
      }),
    )
    renderWithProviders(<CompanyLogoCard hasLogo={false} onMessage={() => {}} />)
    const input = screen.getByLabelText('Logo dosyası')

    await userEvent.upload(input, new File(['x'], 'logo.gif', { type: 'image/gif' }), {
      applyAccept: false,
    })
    expect(await screen.findByText('Logo PNG veya JPG olmalı.')).toBeInTheDocument()

    await userEvent.upload(
      input,
      new File([new Uint8Array(1024 * 1024 + 1)], 'buyuk.png', { type: 'image/png' }),
    )
    expect(await screen.findByText("Logo 1 MB'tan büyük olamaz.")).toBeInTheDocument()
    expect(requests).toBe(0)
  })

  it('logo varsa önizler ve onayla kaldırır', async () => {
    let deleted = false
    server.use(
      http.get(
        '/api/v1/company/logo',
        () =>
          new HttpResponse(new TextEncoder().encode('png'), {
            headers: { 'Content-Type': 'image/png' },
          }),
      ),
      http.delete('/api/v1/company/logo', () => {
        deleted = true
        return new HttpResponse(null, { status: 204 })
      }),
    )
    const onMessage = vi.fn()
    renderWithProviders(<CompanyLogoCard hasLogo onMessage={onMessage} />)
    expect(await screen.findByRole('img', { name: 'Şirket logosu' })).toHaveAttribute(
      'src',
      'blob:logo',
    )

    await userEvent.click(screen.getByRole('button', { name: 'Kaldır' }))
    await userEvent.click(await screen.findByRole('button', { name: 'Kaldır' }))
    await waitFor(() => expect(onMessage).toHaveBeenCalledWith('Logo kaldırıldı.'))
    expect(deleted).toBe(true)
  })
})
