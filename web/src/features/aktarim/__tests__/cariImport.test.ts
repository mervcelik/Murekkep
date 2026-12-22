import { describe, expect, it } from 'vitest'
import { applyCommitErrors, DUPLICATE_MESSAGE, toEditableRows, validateRows } from '../cariImport'
import type { CariImportRow } from '../types'

const row = (
  rowNo: number,
  title: string,
  taxNumber: string,
  errors: CariImportRow['errors'] = [],
) => ({
  rowNo,
  values: {
    title,
    taxNumber,
    taxOffice: null,
    email: null,
    phone: null,
    address: null,
    city: null,
    district: null,
    contactPerson: null,
    note: null,
  },
  errors,
})

describe('cari aktarım satır doğrulaması', () => {
  it('alan kuralları ve listede tekrar eden vergi numarası', () => {
    const rows = toEditableRows([
      row(2, 'Deniz', '1111111114'),
      row(3, '', '123'),
      row(4, 'Deniz 2', '1111111114'),
      row(5, 'Bora', '2222222224'),
    ])
    const errors = validateRows(rows)
    expect(errors.get('r2')).toEqual({ taxNumber: DUPLICATE_MESSAGE })
    expect(Object.keys(errors.get('r3') ?? {}).sort()).toEqual(['taxNumber', 'title'])
    expect(errors.get('r4')).toEqual({ taxNumber: DUPLICATE_MESSAGE })
    expect(errors.has('r5')).toBe(false)

    // Tekrar eden satır silinince diğeri de temizlenir.
    expect(validateRows(rows.filter((r) => r.key !== 'r4')).has('r2')).toBe(false)
  })

  it('"zaten kayıtlı" hatası sunucudan gelir ve değer değişince düşer', () => {
    const rows = toEditableRows([
      row(2, 'Var', '3333333339', [
        { field: 'taxNumber', code: 'EXISTS', message: 'Kayıtlı: Var Olan.' },
        { field: 'taxNumber', code: 'INVALID', message: 'yok sayılır (istemci hesaplar)' },
      ]),
    ])
    expect(validateRows(rows).get('r2')).toEqual({ taxNumber: 'Kayıtlı: Var Olan.' })

    const edited = rows.map((r) => ({ ...r, values: { ...r.values, taxNumber: '1111111114' } }))
    expect(validateRows(edited).size).toBe(0)
  })

  it('kayıt hataları (rows[i].alan) ilgili satıra yazılır', () => {
    const rows = toEditableRows([row(2, 'A', '1111111114'), row(7, 'B', '2222222224')])
    const next = applyCommitErrors(rows, {
      'rows[1].taxNumber': 'Bu vergi numarasıyla kayıtlı bir cari zaten var: B.',
      title: 'satır dışı anahtar yok sayılır',
    })
    expect(validateRows(next).get('r7')).toEqual({
      taxNumber: 'Bu vergi numarasıyla kayıtlı bir cari zaten var: B.',
    })
    expect(validateRows(next).has('r2')).toBe(false)
  })
})
