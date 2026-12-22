/** Ekstre yılları: gelecek yıl ve geriye 5 yıl (sunucu 2000 – gelecek yıl kabul eder). */
export function statementYears(currentYear: number): number[] {
  return Array.from({ length: 7 }, (_, i) => currentYear + 1 - i)
}

export const isActiveJob = (status: string | undefined) =>
  status === 'Queued' || status === 'Running'
