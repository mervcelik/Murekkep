import Box from '@mui/material/Box'
import Link from '@mui/material/Link'
import List from '@mui/material/List'
import ListItemButton from '@mui/material/ListItemButton'
import ListItemText from '@mui/material/ListItemText'
import Paper from '@mui/material/Paper'
import Skeleton from '@mui/material/Skeleton'
import Typography from '@mui/material/Typography'
import { Link as RouterLink } from 'react-router'
import { cariPath } from '@/features/cariler'
import { faturaPath } from '@/features/faturalar'
import { TRANSACTION_TYPE_LABELS } from '@/features/hareketler'
import { DueDaysChip, dueReportLink } from '@/features/raporlar'
import { formatDate, formatMoney } from '@/shared/utils'
import type { DashboardDueList } from '../types'

const typeLabel = (type: string) =>
  TRANSACTION_TYPE_LABELS[type as keyof typeof TRANSACTION_TYPE_LABELS] ?? type

function DueItems({ list, label }: { list: DashboardDueList; label: string }) {
  return (
    <List dense disablePadding aria-label={label}>
      {list.items.map((item) => (
        <ListItemButton
          key={item.transactionId}
          component={RouterLink}
          to={item.sourceType === 'Invoice' ? faturaPath(item.sourceId) : cariPath(item.cariId)}
          sx={{ px: 1, gap: 1 }}
        >
          <ListItemText
            primary={item.cariTitle}
            secondary={`${typeLabel(item.type)}${item.documentNo ? ` · ${item.documentNo}` : ''} · ${formatDate(item.dueDate)}`}
            slotProps={{ primary: { sx: { wordBreak: 'break-word' } } }}
          />
          <Box sx={{ textAlign: 'right', flexShrink: 0 }}>
            <Typography variant="body2" sx={{ fontWeight: 600, whiteSpace: 'nowrap' }}>
              {item.side === 'Payable' ? '−' : ''}
              {formatMoney(item.amount)}
            </Typography>
            <DueDaysChip days={item.daysLeft} />
          </Box>
        </ListItemButton>
      ))}
    </List>
  )
}

/** Vadesi yaklaşanlar (bugün dahil 7 gün) ve son 30 günde vadesi geçenler (K-073). */
export function DuePanel({
  upcoming,
  overdue,
}: {
  upcoming?: DashboardDueList
  overdue?: DashboardDueList
}) {
  return (
    <Paper
      variant="outlined"
      sx={{ p: 2, height: '100%' }}
      component="section"
      aria-labelledby="vade-baslik"
    >
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'baseline', mb: 1 }}>
        <Typography id="vade-baslik" variant="subtitle1" component="h2">
          Vadesi yaklaşanlar
        </Typography>
        {upcoming && (
          <Link
            component={RouterLink}
            to={dueReportLink({ from: upcoming.from, to: upcoming.to })}
            variant="body2"
          >
            Vade raporu
          </Link>
        )}
      </Box>
      {!upcoming || !overdue ? (
        <>
          <Skeleton height={40} />
          <Skeleton height={40} />
        </>
      ) : (
        <>
          {upcoming.count === 0 ? (
            <Typography color="text.secondary" variant="body2">
              Önümüzdeki 7 gün içinde vadesi gelen fatura, çek veya senet yok.
            </Typography>
          ) : (
            <>
              <DueItems list={upcoming} label="Vadesi yaklaşanlar" />
              {upcoming.count > upcoming.items.length && (
                <Typography variant="caption" color="text.secondary">
                  {upcoming.count} kayıttan {upcoming.items.length} tanesi gösteriliyor.
                </Typography>
              )}
            </>
          )}
          {overdue.count > 0 && (
            <Box sx={{ mt: 2 }}>
              <Box
                sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'baseline' }}
              >
                <Typography variant="subtitle2" component="h3" color="error">
                  Vadesi geçenler (son 30 gün) · {overdue.count}
                </Typography>
                <Link
                  component={RouterLink}
                  to={dueReportLink({ from: overdue.from, to: overdue.to })}
                  variant="body2"
                  color="error"
                >
                  Tümü
                </Link>
              </Box>
              <DueItems list={overdue} label="Vadesi geçenler" />
            </Box>
          )}
        </>
      )}
    </Paper>
  )
}
