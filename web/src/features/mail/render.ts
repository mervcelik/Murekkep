import { PLACEHOLDER_LABELS } from './constants'

const PLACEHOLDER = /\{\{\s*([A-Za-z]+)\s*\}\}/g

const escapeHtml = (value: string) =>
  value
    .replaceAll('&', '&amp;')
    .replaceAll('<', '&lt;')
    .replaceAll('>', '&gt;')
    .replaceAll('"', '&quot;')
    .replaceAll("'", '&#39;')

/**
 * Önizleme: yer tutucular örnek değerlerle (HTML-encode) doldurulur; logo kutu olarak gösterilir.
 * Sunucudaki şablon motoruyla aynı kural (02-MIMARI.md §10).
 */
export function renderPreview(html: string, values: Record<string, string>): string {
  return html.replace(PLACEHOLDER, (match, name: string) => {
    const key = Object.keys(values).find((k) => k.toLowerCase() === name.toLowerCase())
    if (name.toLowerCase() === 'sirketlogo') return '<span class="logo-yeri">[Şirket logosu]</span>'
    return key ? escapeHtml(values[key] ?? '') : match
  })
}

/** Metindeki, izin verilenler dışındaki yer tutucular. */
export function unknownPlaceholders(text: string, allowed: readonly string[]): string[] {
  const set = new Set(allowed.map((a) => a.toLowerCase()))
  const unknown = new Map<string, string>()
  for (const m of text.matchAll(PLACEHOLDER)) {
    const name = m[1] ?? ''
    const key = name.toLowerCase()
    if (!set.has(key) && !unknown.has(key)) unknown.set(key, name)
  }
  return [...unknown.values()]
}

export const placeholderToken = (name: string) => `{{${name}}}`

export const placeholderLabel = (name: string) => PLACEHOLDER_LABELS[name] ?? name

/** Basit e-posta kontrolü (sunucu ayrıca doğrular). */
export const isEmail = (value: string) => /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value.trim())

/** Alıcıları virgül, noktalı virgül veya boşlukla ayırır. */
export const splitRecipients = (value: string) =>
  value
    .split(/[,;\s]+/)
    .map((v) => v.trim())
    .filter(Boolean)
