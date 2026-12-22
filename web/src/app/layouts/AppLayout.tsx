import { RequireCompanyUser, UserMenu } from '@/features/auth'
import { SideNavLayout } from './SideNavLayout'
import { panelNavItems } from './navigation'

/** /panel altındaki muhasebe ekranları: sadece şirket kullanıcıları. */
export default function AppLayout() {
  return (
    <RequireCompanyUser>
      <SideNavLayout title="Mürekkep" navItems={panelNavItems} actions={<UserMenu />} />
    </RequireCompanyUser>
  )
}
