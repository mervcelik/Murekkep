const TIME_ZONE = 'Europe/Istanbul'

const dateOnlyPattern = /^(\d{4})-(\d{2})-(\d{2})$/

const dateFormat = new Intl.DateTimeFormat('tr-TR', {
  timeZone: TIME_ZONE,
  day: '2-digit',
  month: '2-digit',
  year: 'numeric',
})

const dateTimeFormat = new Intl.DateTimeFormat('tr-TR', {
  timeZone: TIME_ZONE,
  day: '2-digit',
  month: '2-digit',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
})

/**
 * Tarihi "gg.aa.yyyy" biçiminde gösterir.
 * - "yyyy-MM-dd" (API'deki DateOnly iş tarihi) saat dilimi dönüşümü yapılmadan aynen gösterilir.
 * - Saatli ISO değerler (veritabanında UTC) Europe/Istanbul saatine çevrilerek gösterilir.
 */
export function formatDate(value: string | Date): string {
  if (typeof value === 'string') {
    const match = dateOnlyPattern.exec(value)
    if (match) {
      const [, year, month, day] = match
      return `${day}.${month}.${year}`
    }
  }
  return dateFormat.format(toDate(value))
}

/** Saatli değeri "gg.aa.yyyy SS:dd" biçiminde, Europe/Istanbul saatiyle gösterir. */
export function formatDateTime(value: string | Date): string {
  return dateTimeFormat.format(toDate(value))
}

function toDate(value: string | Date): Date {
  const date = typeof value === 'string' ? new Date(value) : value
  if (Number.isNaN(date.getTime())) {
    throw new RangeError(`Geçersiz tarih: ${String(value)}`)
  }
  return date
}

/** Bugünün tarihi (Europe/Istanbul) yyyy-MM-dd biçiminde; tarih alanlarının varsayılanı. */
export function todayIstanbul(now = new Date()): string {
  return new Intl.DateTimeFormat('en-CA', {
    timeZone: 'Europe/Istanbul',
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  }).format(now)
}
