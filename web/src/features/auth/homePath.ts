import type { CurrentUser } from '@/shared/auth/types'

export const LOGIN_PATH = '/giris'
export const CHANGE_PASSWORD_PATH = '/sifre-degistir'

/** Girişten sonra rolüne göre ana sayfa: SystemAdmin → /admin, şirket kullanıcısı → /panel. */
export function homePathFor(user: Pick<CurrentUser, 'role'>): string {
  return user.role === 'SystemAdmin' ? '/admin' : '/panel'
}

/** Girişten önce gelinmek istenen sayfa bu rol için uygunsa ona, değilse rol ana sayfasına dön. */
export function redirectAfterLogin(user: Pick<CurrentUser, 'role'>, from?: string | null): string {
  const home = homePathFor(user)
  if (from && (from === home || from.startsWith(`${home}/`))) return from
  return home
}
