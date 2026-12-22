import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { afterEach, beforeAll, describe, expect, it } from 'vitest'
import { routes } from '@/app/router'
import { makeSession } from '@/test/fixtures'
import { server } from '@/test/msw/server'
import { renderRoutes } from '@/test/render'
import { resetViewport, setViewportWidth } from '@/test/viewport'
import type { CariExcelPreview } from '../types'

const values = (title: string, taxNumber: string) => ({
  title,
  taxNumber,
  taxOffice: null,
  email: null,
  phone: null,
  address: null,
  city: null,
  district: null,
  contactPerson: null,
  note: null,
})

const preview: CariExcelPreview = {
  fileId: 'f1',
  fileName: 'cariler.xlsx',
  maxRows: 2000,
  errorRowCount: 3,
  rows: [
    { rowNo: 2, values: values('Deniz Gıda', '1111111114'), errors: [] },
    {
      rowNo: 3,
      values: values('Bora Yapı', '999'),
      errors: [{ field: 'taxNumber', code: 'INVALID', message: 'Geçersiz vergi no.' }],
    },
    {
      rowNo: 4,
      values: values('Var Olan', '3333333339'),
      errors: [
        {
          field: 'taxNumber',
          code: 'EXISTS',
          message: 'Bu vergi numarasıyla kayıtlı bir cari zaten var: Ece.',
        },
      ],
    },
  ],
}

// Sayfa MUI X DataGrid içerir; paralel koşuda ilk (soğuk) import findBy süresini aşabildiği için önceden yüklenir.
beforeAll(async () => {
  await import('../pages/CariAktarimPage')
}, 60_000)

afterEach(() => resetViewport())

async function upload() {
  const file = new File(['x'], 'cariler.xlsx')
  await userEvent.upload(
    await screen.findByLabelText('Doldurduğunuz Excel dosyasını buraya bırakın'),
    file,
  )
}

describe("Excel'den cari aktarımı", () => {
  it('hatalar gösterilir, düzeltilince onay aktifleşir ve kayıt düzeltilmiş satırları gönderir', async () => {
    setViewportWidth(375)
    let committed: unknown = null
    server.use(
      http.post('/api/v1/imports/cari-excel/preview', () => HttpResponse.json(preview)),
      http.post('/api/v1/imports/cari-excel/commit', async ({ request }) => {
        committed = await request.json()
        return HttpResponse.json({ created: 2 })
      }),
    )
    const user = userEvent.setup()
    renderRoutes(routes, '/panel/cariler/excel', { session: makeSession() })
    await upload()

    const list = await screen.findByRole('list', { name: 'Aktarılacak cariler' })
    expect(within(list).getAllByRole('listitem')).toHaveLength(3)
    expect(screen.getByText('2 satırda hata var')).toBeInTheDocument()
    expect(within(list).getByText(/kayıtlı bir cari zaten var: Ece/)).toBeInTheDocument()
    const save = screen.getByRole('button', { name: 'Onayla ve kaydet' })
    expect(save).toBeDisabled()

    // 3. satırın vergi numarasını düzelt.
    const bora = within(list).getAllByRole('listitem')[1]!
    await user.click(within(bora).getByRole('button', { name: 'Düzenle' }))
    const dialog = await screen.findByRole('dialog')
    const tax = within(dialog).getByLabelText(/Vergi No/)
    await user.clear(tax)
    await user.type(tax, '2222222224')
    await user.click(within(dialog).getByRole('button', { name: 'Tamam' }))
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())

    // Zaten kayıtlı olanı sil.
    const existing = within(list).getAllByRole('listitem')[2]!
    await user.click(within(existing).getByRole('button', { name: 'Sil' }))

    expect(await screen.findByText('Hata yok')).toBeInTheDocument()
    expect(save).toBeEnabled()
    await user.click(save)

    expect(await screen.findByText(/2 cari eklendi/)).toBeInTheDocument()
    expect(committed).toEqual({
      rows: [values('Deniz Gıda', '1111111114'), values('Bora Yapı', '2222222224')],
    })
  })

  it('sunucu kayıtta hata bulursa satıra işlenir ve onay yeniden pasifleşir', async () => {
    setViewportWidth(375)
    server.use(
      http.post('/api/v1/imports/cari-excel/preview', () =>
        HttpResponse.json({ ...preview, errorRowCount: 0, rows: [preview.rows[0]] }),
      ),
      http.post('/api/v1/imports/cari-excel/commit', () =>
        HttpResponse.json(
          {
            title: 'Doğrulama hatası',
            status: 400,
            errorCode: 'VALIDATION_FAILED',
            errors: {
              'rows[0].taxNumber': ['Bu vergi numarasıyla kayıtlı bir cari zaten var: Az önce.'],
            },
          },
          { status: 400 },
        ),
      ),
    )
    const user = userEvent.setup()
    renderRoutes(routes, '/panel/cariler/excel', { session: makeSession() })
    await upload()

    await user.click(await screen.findByRole('button', { name: 'Onayla ve kaydet' }))
    expect(await screen.findByText(/zaten var: Az önce/)).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Onayla ve kaydet' })).toBeDisabled()
  })

  it('masaüstünde düzenlenebilir tablo; hatalı hücre işaretli', async () => {
    server.use(http.post('/api/v1/imports/cari-excel/preview', () => HttpResponse.json(preview)))
    renderRoutes(routes, '/panel/cariler/excel', { session: makeSession() })
    await upload()

    const grid = await screen.findByRole('grid', { name: 'Aktarılacak cariler' })
    await waitFor(() => expect(within(grid).getAllByRole('row').length).toBeGreaterThan(3))
    expect(within(grid).getByText('999')).toHaveAttribute('aria-invalid', 'true')
  })

  it('istemcide uzantı kontrolü', async () => {
    renderRoutes(routes, '/panel/cariler/excel', { session: makeSession() })
    await userEvent.upload(
      await screen.findByLabelText('Doldurduğunuz Excel dosyasını buraya bırakın'),
      new File(['x'], 'cariler.csv'),
      { applyAccept: false },
    )
    expect(await screen.findByText('Sadece .xlsx uzantılı dosya yüklenebilir.')).toBeInTheDocument()
  })
})
