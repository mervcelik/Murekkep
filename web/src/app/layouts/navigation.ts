import type { SvgIconComponent } from '@mui/icons-material'
import AutorenewOutlined from '@mui/icons-material/AutorenewOutlined'
import BusinessOutlined from '@mui/icons-material/BusinessOutlined'
import AssessmentOutlined from '@mui/icons-material/AssessmentOutlined'
import DashboardOutlined from '@mui/icons-material/DashboardOutlined'
import MailOutlined from '@mui/icons-material/MailOutlined'
import PeopleAltOutlined from '@mui/icons-material/PeopleAltOutlined'
import PriceCheckOutlined from '@mui/icons-material/PriceCheckOutlined'
import ReceiptLongOutlined from '@mui/icons-material/ReceiptLongOutlined'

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
  { label: 'Cariler', to: '/panel/cariler', icon: PeopleAltOutlined },
  { label: 'Faturalar', to: '/panel/faturalar', icon: ReceiptLongOutlined },
  { label: 'Raporlar', to: '/panel/raporlar', icon: AssessmentOutlined },
  { label: 'Birim fiyat', to: '/panel/birim-fiyat', icon: PriceCheckOutlined },
  { label: 'Devir', to: '/panel/devir', icon: AutorenewOutlined },
  { label: 'Mail', to: '/panel/mail', icon: MailOutlined },
  { label: 'Şirket bilgileri', to: '/panel/sirket', icon: BusinessOutlined },
]
