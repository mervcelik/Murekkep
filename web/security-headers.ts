/**
 * Arayüzün güvenlik başlıkları. `vite preview` (E2E) bunları gönderir; yayındaki web sunucusu da aynılarını
 * göndermelidir (02-MIMARI.md §3).
 *
 * - `style-src 'unsafe-inline'`: MUI/Emotion ve TipTap stilleri çalışırken `<style>` olarak ekler.
 * - `blob:`: yetkili istekle indirilen logo ve PDF'ler tarayıcıda blob adresiyle gösterilir.
 */
export const securityHeaders: Record<string, string> = {
  'Content-Security-Policy': [
    "default-src 'self'",
    "script-src 'self'",
    "style-src 'self' 'unsafe-inline'",
    "img-src 'self' data: blob:",
    "font-src 'self' data:",
    "connect-src 'self'",
    "object-src 'self' blob:",
    "frame-src 'self' blob:",
    "frame-ancestors 'none'",
    "base-uri 'self'",
    "form-action 'self'",
  ].join('; '),
  'X-Content-Type-Options': 'nosniff',
  'X-Frame-Options': 'DENY',
  'Referrer-Policy': 'strict-origin-when-cross-origin',
  'Cross-Origin-Opener-Policy': 'same-origin',
  'Cross-Origin-Resource-Policy': 'same-origin',
  'Permissions-Policy': 'camera=(), microphone=(), geolocation=(), payment=()',
}
