import { useEffect, useState } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Grid from '@mui/material/Grid'
import Snackbar from '@mui/material/Snackbar'
import Tooltip from '@mui/material/Tooltip'
import Typography from '@mui/material/Typography'
import AddCardOutlined from '@mui/icons-material/AddCardOutlined'
import PaymentsOutlined from '@mui/icons-material/PaymentsOutlined'
import PersonAddAlt1Outlined from '@mui/icons-material/PersonAddAlt1Outlined'
import PostAddOutlined from '@mui/icons-material/PostAddOutlined'
import UploadFileOutlined from '@mui/icons-material/UploadFileOutlined'
import type { SvgIconComponent } from '@mui/icons-material'
import { useSelector } from 'react-redux'
import { Link as RouterLink, useLocation } from 'react-router'
import { XML_YUKLE_PATH } from '@/features/aktarim'
import { CarryOverReminder } from '@/features/devir'
import { cariBalanceLink, invoiceReportLink } from '@/features/raporlar'
import { getErrorMessage } from '@/shared/api/errors'
import { formatMoney } from '@/shared/utils'
import { useGetDashboardSummaryQuery } from '../api'
import { DuePanel } from '../components/DuePanel'
import { LastInvoicesPanel } from '../components/LastInvoicesPanel'
import { SummaryCard } from '../components/SummaryCard'
import {
  TransactionFormDialog,
  type ManualTransactionType,
  type TransactionDialogState,
} from '@/features/hareketler'

interface QuickAction {
  label: string
  icon: SvgIconComponent
  phase: string
  /** Ekran hazırsa bağlantı; yoksa buton pasif görünür. */
  to?: string
  /** Bağlantı yerine hareket penceresi açılır (cari pencerede seçilir). */
  transaction?: ManualTransactionType
}

/** Hızlı işlemler (01-PROJE-TANIMI.md §3.2). İlgili ekranlar geldikçe bağlanır. */
const quickActions: QuickAction[] = [
  { label: 'Fatura ekle', icon: PostAddOutlined, phase: 'Faturalar', to: '/panel/faturalar/yeni' },
  { label: 'XML yükle', icon: UploadFileOutlined, phase: 'Hızlı ekleme', to: XML_YUKLE_PATH },
  { label: 'Tahsilat', icon: AddCardOutlined, phase: 'Hareketler', transaction: 'Collection' },
  { label: 'Ödeme', icon: PaymentsOutlined, phase: 'Hareketler', transaction: 'Payment' },
  {
    label: 'Cari ekle',
    icon: PersonAddAlt1Outlined,
    phase: 'Cari kartlar',
    to: '/panel/cariler?yeni=1',
  },
]

interface StateWithUser {
  auth: { user: { fullName: string; company: { title: string } | null } | null }
}

