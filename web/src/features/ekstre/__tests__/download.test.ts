import { describe, expect, it } from 'vitest'
import { fileNameFromDisposition } from '@/shared/utils'

describe('fileNameFromDisposition', () => {
  it('UTF-8 filename* önceliklidir (Türkçe ad)', () => {
    expect(
      fileNameFromDisposition(
        "attachment; filename=Ekstre.pdf; filename*=UTF-8''Ekstre-2026-%C3%87a%C4%9F.pdf",
        'x.pdf',
      ),
    ).toBe('Ekstre-2026-Çağ.pdf')
  })

  it('filename* yoksa düz ad, tırnaklar atılır', () => {
    expect(fileNameFromDisposition('attachment; filename="Ekstreler-2026.zip"', 'x')).toBe(
      'Ekstreler-2026.zip',
    )
  })

  it('başlık yoksa ya da bozuksa yedek ad', () => {
    expect(fileNameFromDisposition(null, 'yedek.pdf')).toBe('yedek.pdf')
    expect(fileNameFromDisposition('attachment', 'yedek.pdf')).toBe('yedek.pdf')
    expect(fileNameFromDisposition("attachment; filename*=UTF-8''%E0%A4%A", 'yedek.pdf')).toBe(
      'yedek.pdf',
    )
  })
})
