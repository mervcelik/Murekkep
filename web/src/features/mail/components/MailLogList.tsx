import { useState } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Card from '@mui/material/Card'
import CardContent from '@mui/material/CardContent'
import Chip from '@mui/material/Chip'
import Link from '@mui/material/Link'
import MenuItem from '@mui/material/MenuItem'
import Paper from '@mui/material/Paper'
import Skeleton from '@mui/material/Skeleton'
import Stack from '@mui/material/Stack'
import Table from '@mui/material/Table'
import TableBody from '@mui/material/TableBody'
import TableCell from '@mui/material/TableCell'
import TableContainer from '@mui/material/TableContainer'
import TableHead from '@mui/material/TableHead'
import TablePagination from '@mui/material/TablePagination'
import TableRow from '@mui/material/TableRow'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import useMediaQuery from '@mui/material/useMediaQuery'
import { useTheme } from '@mui/material/styles'
import { Link as RouterLink } from 'react-router'
import { getErrorMessage } from '@/shared/api/errors'
import { formatDateTime } from '@/shared/utils'
import { useGetMailLogsQuery } from '../api'
import { KIND_LABELS, STATUS_COLORS, STATUS_LABELS } from '../constants'
import type { MailKind, MailLog, MailStatus } from '../types'

interface MailLogListProps {
  /** Fatura veya cari ekranında o kayda ait gönderimler; filtre gösterilmez. */
  invoiceId?: string
  cariId?: string
  compact?: boolean
}

const subjectOf = (log: MailLog) => {
  if (log.kind === 'Invoice' && log.invoiceId && log.invoiceNo)
    return (
      <Link component={RouterLink} to={`/panel/faturalar/${log.invoiceId}`}>
        {log.invoiceNo}
      </Link>
    )
  if (log.kind === 'Statement' && log.cariId)
    return (
      <Link component={RouterLink} to={`/panel/cariler/${log.cariId}`}>
        {log.cariTitle ?? 'Cari'} · {log.year}
      </Link>
    )
  return null
}

function StatusChip({ log }: { log: MailLog }) {
  return (
    <Chip
      size="small"
      color={STATUS_COLORS[log.status]}
      label={STATUS_LABELS[log.status]}
      variant="outlined"
    />
  )
}

