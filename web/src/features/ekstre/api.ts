import { baseApi } from '@/shared/api/baseApi'
import { blobDownloadHandler, type DownloadedFile } from '@/shared/utils'
import type { ExportJob } from './types'

/**
 * Ekstre PDF'i ve toplu ZIP. İndirmeler yetkili istekle yapılır (token bellekte); blob Redux'a konmaz, geçici adres
 * döner ve `saveDownloadedFile` ile indirilip bırakılır.
 */
export const ekstreApi = baseApi.injectEndpoints({
  endpoints: (build) => ({
    downloadStatementPdf: build.mutation<DownloadedFile, { cariId: string; year: number }>({
      query: ({ cariId, year }) => ({
        url: `/cariler/${cariId}/statement`,
        params: { year, format: 'pdf' },
        responseHandler: blobDownloadHandler(`Ekstre-${year}.pdf`),
      }),
    }),
    startStatementsZip: build.mutation<ExportJob, number>({
      query: (year) => ({ url: '/exports/statements-zip', method: 'POST', body: { year } }),
    }),
    getExportJob: build.query<ExportJob, string>({
      query: (id) => `/exports/${id}`,
      keepUnusedDataFor: 0,
    }),
    downloadStoredFile: build.mutation<DownloadedFile, { fileId: string; fileName: string }>({
      query: ({ fileId, fileName }) => ({
        url: `/files/${fileId}`,
        responseHandler: blobDownloadHandler(fileName),
      }),
    }),
  }),
})

export const {
  useDownloadStatementPdfMutation,
  useStartStatementsZipMutation,
  useGetExportJobQuery,
  useDownloadStoredFileMutation,
} = ekstreApi
