import { useMemo } from 'react'
import { calculateInvoice, type InvoiceTotals, type LineInput } from '../calculation'

/**
 * Formdaki kalemlerden anlık toplam ve KDV dökümü. Sunucu kayıtta aynı kurallarla yeniden hesaplar;
 * buradaki sonuç sadece gösterim içindir (istemci toplamı sunucuya gönderilmez).
 */
export function useInvoiceTotals(
  lines: readonly LineInput[] | undefined,
  withholdingTenths: number | null,
): InvoiceTotals {
  // useWatch her değişiklikte yeni dizi döndürür; içerik değişmediyse yeniden hesaplamamak için anahtar.
  const key = JSON.stringify([lines ?? [], withholdingTenths])
  // eslint-disable-next-line react-hooks/exhaustive-deps
  return useMemo(() => calculateInvoice(lines ?? [], withholdingTenths), [key])
}
