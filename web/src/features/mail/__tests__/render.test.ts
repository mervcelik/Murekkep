import { describe, expect, it } from 'vitest'
import { isEmail, renderPreview, splitRecipients, unknownPlaceholders } from '../render'

describe('Mail önizleme ve yer tutucular', () => {
  it('yer tutucuları büyük/küçük harf ve boşluk duyarsız doldurur, değeri encode eder', () => {
    expect(
      renderPreview('<p>{{ cariunvan }} — {{FaturaNo}}</p>', {
        CariUnvan: 'A & <B>',
        FaturaNo: 'F1',
      }),
    ).toBe('<p>A &amp; &lt;B&gt; — F1</p>')
  })

  it('bilinmeyen yer tutucu olduğu gibi kalır; logo kutu olarak gösterilir', () => {
    const html = renderPreview('{{Bilinmeyen}} {{SirketLogo}}', {})
    expect(html).toContain('{{Bilinmeyen}}')
    expect(html).toContain('[Şirket logosu]')
  })

  it('izin verilmeyen yer tutucuları bir kez listeler', () => {
    expect(unknownPlaceholders('{{Yil}} {{FaturaNo}} {{faturano}} {{X}}', ['Yil'])).toEqual([
      'FaturaNo',
      'X',
    ])
    expect(unknownPlaceholders('{{ yil }}', ['Yil'])).toEqual([])
  })

  it('alıcıları virgül, noktalı virgül ve boşlukla ayırır', () => {
    expect(splitRecipients(' a@b.com; c@d.com,  e@f.com ')).toEqual([
      'a@b.com',
      'c@d.com',
      'e@f.com',
    ])
    expect(isEmail('a@b.com')).toBe(true)
    expect(isEmail('a@b')).toBe(false)
  })
})
