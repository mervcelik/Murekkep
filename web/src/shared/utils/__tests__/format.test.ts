import { describe, expect, it } from 'vitest'
import { formatDate, formatDateTime, formatMoney } from '@/shared/utils'

describe('formatMoney', () => {
  it('Türk biçiminde, sembol sonda gösterir', () => {
    expect(formatMoney(1234.5)).toBe('1.234,50 ₺')
  })

  it.each([
    [0, '0,00 ₺'],
    [-0, '0,00 ₺'],
    [0.004, '0,00 ₺'],
    [1, '1,00 ₺'],
    [1234567.891, '1.234.567,89 ₺'],
    [-250.1, '-250,10 ₺'],
  ])('%s → %s', (input, expected) => {
    expect(formatMoney(input)).toBe(expected)
  })
})

describe('formatDate', () => {
  it('DateOnly değerini saat dilimi kaydırmadan gösterir', () => {
    expect(formatDate('2026-01-01')).toBe('01.01.2026')
    expect(formatDate('2026-12-31')).toBe('31.12.2026')
  })

  it('UTC zamanı İstanbul gününe çevirir', () => {
    // 31 Aralık 22:30 UTC = 1 Ocak 01:30 İstanbul
    expect(formatDate('2026-12-31T22:30:00Z')).toBe('01.01.2027')
  })

  it('saatli gösterimde İstanbul saatini kullanır', () => {
    expect(formatDateTime('2026-06-15T09:05:00Z')).toBe('15.06.2026 12:05')
  })

  it('geçersiz tarihte hata fırlatır', () => {
    expect(() => formatDate('abc')).toThrow(RangeError)
  })
})
