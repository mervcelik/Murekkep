import { SideNavLayout } from './SideNavLayout'
import { panelNavItems } from './navigation'

/** /panel altındaki muhasebe ekranlarının iskeleti. Yetki kontrolü (RequireAuth) Faz 1'de. */
export default function AppLayout() {
  return <SideNavLayout title="Mürekkep" navItems={panelNavItems} />
}
