import type { SvgIconComponent } from '@mui/icons-material'
import DashboardOutlined from '@mui/icons-material/DashboardOutlined'

export interface NavItem {
  label: string
  to: string
  icon: SvgIconComponent
  /** Sadece tam eşleşmede seçili görünsün (ör. /panel ana ekranı). */
  end?: boolean
}

/** Muhasebe yan menüsü. Her faz kendi ekranlarını buraya ekler. */
export const panelNavItems: NavItem[] = [
  { label: 'Ana ekran', to: '/panel', icon: DashboardOutlined, end: true },
]
