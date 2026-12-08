import AdminPanelSettingsOutlined from '@mui/icons-material/AdminPanelSettingsOutlined'
import { SideNavLayout } from './SideNavLayout'
import type { NavItem } from './navigation'

const adminNavItems: NavItem[] = [
  { label: 'Şirketler', to: '/admin', icon: AdminPanelSettingsOutlined, end: true },
]

/** /admin altındaki SystemAdmin ekranlarının iskeleti. Yetki kontrolü (RequireAdmin) Faz 1'de. */
export default function AdminLayout() {
  return <SideNavLayout title="Mürekkep · Yönetim" navItems={adminNavItems} />
}