/** Muhasebe ana ekranı (01-PROJE-TANIMI.md §3.2): hızlı işlemler, özet kartları, vadeler, son faturalar. */
export default function PanelPage() {
  const user = useSelector((s: StateWithUser) => s.auth.user)
  const location = useLocation()
  const passwordChanged = (location.state as { passwordChanged?: boolean } | null)?.passwordChanged
  const [dialog, setDialog] = useState<TransactionDialogState | null>(null)
  const [message, setMessage] = useState<string | null>(null)
  const { data: summary, error } = useGetDashboardSummaryQuery()

  useEffect(() => {
    document.title = 'Ana ekran — Mürekkep'
  }, [])

  return (
    <>
      <Box sx={{ mb: 3 }}>
        <Typography variant="h5" component="h1">
          Ana ekran
        </Typography>
        {user && (
          <Typography color="text.secondary" variant="body2">
            {user.company?.title} · Hoş geldiniz, {user.fullName}
          </Typography>
        )}
      </Box>

      {passwordChanged && (
        <Alert severity="success" sx={{ mb: 3 }}>
          Şifreniz değiştirildi.
        </Alert>
      )}

      <CarryOverReminder />

      <Box component="section" aria-labelledby="hizli-islemler" sx={{ mb: 4 }}>
        <Typography id="hizli-islemler" variant="subtitle1" component="h2" sx={{ mb: 1.5 }}>
          Hızlı işlemler
        </Typography>
        <Box
          sx={{
            display: 'grid',
            gap: 1.5,
            gridTemplateColumns: { xs: '1fr 1fr', sm: 'repeat(3, 1fr)', lg: 'repeat(5, 1fr)' },
          }}
        >
          {quickActions.map(({ label, icon: Icon, phase, to, transaction }) =>
            transaction ? (
              <Button
                key={label}
                onClick={() => setDialog({ mode: 'create', type: transaction })}
                fullWidth
                variant="outlined"
                startIcon={<Icon />}
                sx={{ py: 1.5, justifyContent: 'flex-start' }}
              >
                {label}
              </Button>
            ) : to ? (
              <Button
                key={label}
                component={RouterLink}
                to={to}
                fullWidth
                variant="outlined"
                startIcon={<Icon />}
                sx={{ py: 1.5, justifyContent: 'flex-start' }}
              >
                {label}
              </Button>
            ) : (
              <Tooltip key={label} title={`${phase} ekranıyla birlikte açılacak`}>
                <span>
                  <Button
                    fullWidth
                    variant="outlined"
                    startIcon={<Icon />}
                    disabled
                    sx={{ py: 1.5, justifyContent: 'flex-start' }}
                  >
                    {label}
                  </Button>
                </span>
              </Tooltip>
            ),
          )}
        </Box>
      </Box>

      <Box component="section" aria-labelledby="ozet" sx={{ mb: 4 }}>
        <Typography id="ozet" variant="subtitle1" component="h2" sx={{ mb: 1.5 }}>
          Özet
        </Typography>
        {error && (
          <Alert severity="error" sx={{ mb: 2 }}>
            {getErrorMessage(error)}
          </Alert>
        )}
        <Grid container spacing={2}>
          <Grid size={{ xs: 12, sm: 6, lg: 3 }}>
            <SummaryCard
              title="Toplam alacak"
              value={summary && formatMoney(summary.totalReceivable)}
              hint="Borçlu carilerin bakiyeleri"
              to={cariBalanceLink({ side: 'Debit' })}
              linkLabel="Toplam alacak: cari bakiye listesi"
            />
          </Grid>
          <Grid size={{ xs: 12, sm: 6, lg: 3 }}>
            <SummaryCard
              title="Toplam borç"
              value={summary && formatMoney(summary.totalPayable)}
              hint="Alacaklı carilerin bakiyeleri"
              to={cariBalanceLink({ side: 'Credit' })}
              linkLabel="Toplam borç: cari bakiye listesi"
            />
          </Grid>
          {(
            [
              ['Sales', 'Bu ay satış', summary?.monthSales],
              ['Purchase', 'Bu ay alış', summary?.monthPurchases],
            ] as const
          ).map(([direction, title, split]) => (
            <Grid key={direction} size={{ xs: 12, sm: 6, lg: 3 }}>
              <SummaryCard
                title={title}
                value={split && formatMoney(split.net)}
                detail={
                  split && (
                    <>
                      KDV dahil {formatMoney(split.gross)} · KDV {formatMoney(split.vat)}
                    </>
                  )
                }
                hint="KDV hariç, iadeler düşülmüş"
                to={invoiceReportLink({
                  direction,
                  from: summary?.monthStart,
                  to: summary?.monthEnd,
                })}
                linkLabel={`${title}: fatura listesi`}
              />
            </Grid>
          ))}
        </Grid>
      </Box>

      <Grid container spacing={2}>
        <Grid size={{ xs: 12, md: 6 }}>
          <DuePanel upcoming={summary?.upcoming} overdue={summary?.overdue} />
        </Grid>
        <Grid size={{ xs: 12, md: 6 }}>
          <LastInvoicesPanel invoices={summary?.lastInvoices} />
        </Grid>
      </Grid>

      <TransactionFormDialog state={dialog} onClose={() => setDialog(null)} onDone={setMessage} />
      <Snackbar
        open={message !== null}
        autoHideDuration={4000}
        onClose={() => setMessage(null)}
        message={message ?? ''}
      />
    </>
  )
}
