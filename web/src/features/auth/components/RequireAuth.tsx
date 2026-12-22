import { useEffect, type ReactNode } from 'react'
import Box from '@mui/material/Box'
import CircularProgress from '@mui/material/CircularProgress'
import { Navigate, useLocation } from 'react-router'
import { useAppSelector } from '@/app/hooks'
import { useRestoreSessionMutation } from '@/shared/api/baseApi'
import { selectAuth } from '@/shared/auth/slice'
import type { Role } from '@/shared/auth/types'
import { CHANGE_PASSWORD_PATH, homePathFor, LOGIN_PATH } from '../homePath'

interface RequireAuthProps {
  children: ReactNode
  /** Verilmezse sadece oturum aranır (ör. şifre değiştir sayfası). */
  role?: Role
  /** Şifre değiştirme zorunluluğu olan kullanıcıyı da içeri al (şifre değiştir sayfası). */
  allowPasswordChange?: boolean
}

export function SessionLoading() {
  return (
    <Box
      role="progressbar"
      aria-label="Oturum kontrol ediliyor"
      sx={{ minHeight: '60vh', display: 'grid', placeItems: 'center' }}
    >
      <CircularProgress />
    </Box>
  )
}

/**
 * Korunan sayfalar. Sayfa yenilendiyse önce sessiz oturum yenileme (cookie) denenir.
 * Oturum yoksa `/giris`'e gider ve girişten sonra bu sayfaya döner. Yanlış roldeki kullanıcı kendi
 * ana sayfasına, şifresini değiştirmesi gereken kullanıcı şifre değiştirme sayfasına yönlenir (K-051).
 */
export function RequireAuth({ children, role, allowPasswordChange = false }: RequireAuthProps) {
  const { status, user } = useAppSelector(selectAuth)
  const location = useLocation()
  const [restore] = useRestoreSessionMutation()

  useEffect(() => {
    if (status === 'unknown') void restore()
  }, [status, restore])

  if (status === 'unknown') return <SessionLoading />

  if (status === 'anonymous' || !user) {
    const from = `${location.pathname}${location.search}`
    return <Navigate to={LOGIN_PATH} replace state={{ from }} />
  }

  if (user.mustChangePassword && !allowPasswordChange) {
    return <Navigate to={CHANGE_PASSWORD_PATH} replace />
  }

  if (role && user.role !== role) return <Navigate to={homePathFor(user)} replace />

  return children
}

export function RequireCompanyUser({ children }: { children: ReactNode }) {
  return <RequireAuth role="CompanyUser">{children}</RequireAuth>
}

export function RequireAdmin({ children }: { children: ReactNode }) {
  return <RequireAuth role="SystemAdmin">{children}</RequireAuth>
}
