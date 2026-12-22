import type { DebitCredit } from '@/features/hareketler'
import { formatMoney } from '@/shared/utils'

export const DEVIR_PATH = '/panel/devir'
export const devirPath = (year: number) => `${DEVIR_PATH}?yil=${year}`

/** "600,00 ₺ (B)": devir tutarı her zaman pozitif tutulur, yön harfle gösterilir. */
export const formatCarryOver = (amount: number, dc: DebitCredit | null) =>
  dc ? `${formatMoney(amount)} (${dc === 'Debit' ? 'B' : 'A'})` : formatMoney(0)

/** Seçilebilir yıllar: gelecek yıl (erken devir) ve geriye 5 yıl. */
export function selectableYears(currentYear: number): number[] {
  return Array.from({ length: 7 }, (_, i) => currentYear + 1 - i)
}
