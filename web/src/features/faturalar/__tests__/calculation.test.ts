import { renderHook } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
// Backend (InvoiceCalculatorTests) ile aynı ortak test verisi: iki taraf aynı sonucu vermek zorunda.
import casesJson from '../../../../../tests/shared/invoice-calculation-cases.json?raw'
import { calculateInvoice, parseDecimalInput, parseScaled, type LineInput } from '../calculation'
import { useInvoiceTotals } from '../hooks/useInvoiceTotals'

interface SharedCase {
  name: string
  withholdingTenths: number | null
  lines: LineInput[]
  expected: ReturnType<typeof calculateInvoice>
}

const { cases } = JSON.parse(casesJson) as { cases: SharedCase[] }

describe('Fatura hesaplaması — ortak test verisi', () => {
  it('ortak veri dosyası okunur', () => {
    expect(cases.length).toBeGreaterThanOrEqual(8)
  })

  it.each(cases.map((c) => [c.name, c] as const))('%s', (_, c) => {
    expect(calculateInvoice(c.lines, c.withholdingTenths)).toEqual(c.expected)
  })

  it.each(cases.map((c) => [c.name, c] as const))(
    'useInvoiceTotals formdaki metin değerleriyle (virgüllü) aynı sonucu verir: %s',
    (_, c) => {
      const asText = c.lines.map((l) => ({
        ...l,
        quantity: String(l.quantity).replace('.', ','),
        unitPrice: String(l.unitPrice).replace('.', ','),
        discountValue: String(l.discountValue).replace('.', ','),
        vatRate: String(l.vatRate),
      }))
      const { result } = renderHook(() => useInvoiceTotals(asText, c.withholdingTenths))
      expect(result.current).toEqual(c.expected)
    },
  )
})

describe('Ondalık ayrıştırma', () => {
  it('virgül ve noktayı kabul eder, yarımları sıfırdan uzağa yuvarlar', () => {
    expect(parseScaled('33,335', 2)).toBe(3334n)
    expect(parseScaled('33.334', 2)).toBe(3333n)
    expect(parseScaled('-0,005', 2)).toBe(-1n)
    expect(parseScaled(0.1 + 0.2, 2)).toBe(30n)
    expect(parseScaled('', 2)).toBe(0n)
    expect(parseScaled('abc', 2)).toBe(0n)
  })

  it('kayan nokta hatası üretmez: 0,1 + 0,2 kalemleri tam 0,30', () => {
    const totals = calculateInvoice(
      [
        { quantity: 1, unitPrice: '0,1', discountType: 'None', discountValue: 0, vatRate: 0 },
        { quantity: 1, unitPrice: '0,2', discountType: 'None', discountValue: 0, vatRate: 0 },
      ],
      null,
    )
    expect(totals.grandTotal).toBe(0.3)
  })

  it('form girdisini sayıya çevirir; geçersizse NaN', () => {
    expect(parseDecimalInput('12,5')).toBe(12.5)
    expect(parseDecimalInput(' 7 ')).toBe(7)
    expect(parseDecimalInput('1.234,5')).toBeNaN()
    expect(parseDecimalInput('')).toBeNaN()
  })
})
