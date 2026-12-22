export type { PagedList } from '@/shared/api/types'

export type MailSecurity = 'None' | 'SslOnConnect' | 'StartTls'
export type MailTemplateKind = 'Invoice' | 'Statement' | 'Signature'
export type MailKind = 'Test' | 'Invoice' | 'Statement'
export type MailStatus = 'Queued' | 'Sent' | 'Retrying' | 'Failed'

export interface MailSettings {
  host: string
  port: number
  security: MailSecurity
  username: string | null
  hasPassword: boolean
  fromName: string
  fromAddress: string
  bccSelfByDefault: boolean
  isConfigured: boolean
  dailyLimit: number
  remainingToday: number
}

export interface MailSettingsInput {
  host: string
  port: number
  security: MailSecurity
  username: string | null
  /** Boşsa kayıtlı şifre korunur. */
  password: string | null
  fromName: string | null
  fromAddress: string
  bccSelfByDefault: boolean
}

export type MailTestInput = Omit<MailSettingsInput, 'bccSelfByDefault'> & { to: string }

export interface MailTemplate {
  kind: MailTemplateKind
  subject: string | null
  body: string
  isDefault: boolean
  placeholders: string[]
}

export interface MailDraft {
  to: string[]
  subject: string
  body: string
  attachmentName: string
  bccSelfByDefault: boolean
  fromAddress: string | null
  isConfigured: boolean
  remainingToday: number
  placeholders: string[]
}

export interface SendMailInput {
  to: string[]
  subject: string
  body: string
  bccSelf: boolean
}

export interface MailLog {
  id: string
  kind: MailKind
  status: MailStatus
  to: string[]
  bccSelf: boolean
  subject: string
  invoiceId: string | null
  invoiceNo: string | null
  cariId: string | null
  cariTitle: string | null
  year: number | null
  attempts: number
  error: string | null
  createdAt: string
  sentAt: string | null
}

export interface MailLogFilter {
  kind?: MailKind
  status?: MailStatus
  invoiceId?: string
  cariId?: string
  page?: number
  pageSize?: number
}

/** Gönderim penceresinin konusu. */
export type MailTarget =
  | { kind: 'invoice'; invoiceId: string; title: string }
  | { kind: 'statement'; cariId: string; title: string }
