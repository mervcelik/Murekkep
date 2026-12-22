import { RequireAuth } from '@/features/auth'
import AuthLayout from './AuthLayout'

/** Şifre değiştir: oturum gerekir; şifre değiştirme zorunluluğu olan kullanıcı da girer (K-051). */
export default function ChangePasswordLayout() {
  return (
    <RequireAuth allowPasswordChange>
      <AuthLayout />
    </RequireAuth>
  )
}
