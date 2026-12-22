import { baseApi } from '@/shared/api/baseApi'
import type {
  Invoice,
  InvoiceInput,
  InvoiceListParams,
  InvoiceNote,
  InvoicePage,
  OfficialPdf,
} from './types'

export const faturalarApi = baseApi.injectEndpoints({
  endpoints: (build) => ({
    getInvoices: build.query<InvoicePage, InvoiceListParams>({
      query: ({ direction, from, to, cariId, search, page, pageSize }) => ({
        url: '/invoices',
        params: {
          ...(direction ? { direction } : {}),
          ...(from ? { from } : {}),
          ...(to ? { to } : {}),
          ...(cariId ? { cariId } : {}),
          ...(search ? { search } : {}),
          page,
          pageSize,
        },
      }),
      providesTags: ['Invoices'],
    }),
    getInvoice: build.query<Invoice, string>({
      query: (id) => `/invoices/${id}`,
      providesTags: (_r, _e, id) => [{ type: 'Invoice', id }],
    }),
    createInvoice: build.mutation<Invoice, InvoiceInput>({
      query: (body) => ({ url: '/invoices', method: 'POST', body }),
      // XML'den girişte cari de açılabilir (K-075).
      invalidatesTags: ['Invoices', 'CariTransactions', 'CarryOvers', 'Cariler'],
    }),
    updateInvoice: build.mutation<Invoice, { id: string } & InvoiceInput>({
      query: ({ id, ...body }) => ({ url: `/invoices/${id}`, method: 'PUT', body }),
      invalidatesTags: (_r, _e, { id }) => [
        'Invoices',
        'CariTransactions',
        'CarryOvers',
        { type: 'Invoice', id },
      ],
    }),
    deleteInvoice: build.mutation<void, string>({
      query: (id) => ({ url: `/invoices/${id}`, method: 'DELETE' }),
      invalidatesTags: ['Invoices', 'CariTransactions', 'CarryOvers'],
    }),
    addInvoiceNote: build.mutation<InvoiceNote, { invoiceId: string; text: string }>({
      query: ({ invoiceId, text }) => ({
        url: `/invoices/${invoiceId}/notes`,
        method: 'POST',
        body: { text },
      }),
      invalidatesTags: (_r, _e, { invoiceId }) => [{ type: 'Invoice', id: invoiceId }],
    }),
    deleteInvoiceNote: build.mutation<void, { invoiceId: string; noteId: string }>({
      query: ({ invoiceId, noteId }) => ({
        url: `/invoices/${invoiceId}/notes/${noteId}`,
        method: 'DELETE',
      }),
      invalidatesTags: (_r, _e, { invoiceId }) => [{ type: 'Invoice', id: invoiceId }],
    }),
    uploadOfficialPdf: build.mutation<OfficialPdf, { invoiceId: string; file: File }>({
      query: ({ invoiceId, file }) => {
        const body = new FormData()
        body.append('file', file)
        return { url: `/invoices/${invoiceId}/official-pdf`, method: 'PUT', body }
      },
      invalidatesTags: (_r, _e, { invoiceId }) => ['Invoices', { type: 'Invoice', id: invoiceId }],
    }),
    deleteOfficialPdf: build.mutation<void, string>({
      query: (invoiceId) => ({ url: `/invoices/${invoiceId}/official-pdf`, method: 'DELETE' }),
      invalidatesTags: (_r, _e, invoiceId) => ['Invoices', { type: 'Invoice', id: invoiceId }],
    }),
    /**
     * Resmi PDF'i (yetkili istekle) indirir ve tarayıcıda geçici bir nesne adresi döner.
     * Blob Redux'a konmaz; çağıran iş bitince URL.revokeObjectURL ile bırakır.
     */
    fetchOfficialPdfUrl: build.mutation<string, string>({
      query: (invoiceId) => ({
        url: `/invoices/${invoiceId}/official-pdf`,
        params: { inline: true },
        responseHandler: async (response) =>
          response.ok ? URL.createObjectURL(await response.blob()) : response.json(),
      }),
    }),
  }),
})

export const {
  useGetInvoicesQuery,
  useGetInvoiceQuery,
  useCreateInvoiceMutation,
  useUpdateInvoiceMutation,
  useDeleteInvoiceMutation,
  useAddInvoiceNoteMutation,
  useDeleteInvoiceNoteMutation,
  useUploadOfficialPdfMutation,
  useDeleteOfficialPdfMutation,
  useFetchOfficialPdfUrlMutation,
} = faturalarApi
