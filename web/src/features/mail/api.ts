import { baseApi } from '@/shared/api/baseApi'
import type {
  MailDraft,
  MailLog,
  MailLogFilter,
  MailSettings,
  MailSettingsInput,
  MailTemplate,
  MailTemplateKind,
  MailTestInput,
  PagedList,
  SendMailInput,
} from './types'

/** Şirket maili (01-PROJE-TANIMI.md §11): SMTP ayarları, şablonlar, gönderim ve geçmiş. */
export const mailApi = baseApi.injectEndpoints({
  endpoints: (build) => ({
    getMailSettings: build.query<MailSettings, void>({
      query: () => '/mail/settings',
      providesTags: ['MailSettings'],
    }),
    updateMailSettings: build.mutation<MailSettings, MailSettingsInput>({
      query: (body) => ({ url: '/mail/settings', method: 'PUT', body }),
      invalidatesTags: ['MailSettings'],
    }),
    sendTestMail: build.mutation<MailLog, MailTestInput>({
      query: (body) => ({ url: '/mail/settings/test', method: 'POST', body }),
      invalidatesTags: ['MailLogs', 'MailSettings'],
    }),
    getMailTemplates: build.query<MailTemplate[], void>({
      query: () => '/mail/templates',
      providesTags: ['MailTemplates'],
    }),
    updateMailTemplate: build.mutation<
      MailTemplate,
      { kind: MailTemplateKind; subject: string | null; body: string }
    >({
      query: ({ kind, ...body }) => ({ url: `/mail/templates/${kind}`, method: 'PUT', body }),
      invalidatesTags: ['MailTemplates'],
    }),
    resetMailTemplate: build.mutation<MailTemplate, MailTemplateKind>({
      query: (kind) => ({ url: `/mail/templates/${kind}`, method: 'DELETE' }),
      invalidatesTags: ['MailTemplates'],
    }),
    getMailLogs: build.query<PagedList<MailLog>, MailLogFilter>({
      query: (params) => ({ url: '/mail/logs', params }),
      providesTags: ['MailLogs'],
    }),
    getInvoiceMailDraft: build.query<MailDraft, string>({
      query: (invoiceId) => `/invoices/${invoiceId}/mail-draft`,
      keepUnusedDataFor: 0,
    }),
    getStatementMailDraft: build.query<MailDraft, { cariId: string; year: number }>({
      query: ({ cariId, year }) => ({
        url: `/cariler/${cariId}/statement/mail-draft`,
        params: { year },
      }),
      keepUnusedDataFor: 0,
    }),
    sendInvoiceMail: build.mutation<MailLog, SendMailInput & { invoiceId: string }>({
      query: ({ invoiceId, ...body }) => ({
        url: `/invoices/${invoiceId}/send-mail`,
        method: 'POST',
        body,
      }),
      invalidatesTags: ['MailLogs', 'MailSettings'],
    }),
    sendStatementMail: build.mutation<MailLog, SendMailInput & { cariId: string; year: number }>({
      query: ({ cariId, ...body }) => ({
        url: `/cariler/${cariId}/statement/send-mail`,
        method: 'POST',
        body,
      }),
      invalidatesTags: ['MailLogs', 'MailSettings'],
    }),
  }),
})

export const {
  useGetMailSettingsQuery,
  useUpdateMailSettingsMutation,
  useSendTestMailMutation,
  useGetMailTemplatesQuery,
  useUpdateMailTemplateMutation,
  useResetMailTemplateMutation,
  useGetMailLogsQuery,
  useGetInvoiceMailDraftQuery,
  useGetStatementMailDraftQuery,
  useSendInvoiceMailMutation,
  useSendStatementMailMutation,
} = mailApi
