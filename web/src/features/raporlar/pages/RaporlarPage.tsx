import { useEffect } from 'react'
import Card from '@mui/material/Card'
import CardActionArea from '@mui/material/CardActionArea'
import CardContent from '@mui/material/CardContent'
import Grid from '@mui/material/Grid'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import AccountBalanceWalletOutlined from '@mui/icons-material/AccountBalanceWalletOutlined'
import CalendarMonthOutlined from '@mui/icons-material/CalendarMonthOutlined'
import EventOutlined from '@mui/icons-material/EventOutlined'
import PercentOutlined from '@mui/icons-material/PercentOutlined'
import PriceCheckOutlined from '@mui/icons-material/PriceCheckOutlined'
import ReceiptLongOutlined from '@mui/icons-material/ReceiptLongOutlined'
import SummarizeOutlined from '@mui/icons-material/SummarizeOutlined'
import type { SvgIconComponent } from '@mui/icons-material'
import { Link as RouterLink } from 'react-router'
import { PageHeader } from '@/shared/components/PageHeader'
import { reportPaths } from '../filters'

const reports: { title: string; description: string; to: string; icon: SvgIconComponent }[] = [
  {
    title: 'Cari ekstre',
    description: 'Bir carinin yıllık hesap hareketleri, devir ve yürüyen bakiye.',
    to: reportPaths.ekstre,
    icon: SummarizeOutlined,
  },
  {
    title: 'Cari bakiye listesi',
    description: 'Belirli bir tarih itibarıyla borçlu ve alacaklı cariler.',
    to: reportPaths.cariBakiye,
    icon: AccountBalanceWalletOutlined,
  },
  {
    title: 'Fatura listesi',
    description: 'Tarih aralığında satış veya alış faturaları, toplamlarla.',
    to: reportPaths.faturalar,
    icon: ReceiptLongOutlined,
  },
  {
    title: 'Aylık alış/satış özeti',
    description: 'Yılın her ayı için KDV hariç, KDV ve KDV dahil tutarlar.',
    to: reportPaths.aylik,
    icon: CalendarMonthOutlined,
  },
  {
    title: 'KDV özeti',
    description: 'Orana göre matrah ve KDV; alış ve satış ayrı.',
    to: reportPaths.kdv,
    icon: PercentOutlined,
  },
  {
    title: 'Vade raporu',
    description: 'Vadesi yaklaşan ve geçen fatura, çek ve senetler.',
    to: reportPaths.vade,
    icon: EventOutlined,
  },
  {
    title: 'Birim fiyat arama',
    description: 'Bir ürün veya hizmeti hangi fiyata aldınız ya da sattınız?',
    to: reportPaths.birimFiyat,
    icon: PriceCheckOutlined,
  },
]

/** Rapor menüsü (01-PROJE-TANIMI.md §9, K-070). */
export default function RaporlarPage() {
  useEffect(() => {
    document.title = 'Raporlar — Mürekkep'
  }, [])

  return (
    <>
      <PageHeader
        title="Raporlar"
        subtitle="Tüm raporlar Excel'e aktarılabilir. Tutarlar TL'dir; iade faturaları düşülür."
      />
      <Grid container spacing={2} component="nav" aria-label="Rapor listesi">
        {reports.map(({ title, description, to, icon: Icon }) => (
          <Grid key={to} size={{ xs: 12, sm: 6, lg: 4 }}>
            <Card variant="outlined" sx={{ height: '100%' }}>
              <CardActionArea component={RouterLink} to={to} sx={{ height: '100%' }}>
                <CardContent>
                  <Stack direction="row" spacing={1.5} sx={{ alignItems: 'center', mb: 1 }}>
                    <Icon color="secondary" />
                    <Typography variant="subtitle1" component="h2" sx={{ fontWeight: 600 }}>
                      {title}
                    </Typography>
                  </Stack>
                  <Typography variant="body2" color="text.secondary">
                    {description}
                  </Typography>
                </CardContent>
              </CardActionArea>
            </Card>
          </Grid>
        ))}
      </Grid>
    </>
  )
}