/** Gönderim geçmişi (alıcı, tarih, durum, hata). Masaüstünde tablo, küçük ekranda kart listesi. */
export function MailLogList({ invoiceId, cariId, compact = false }: MailLogListProps) {
  const theme = useTheme()
  const isDesktop = useMediaQuery(theme.breakpoints.up('md')) && !compact
  const [kind, setKind] = useState<MailKind | ''>('')
  const [status, setStatus] = useState<MailStatus | ''>('')
  const [page, setPage] = useState(0)
  const [pageSize, setPageSize] = useState(compact ? 5 : 20)
  const { data, isLoading, error } = useGetMailLogsQuery({
    ...(kind && { kind }),
    ...(status && { status }),
    ...(invoiceId && { invoiceId }),
    ...(cariId && { cariId }),
    page: page + 1,
    pageSize,
  })
  const filtered = !invoiceId && !cariId

  return (
    <Box>
      {filtered && (
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} sx={{ mb: 2 }}>
          <TextField
            select
            label="Tür"
            value={kind}
            onChange={(e) => {
              setKind(e.target.value as MailKind | '')
              setPage(0)
            }}
            sx={{ minWidth: 160 }}
          >
            <MenuItem value="">Tümü</MenuItem>
            {(Object.keys(KIND_LABELS) as MailKind[]).map((k) => (
              <MenuItem key={k} value={k}>
                {KIND_LABELS[k]}
              </MenuItem>
            ))}
          </TextField>
          <TextField
            select
            label="Durum"
            value={status}
            onChange={(e) => {
              setStatus(e.target.value as MailStatus | '')
              setPage(0)
            }}
            sx={{ minWidth: 180 }}
          >
            <MenuItem value="">Tümü</MenuItem>
            {(Object.keys(STATUS_LABELS) as MailStatus[]).map((s) => (
              <MenuItem key={s} value={s}>
                {STATUS_LABELS[s]}
              </MenuItem>
            ))}
          </TextField>
        </Stack>
      )}

      {isLoading && <Skeleton variant="rounded" height={160} />}
      {error && <Alert severity="error">{getErrorMessage(error)}</Alert>}
      {data && data.items.length === 0 && (
        <Typography color="text.secondary" variant="body2">
          Henüz gönderim yok.
        </Typography>
      )}

      {data && data.items.length > 0 && isDesktop && (
        <TableContainer component={Paper} variant="outlined">
          <Table size="small" aria-label="Gönderim geçmişi">
            <TableHead>
              <TableRow>
                <TableCell>Tarih</TableCell>
                <TableCell>Tür</TableCell>
                <TableCell>Kayıt</TableCell>
                <TableCell>Alıcılar</TableCell>
                <TableCell>Konu</TableCell>
                <TableCell>Durum</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {data.items.map((log) => (
                <TableRow key={log.id}>
                  <TableCell sx={{ whiteSpace: 'nowrap' }}>
                    {formatDateTime(log.createdAt)}
                  </TableCell>
                  <TableCell>{KIND_LABELS[log.kind]}</TableCell>
                  <TableCell>{subjectOf(log)}</TableCell>
                  <TableCell sx={{ wordBreak: 'break-all' }}>
                    {log.to.join(', ')}
                    {log.bccSelf && (
                      <Typography variant="caption" color="text.secondary">
                        {' '}
                        (+ gizli kopya)
                      </Typography>
                    )}
                  </TableCell>
                  <TableCell>{log.subject}</TableCell>
                  <TableCell>
                    <StatusChip log={log} />
                    {log.error && (
                      <Typography
                        variant="caption"
                        color="error"
                        sx={{ display: 'block', mt: 0.5, maxWidth: 260 }}
                      >
                        {log.error}
                      </Typography>
                    )}
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      )}

      {data && data.items.length > 0 && !isDesktop && (
        <Stack
          component="ul"
          aria-label="Gönderim geçmişi"
          spacing={1}
          sx={{ p: 0, m: 0, listStyle: 'none' }}
        >
          {data.items.map((log) => (
            <Card key={log.id} component="li" variant="outlined">
              <CardContent sx={{ '&:last-child': { pb: 2 } }}>
                <Stack
                  direction="row"
                  spacing={1}
                  sx={{ justifyContent: 'space-between', alignItems: 'center' }}
                >
                  <Typography variant="caption" color="text.secondary">
                    {formatDateTime(log.createdAt)} · {KIND_LABELS[log.kind]}
                  </Typography>
                  <StatusChip log={log} />
                </Stack>
                <Typography variant="body2" sx={{ mt: 0.5, fontWeight: 600 }}>
                  {log.subject}
                </Typography>
                <Typography variant="body2" color="text.secondary" sx={{ wordBreak: 'break-all' }}>
                  {log.to.join(', ')}
                </Typography>
                {subjectOf(log) && <Typography variant="body2">{subjectOf(log)}</Typography>}
                {log.error && (
                  <Typography variant="body2" color="error" sx={{ mt: 0.5 }}>
                    {log.error}
                  </Typography>
                )}
              </CardContent>
            </Card>
          ))}
        </Stack>
      )}

      {data && data.totalCount > pageSize && (
        <TablePagination
          component="div"
          count={data.totalCount}
          page={page}
          rowsPerPage={pageSize}
          rowsPerPageOptions={compact ? [5] : [20, 50, 100]}
          onPageChange={(_, p) => setPage(p)}
          onRowsPerPageChange={(e) => {
            setPageSize(Number(e.target.value))
            setPage(0)
          }}
          labelRowsPerPage="Sayfa başına"
          labelDisplayedRows={({ from, to, count }) => `${from}–${to} / ${count}`}
        />
      )}
    </Box>
  )
}
