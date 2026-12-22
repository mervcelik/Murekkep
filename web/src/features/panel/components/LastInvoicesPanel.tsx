import Box from '@mui/material/Box'
import Link from '@mui/material/Link'
import List from '@mui/material/List'
import ListItemButton from '@mui/material/ListItemButton'
import ListItemText from '@mui/material/ListItemText'
import Paper from '@mui/material/Paper'
import Skeleton from '@mui/material/Skeleton'
import Typography from '@mui/material/Typography'
import { Link as RouterLink } from 'react-router'
import { FATURALAR_PATH, faturaPath, invoiceTypeLabel } from '@/features/faturalar'
import { formatDate, formatMoney } from '@/shared/utils'
import type { DashboardInvoice } from '../types'

/** Son 5 fatura (tarih, sonra giriş sırasıyla en yeni önce). */
export function LastInvoicesPanel({ invoices }: { invoices?: DashboardInvoice[] }) {
  return (
    <Paper
      variant="outlined"
      sx={{ p: 2, height: '100%' }}
      component="section"
      aria-labelledby="son-faturalar"
    >
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'baseline', mb: 1 }}>
        <Typography id="son-faturalar" variant="subtitle1" component="h2">
          Son faturalar
        </Typography>
        <Link component={RouterLink} to={FATURALAR_PATH} variant="body2">
          Tümü
        </Link>
      </Box>
      {!invoices ? (
        <>
          <Skeleton height={40} />
          <Skeleton height={40} />
        </>
      ) : invoices.length === 0 ? (
        <Typography color="text.secondary" variant="body2">
          Henüz fatura yok.
        </Typography>
      ) : (
        <List dense disablePadding aria-label="Son faturalar">
          {invoices.map((invoice) => (
            <ListItemButton
              key={invoice.id}
              component={RouterLink}
              to={faturaPath(invoice.id)}
              sx={{ px: 1, gap: 1 }}
            >
              <ListItemText
                primary={invoice.cariTitle}
                secondary={`${invoice.invoiceNo} · ${formatDate(invoice.invoiceDate)} · ${invoiceTypeLabel(invoice.direction, invoice.kind)}`}
                slotProps={{ primary: { sx: { wordBreak: 'break-word' } } }}
              />
              <Typography variant="body2" sx={{ fontWeight: 600, whiteSpace: 'nowrap' }}>
                {formatMoney(invoice.grandTotal)}
              </Typography>
            </ListItemButton>
          ))}
        </List>
      )}
    </Paper>
  )
}
