import type { AuthResponse, CurrentUser } from '@/shared/auth/types'

export const companyUser: CurrentUser = {
  id: 'u-1',
  fullName: 'Ayşe Yılmaz',
  email: 'ayse@ornek.com',
  role: 'CompanyUser',
  mustChangePassword: false,
  company: { id: 'c-1', title: 'Örnek Ticaret A.Ş.' },
}

export const systemAdmin: CurrentUser = {
  id: 'a-1',
  fullName: 'Sistem Yöneticisi',
  email: 'admin@ornek.com',
  role: 'SystemAdmin',
  mustChangePassword: false,
  company: null,
}

/** Test oturumu (giriş/yenileme yanıtı biçiminde). */
export function makeSession(
  user: CurrentUser = companyUser,
  accessToken = 'test-access-token',
): AuthResponse {
  return {
    accessToken,
    accessTokenExpiresAt: new Date(Date.now() + 15 * 60_000).toISOString(),
    user,
  }
}
