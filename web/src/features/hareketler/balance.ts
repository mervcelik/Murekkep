import { formatMoney } from '@/shared/utils'

export type BalanceSide = 'B' | 'A'

/**
 * Bakiye işareti → B/A (01-PROJE-TANIMI.md §5): pozitif B (cari şirkete borçlu),
 * negatif A (şirket cariye borçlu), sıfırda işaret yok.
 */
export function balanceSide(balance: number): BalanceSide | null {
  if (Math.abs(balance) < 0.005) return null
  return balance > 0 ? 'B' : 'A'
}

/** "300,00 ₺ (B)", "1.250,00 ₺ (A)", "0,00 ₺". Tutar her zaman pozitif yazılır; yön harfle gösterilir. */
export function formatBalance(balance: number): string {
  const side = balanceSide(balance)
  return side ? `${formatMoney(Math.abs(balance))} (${side})` : formatMoney(0)
}

export const BALANCE_SIDE_LABELS: Record<BalanceSide, string> = {
  B: 'Cari borçlu',
  A: 'Cari alacaklı',
}
