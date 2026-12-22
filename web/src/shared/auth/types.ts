export type Role = 'CompanyUser' | 'SystemAdmin'

export interface CompanySummary {
  id: string
  title: string
}

/** `GET /auth/me` ve giriş yanıtındaki kullanıcı. */
export interface CurrentUser {
  id: string
  fullName: string
  email: string
  role: Role
  mustChangePassword: boolean
  company: CompanySummary | null
}

/** Giriş/yenileme yanıtı. Web'de refresh token httpOnly cookie'dedir, gövdede gelmez. */
export interface AuthResponse {
  accessToken: string
  accessTokenExpiresAt: string
  user: CurrentUser
}
