import { parseDecimalInput } from '@/shared/utils/parseDecimal'
import type { DiscountType } from './types'

/**
 * Fatura hesaplaması — sunucudaki InvoiceCalculator'ın birebir aynısı (02-MIMARI.md §5).
 * Kayan nokta hatası olmasın diye tüm ara değerler ölçeklenmiş tam sayı (BigInt) ile hesaplanır;
 * yuvarlama her yerde "yarım yukarı, sıfırdan uzağa" (MidpointRounding.AwayFromZero), 2 hane.
 * Ortak test verisi: tests/shared/invoice-calculation-cases.json.
 */

export interface LineInput {
  quantity: string | number
  unitPrice: string | number
  discountType: DiscountType
  discountValue: string | number
  vatRate: string | number
}

export interface LineResult {
  grossAmount: number
  discountAmount: number
  netAmount: number
  vatAmount: number
  lineTotal: number
}

export interface InvoiceTotals {
  lines: LineResult[]
  grossTotal: number
  discountTotal: number
  netTotal: number
  vatTotal: number
  grandTotal: number
  withholdingAmount: number
  payableTotal: number
  vatBreakdown: { vatRate: number; netAmount: number; vatAmount: number }[]
}

const pow10 = (n: number) => 10n ** BigInt(n)

/** Ölçeği değiştirir; küçültürken yarım değerler sıfırdan uzağa yuvarlanır. */
function rescale(value: bigint, fromScale: number, toScale: number): bigint {
  if (toScale >= fromScale) return value * pow10(toScale - fromScale)
  const divisor = pow10(fromScale - toScale)
  const quotient = value / divisor
  const remainder = value % divisor
  const absRemainder = remainder < 0n ? -remainder : remainder
  if (absRemainder * 2n >= divisor) return value < 0n ? quotient - 1n : quotient + 1n
  return quotient
}

/**
 * Ondalık metni ("33,335", "33.335", 33.335) verilen ölçekte tam sayıya çevirir.
 * Okunamayan veya boş değer 0 sayılır (form doldurulurken anlık toplam bozulmasın).
 */
export function parseScaled(value: string | number, scale: number): bigint {
  let text: string
  if (typeof value === 'number') {
    if (!Number.isFinite(value)) return 0n
    text = /e/i.test(String(value)) ? value.toFixed(12) : String(value)
  } else {
    text = value.trim().replace(',', '.')
  }
  const match = /^([+-]?)(\d*)(?:\.(\d*))?$/.exec(text)
  if (!match) return 0n
  const [, sign = '', integer = '', fraction = ''] = match
  if (integer === '' && fraction === '') return 0n
  const raw = BigInt(`${integer || '0'}${fraction}`)
  const scaled = rescale(raw, fraction.length, scale)
  return sign === '-' ? -scaled : scaled
}

export { parseDecimalInput }

const toNumber = (cents: bigint) => Number(cents) / 100

interface ScaledLine {
  gross: bigint
  discount: bigint
  net: bigint
  vat: bigint
}

function calculateScaledLine(line: LineInput): ScaledLine {
  const raw = parseScaled(line.quantity, 4) * parseScaled(line.unitPrice, 4) // 8 hane
  const gross = rescale(raw, 8, 2)
  let discount = 0n
  if (line.discountType === 'Rate') {
    // brüt(yuvarlanmamış) × oran / 100 → 8 + 4 + 2 hane
    discount = rescale(raw * parseScaled(line.discountValue, 4), 14, 2)
  } else if (line.discountType === 'Amount') {
    discount = parseScaled(line.discountValue, 2)
  }
  const net = gross - discount
  const vatRate = parseScaled(line.vatRate, 0)
  const vat = rescale(net * vatRate, 4, 2)
  return { gross, discount, net, vat }
}

export function calculateInvoice(
  lines: readonly LineInput[],
  withholdingTenths: number | null,
): InvoiceTotals {
  const scaled = lines.map(calculateScaledLine)
  const sum = (pick: (l: ScaledLine) => bigint) => scaled.reduce((total, l) => total + pick(l), 0n)

  const gross = sum((l) => l.gross)
  const discount = sum((l) => l.discount)
  const net = sum((l) => l.net)
  const vat = sum((l) => l.vat)
  const grand = net + vat
  const withholding =
    withholdingTenths && withholdingTenths > 0 ? rescale(vat * BigInt(withholdingTenths), 3, 2) : 0n

  const breakdown = new Map<number, { net: bigint; vat: bigint }>()
  lines.forEach((input, i) => {
    const rate = Number(parseScaled(input.vatRate, 0))
    const line = scaled[i]
    if (!line) return
    const item = breakdown.get(rate) ?? { net: 0n, vat: 0n }
    breakdown.set(rate, { net: item.net + line.net, vat: item.vat + line.vat })
  })

  return {
    lines: scaled.map((l) => ({
      grossAmount: toNumber(l.gross),
      discountAmount: toNumber(l.discount),
      netAmount: toNumber(l.net),
      vatAmount: toNumber(l.vat),
      lineTotal: toNumber(l.net + l.vat),
    })),
    grossTotal: toNumber(gross),
    discountTotal: toNumber(discount),
    netTotal: toNumber(net),
    vatTotal: toNumber(vat),
    grandTotal: toNumber(grand),
    withholdingAmount: toNumber(withholding),
    payableTotal: toNumber(grand - withholding),
    vatBreakdown: [...breakdown.entries()]
      .sort(([a], [b]) => a - b)
      .map(([vatRate, v]) => ({ vatRate, netAmount: toNumber(v.net), vatAmount: toNumber(v.vat) })),
  }
}
