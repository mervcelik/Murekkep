import { describe, expect, it } from 'vitest'
import {
  addDays,
  cariBalanceLink,
  dueReportLink,
  invoiceReportLink,
  patchSearch,
  readCariBalance,
  readDueReport,
  readInvoiceReport,
  readUnitPrice,
  readYear,
  unitPriceLink,
} from '../filters'

const sp = (link: string) => new URLSearchParams(link.split('?')[1] ?? '')

describe('rapor filtreleri ↔ adres', () => {
  it('fatura listesi: varsayılanlar yıl başı – bugün, satış', () => {
    expect(readInvoiceReport(new URLSearchParams(), '2026-12-21')).toEqual({
      direction: 'Sales',
      from: '2026-01-01',
      to: '2026-12-21',
      cariId: undefined,
      kind: undefined,
    })
  })

  it('fatura listesi: bağlantı ve okuma aynı filtreyi verir', () => {
    const link = invoiceReportLink({
      direction: 'Purchase',
      from: '2026-12-01',
      to: '2026-12-31',
      cariId: 'c1',
      kind: 'Return',
    })
    expect(link).toBe(
      '/panel/raporlar/faturalar?yon=alis&bas=2026-12-01&bit=2026-12-31&cari=c1&tur=iade',
    )
    expect(readInvoiceReport(sp(link), '2026-12-21')).toEqual({
      direction: 'Purchase',
      from: '2026-12-01',
      to: '2026-12-31',
      cariId: 'c1',
      kind: 'Return',
    })
  })

  it('geçersiz tarih yok sayılır, varsayılan kullanılır', () => {
    const r = readInvoiceReport(new URLSearchParams('bas=2026-13-45&bit=dun'), '2026-12-21')
    expect([r.from, r.to]).toEqual(['2026-01-01', '2026-12-21'])
  })

  it('cari bakiye: yön, tarih, sıfır ve arama', () => {
    const link = cariBalanceLink({
      side: 'Credit',
      asOf: '2026-06-30',
      includeZero: true,
      search: 'deniz',
    })
    expect(readCariBalance(sp(link))).toEqual({
      side: 'Credit',
      asOf: '2026-06-30',
      includeZero: true,
      search: 'deniz',
    })
    expect(readCariBalance(new URLSearchParams())).toEqual({
      side: 'All',
      asOf: undefined,
      includeZero: false,
      search: undefined,
    })
  })

  it('vade: varsayılan pencere bugün ±30 gün; kapsam ve belge', () => {
    expect(readDueReport(new URLSearchParams(), '2026-03-01')).toMatchObject({
      from: '2026-01-30',
      to: '2026-03-31',
      side: 'All',
      kind: 'All',
    })
    const link = dueReportLink({
      from: '2026-12-21',
      to: '2026-12-28',
      side: 'Payable',
      kind: 'Cheque',
    })
    expect(link).toBe('/panel/raporlar/vade?bas=2026-12-21&bit=2026-12-28&kapsam=borc&belge=cek')
    expect(readDueReport(sp(link), '2026-12-21')).toMatchObject({ side: 'Payable', kind: 'Cheque' })
  })

  it('birim fiyat: arama metni ve yön', () => {
    const link = unitPriceLink({ q: 'çimento', direction: 'Sales' })
    expect(readUnitPrice(sp(link))).toMatchObject({ q: 'çimento', direction: 'Sales' })
  })

  it('yıl: geçersizse bugünün yılı', () => {
    expect(readYear(new URLSearchParams('yil=2025'), '2026-12-21')).toBe(2025)
    expect(readYear(new URLSearchParams('yil=abc'), '2026-12-21')).toBe(2026)
  })

  it('addDays ay ve yıl sınırını geçer; patchSearch sayfayı sıfırlar', () => {
    expect(addDays('2026-12-31', 1)).toBe('2027-01-01')
    expect(addDays('2026-03-01', -1)).toBe('2026-02-28')
    const next = patchSearch(new URLSearchParams('yon=alis&sayfa=3'), {
      yon: 'satis',
      cari: undefined,
    })
    expect(next.toString()).toBe('yon=satis')
  })
})
