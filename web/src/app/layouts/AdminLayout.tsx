import BusinessOutlined from '@mui/icons-material/BusinessOutlined'
import { RequireAdmin, UserMenu } from '@/features/auth'
import { SideNavLayout } from './SideNavLayout'
import type { NavItem } from './navigation'

const adminNavItems: NavItem[] = [{ label: 'Şirketler', to: '/admin', icon: BusinessOutlined }]

/** /admin altındaki SystemAdmin ekranları. */
export default function AdminLayout() {
  return (
    <RequireAdmin>
      <SideNavLayout title="Mürekkep · Yönetim" navItems={adminNavItems} actions={<UserMenu />} />
    </RequireAdmin>
  )
}
