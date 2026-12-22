import type { MailKind, MailSecurity, MailStatus, MailTemplateKind } from './types'

export const MAIL_PATH = '/panel/mail'

export const PLACEHOLDER_LABELS: Record<string, string> = {
  CariUnvan: 'Cari ünvanı',
  FaturaNo: 'Fatura no',
  FaturaTarihi: 'Fatura tarihi',
  VadeTarihi: 'Vade tarihi',
  GenelToplam: 'Genel toplam',
  Yil: 'Yıl',
  Bakiye: 'Bakiye',
  SirketUnvan: 'Şirket ünvanı',
  SirketLogo: 'Şirket logosu',
}

/** Şablon önizlemesindeki örnek değerler. */
export const SAMPLE_VALUES: Record<string, string> = {
  CariUnvan: 'Deniz Gıda Ltd. Şti.',
  FaturaNo: 'SAT2026-0042',
  FaturaTarihi: '10.12.2026',
  VadeTarihi: '09.01.2027',
  GenelToplam: '12.000,00 ₺',
  Yil: '2026',
  Bakiye: '4.250,00 ₺ (B)',
}

export const TEMPLATE_KIND_LABELS: Record<MailTemplateKind, string> = {
  Invoice: 'Fatura maili',
  Statement: 'Ekstre maili',
  Signature: 'İmza',
}

export const SECURITY_LABELS: Record<MailSecurity, string> = {
  StartTls: 'STARTTLS (genelde 587)',
  SslOnConnect: 'SSL/TLS (genelde 465)',
  None: 'Yok (önerilmez)',
}

export const KIND_LABELS: Record<MailKind, string> = {
  Test: 'Test',
  Invoice: 'Fatura',
  Statement: 'Ekstre',
}

export const STATUS_LABELS: Record<MailStatus, string> = {
  Queued: 'Kuyrukta',
  Sent: 'Gönderildi',
  Retrying: 'Tekrar denenecek',
  Failed: 'Gönderilemedi',
}

export const STATUS_COLORS: Record<MailStatus, 'default' | 'success' | 'warning' | 'error'> = {
  Queued: 'default',
  Sent: 'success',
  Retrying: 'warning',
  Failed: 'error',
}
