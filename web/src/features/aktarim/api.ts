import type { CariInfo } from '@/features/cariler'
import { baseApi } from '@/shared/api/baseApi'
import { blobDownloadHandler, type DownloadedFile } from '@/shared/utils'
import type { CariExcelPreview, InvoiceXmlPreview } from './types'

const upload = (url: string, file: File) => {
  const body = new FormData()
  body.append('file', file)
  return { url, method: 'POST', body }
}

/** Hızlı ekleme (01-PROJE-TANIMI.md §10). Önizleme uçları hiçbir şey kaydetmez. */
export const aktarimApi = baseApi.injectEndpoints({
  endpoints: (build) => ({
    previewInvoiceXml: build.mutation<InvoiceXmlPreview, File>({
      query: (file) => upload('/imports/invoice-xml/preview', file),
    }),
    downloadCariTemplate: build.mutation<DownloadedFile, void>({
      query: () => ({
        url: '/imports/cari-excel/template',
        responseHandler: blobDownloadHandler('Cari-Aktarim-Sablonu.xlsx'),
      }),
    }),
    previewCariExcel: build.mutation<CariExcelPreview, File>({
      query: (file) => upload('/imports/cari-excel/preview', file),
    }),
    /** Hepsi ya da hiçbiri (K-076). */
    commitCariImport: build.mutation<{ created: number }, CariInfo[]>({
      query: (rows) => ({ url: '/imports/cari-excel/commit', method: 'POST', body: { rows } }),
      invalidatesTags: ['Cariler'],
    }),
  }),
})

export const {
  usePreviewInvoiceXmlMutation,
  useDownloadCariTemplateMutation,
  usePreviewCariExcelMutation,
  useCommitCariImportMutation,
} = aktarimApi
