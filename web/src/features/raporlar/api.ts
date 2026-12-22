import { baseApi } from '@/shared/api/baseApi'
import { blobDownloadHandler, type DownloadedFile } from '@/shared/utils'
import type {
  CariBalanceParams,
  CariBalanceRow,
  CariBalanceSummary,
  DueReportParams,
  DueReportRow,
  DueReportSummary,
  InvoiceReportParams,
  InvoiceReportRow,
  InvoiceReportSummary,
  MonthlyReport,
  Paging,
  ReportPage,
  UnitPriceParams,
  UnitPriceRow,
  UnitPriceSummary,
  VatReport,
} from './types'
import type { Statement } from './statement'

/** Rapor verisi fatura, hareket ve cari değişikliklerinde yenilenir. */
const reportTags = ['Invoices', 'CariTransactions', 'Cariler'] as const

/** Boş/undefined parametreleri atar (adres sade kalsın, sunucu varsayılanı geçerli olsun). */
export function cleanParams(params: object): Record<string, string | number | boolean> {
  return Object.fromEntries(
    Object.entries(params).filter(([, v]) => v !== undefined && v !== null && v !== ''),
  ) as Record<string, string | number | boolean>
}

export interface ExcelRequest {
  /** API yolu, ör. `/reports/invoices` veya `/cariler/{id}/statement`. */
  url: string
  params: object
  fallbackName: string
}

/** Raporlar (K-070). Her uç `format=xlsx` ile Excel döner (K-071). */
export const raporlarApi = baseApi.injectEndpoints({
  endpoints: (build) => ({
    getCariBalanceReport: build.query<
      ReportPage<CariBalanceRow, CariBalanceSummary>,
      CariBalanceParams & Paging
    >({
      query: (params) => ({ url: '/reports/cari-balances', params: cleanParams(params) }),
      providesTags: [...reportTags],
    }),
    getInvoiceReport: build.query<
      ReportPage<InvoiceReportRow, InvoiceReportSummary>,
      InvoiceReportParams & Paging
    >({
      query: (params) => ({ url: '/reports/invoices', params: cleanParams(params) }),
      providesTags: [...reportTags],
    }),
    getMonthlyReport: build.query<MonthlyReport, number>({
      query: (year) => ({ url: '/reports/monthly', params: { year } }),
      providesTags: [...reportTags],
    }),
    getVatReport: build.query<VatReport, { from: string; to: string }>({
      query: (params) => ({ url: '/reports/vat', params }),
      providesTags: [...reportTags],
    }),
    getDueReport: build.query<ReportPage<DueReportRow, DueReportSummary>, DueReportParams & Paging>(
      {
        query: (params) => ({ url: '/reports/due', params: cleanParams(params) }),
        providesTags: [...reportTags],
      },
    ),
    searchUnitPrices: build.query<
      ReportPage<UnitPriceRow, UnitPriceSummary>,
      UnitPriceParams & Paging
    >({
      query: (params) => ({ url: '/reports/unit-prices', params: cleanParams(params) }),
      providesTags: [...reportTags],
    }),
    getCariStatement: build.query<Statement, { cariId: string; year: number }>({
      query: ({ cariId, year }) => ({ url: `/cariler/${cariId}/statement`, params: { year } }),
      providesTags: [...reportTags],
    }),
    downloadReportFile: build.mutation<DownloadedFile, ExcelRequest & { format?: 'xlsx' | 'pdf' }>({
      query: ({ url, params, fallbackName, format = 'xlsx' }) => ({
        url,
        params: { ...cleanParams(params), format },
        responseHandler: blobDownloadHandler(fallbackName),
      }),
    }),
  }),
})

export const {
  useGetCariBalanceReportQuery,
  useGetInvoiceReportQuery,
  useGetMonthlyReportQuery,
  useGetVatReportQuery,
  useGetDueReportQuery,
  useSearchUnitPricesQuery,
  useGetCariStatementQuery,
  useDownloadReportFileMutation,
} = raporlarApi
