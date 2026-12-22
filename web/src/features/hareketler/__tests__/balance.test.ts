import { describe, expect, it } from 'vitest'
import { balanceSide, formatBalance } from '../balance'
import { debitCreditOf } from '../constants'
import type { TransactionType } from '../types'

describe('Bakiye gösterimi (B/A)', () => {
  it.each([
    [300, 'B', '300,00 ₺ (B)'],
    [-1250.5, 'A', '1.250,50 ₺ (A)'],
    [0, null, '0,00 ₺'],
    [0.004, null, '0,00 ₺'],
    [-0.004, null, '0,00 ₺'],
  ] as const)('%d → %s', (balance, side, text) => {
    expect(balanceSide(balance)).toBe(side)
    expect(formatBalance(balance)).toBe(text)
  })
})

describe('Hareket türünün yönü (sunucudaki tabloyla aynı)', () => {
  it.each<[TransactionType, 'Debit' | 'Credit']>([
    ['SalesInvoice', 'Debit'],
    ['PurchaseInvoice', 'Credit'],
    ['SalesReturnInvoice', 'Credit'],
    ['PurchaseReturnInvoice', 'Debit'],
    ['Collection', 'Credit'],
    ['Payment', 'Debit'],
    ['ReceivedCheque', 'Credit'],
    ['IssuedCheque', 'Debit'],
    ['ReceivedNote', 'Credit'],
    ['IssuedNote', 'Debit'],
    ['DebitNote', 'Debit'],
    ['CreditNote', 'Credit'],
  ])('%s → %s', (type, expected) => expect(debitCreditOf(type)).toBe(expected))
})
