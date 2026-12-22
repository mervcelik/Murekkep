import { useState } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import ButtonBase from '@mui/material/ButtonBase'
import LinearProgress from '@mui/material/LinearProgress'
import Link from '@mui/material/Link'
import Snackbar from '@mui/material/Snackbar'
import Stack from '@mui/material/Stack'
import Table from '@mui/material/Table'
import TableBody from '@mui/material/TableBody'
import TableCell from '@mui/material/TableCell'
import TableContainer from '@mui/material/TableContainer'
import TableHead from '@mui/material/TableHead'
import TablePagination from '@mui/material/TablePagination'
import TableRow from '@mui/material/TableRow'
import Typography from '@mui/material/Typography'
import useMediaQuery from '@mui/material/useMediaQuery'
import { useTheme } from '@mui/material/styles'
import AddCardOutlined from '@mui/icons-material/AddCardOutlined'
import AddOutlined from '@mui/icons-material/AddOutlined'
import PaymentsOutlined from '@mui/icons-material/PaymentsOutlined'
import { Link as RouterLink } from 'react-router'
import type { CariOption } from '@/features/cariler'
import { faturaPath, yeniFaturaPath } from '@/features/faturalar'
import { getErrorMessage } from '@/shared/api/errors'
import { formatDate, formatMoney } from '@/shared/utils'
import { useGetCariTransactionsQuery } from '../api'
import { formatBalance } from '../balance'
import { PAYMENT_METHOD_LABELS, TRANSACTION_TYPE_LABELS } from '../constants'
import type { CariTransactionListItem } from '../types'
import { TransactionFormDialog, type TransactionDialogState } from './TransactionFormDialog'

/** "Tahsilat · Nakit", "Alınan çek · CEK-001". */
function typeText(t: CariTransactionListItem) {
  const detail = t.paymentMethod ? PAYMENT_METHOD_LABELS[t.paymentMethod] : t.instrumentNumber
  return detail ? `${TRANSACTION_TYPE_LABELS[t.type]} · ${detail}` : TRANSACTION_TYPE_LABELS[t.type]
}

function DocumentLink({ t }: { t: CariTransactionListItem }) {
  const text = t.documentNo ?? '—'
  return t.sourceType === 'Invoice' ? (
    <Link component={RouterLink} to={faturaPath(t.sourceId)} onClick={(e) => e.stopPropagation()}>
      {text}
    </Link>
  ) : (
    <>{text}</>
  )
}

interface CariTransactionsPanelProps {
  cari: CariOption
  /** Pasif caride yeni hareket düğmeleri gizlenir; mevcut hareketler düzenlenebilir. */
  canAdd: boolean
}

/**
 * Carinin hesap hareketleri: en yeni üstte (açıklama sadece elle girilenlerde; fatura açıklaması türle aynıdır), Borç/Alacak ve yürüyen bakiye (B/A). Elle girilen hareket satırına
 * tıklayınca düzenleme açılır; fatura hareketi faturaya gider.
 */
export function CariTransactionsPanel({ cari, canAdd }: CariTransactionsPanelProps) {
  const theme = useTheme()
  const isDesktop = useMediaQuery(theme.breakpoints.up('md'))
  const [page, setPage] = useState(0)
  const [pageSize, setPageSize] = useState(50)
  const [dialog, setDialog] = useState<TransactionDialogState | null>(null)
  const [message, setMessage] = useState<string | null>(null)
  const { data, isFetching, error } = useGetCariTransactionsQuery({
    cariId: cari.id,
    page: page + 1,
    pageSize,
    descending: true,
  })

  const openRow = (t: CariTransactionListItem) => {
    if (t.sourceType === 'Manual') setDialog({ mode: 'edit', id: t.id, cari })
  }

  return (
    <Box>
      {canAdd && (
        <Stack direction="row" spacing={1} sx={{ p: 2, pb: 1, flexWrap: 'wrap', rowGap: 1 }}>
          <Button
            size="small"
            variant="contained"
            startIcon={<AddCardOutlined />}
            onClick={() => setDialog({ mode: 'create', type: 'Collection', cari })}
          >
            Tahsilat al
          </Button>
          <Button
            size="small"
            variant="contained"
            startIcon={<PaymentsOutlined />}
            onClick={() => setDialog({ mode: 'create', type: 'Payment', cari })}
          >
            Ödeme yap
          </Button>
          <Button
            size="small"
            variant="outlined"
            startIcon={<AddOutlined />}
            onClick={() => setDialog({ mode: 'create', type: 'ReceivedCheque', cari })}
          >
            Çek / senet / dekont
          </Button>
          <Button
            size="small"
            variant="outlined"
            startIcon={<AddOutlined />}
            component={RouterLink}
            to={yeniFaturaPath('Sales', cari.id)}
          >
            Satış faturası
          </Button>
          <Button
            size="small"
            variant="outlined"
            startIcon={<AddOutlined />}
            component={RouterLink}
            to={yeniFaturaPath('Purchase', cari.id)}
          >
            Alış faturası
          </Button>
        </Stack>
      )}
      {isFetching && <LinearProgress />}
      {error && (
        <Alert severity="error" sx={{ m: 2 }}>
          {getErrorMessage(error)}
        </Alert>
      )}
      {data && data.items.length === 0 && (
        <Typography color="text.secondary" sx={{ p: 3 }}>
          Bu carinin henüz hareketi yok.
        </Typography>
      )}
      {data && data.items.length > 0 && isDesktop && (
        <TableContainer>
          <Table size="small" aria-label="Cari hareketleri">
            <TableHead>
              <TableRow>
                <TableCell>Tarih</TableCell>
                <TableCell>Belge no</TableCell>
                <TableCell>İşlem</TableCell>
                <TableCell>Açıklama</TableCell>
                <TableCell>Vade</TableCell>
                <TableCell align="right">Borç</TableCell>
                <TableCell align="right">Alacak</TableCell>
                <TableCell align="right">Bakiye</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {data.items.map((t) => (
                <TableRow
                  key={t.id}
                  hover={t.sourceType === 'Manual'}
                  onClick={() => openRow(t)}
                  sx={{ cursor: t.sourceType === 'Manual' ? 'pointer' : undefined }}
                >
                  <TableCell sx={{ whiteSpace: 'nowrap' }}>{formatDate(t.date)}</TableCell>
                  <TableCell>
                    <DocumentLink t={t} />
                  </TableCell>
                  <TableCell>{typeText(t)}</TableCell>
                  <TableCell
                    sx={{
                      maxWidth: 240,
                      overflow: 'hidden',
                      textOverflow: 'ellipsis',
                      whiteSpace: 'nowrap',
                    }}
                  >
                    {t.sourceType === 'Manual' ? (t.description ?? '') : ''}
                  </TableCell>
                  <TableCell sx={{ whiteSpace: 'nowrap' }}>
                    {t.dueDate ? formatDate(t.dueDate) : '—'}
                  </TableCell>
                  <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                    {t.debitCredit === 'Debit' ? formatMoney(t.amount) : ''}
                  </TableCell>
                  <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                    {t.debitCredit === 'Credit' ? formatMoney(t.amount) : ''}
                  </TableCell>
                  <TableCell align="right" sx={{ whiteSpace: 'nowrap', fontWeight: 600 }}>
                    {formatBalance(t.balance)}
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      )}
      {data && data.items.length > 0 && !isDesktop && (
        <Box component="ul" aria-label="Cari hareketleri" sx={{ listStyle: 'none', m: 0, p: 0 }}>
          {data.items.map((t) => {
            const body = (
              <>
                <Box
                  sx={{ display: 'flex', justifyContent: 'space-between', gap: 1, width: '100%' }}
                >
                  <Typography variant="body2" sx={{ fontWeight: 600 }}>
                    {typeText(t)}
                  </Typography>
                  <Typography variant="body2" sx={{ fontWeight: 600, whiteSpace: 'nowrap' }}>
                    {formatMoney(t.amount)} {t.debitCredit === 'Debit' ? '(B)' : '(A)'}
                  </Typography>
                </Box>
                <Box
                  sx={{ display: 'flex', justifyContent: 'space-between', gap: 1, width: '100%' }}
                >
                  <Typography variant="body2" color="text.secondary">
                    {formatDate(t.date)} · <DocumentLink t={t} />
                  </Typography>
                  <Typography variant="body2" color="text.secondary" sx={{ whiteSpace: 'nowrap' }}>
                    Bakiye {formatBalance(t.balance)}
                  </Typography>
                </Box>
              </>
            )
            return (
              <Box component="li" key={t.id} sx={{ borderBottom: 1, borderColor: 'divider' }}>
                {t.sourceType === 'Manual' ? (
                  <ButtonBase
                    onClick={() => openRow(t)}
                    sx={{ display: 'block', textAlign: 'left', width: '100%', px: 2, py: 1.5 }}
                  >
                    {body}
                  </ButtonBase>
                ) : (
                  <Box sx={{ px: 2, py: 1.5 }}>{body}</Box>
                )}
              </Box>
            )
          })}
        </Box>
      )}
      {data && data.totalCount > pageSize && (
        <TablePagination
          component="div"
          count={data.totalCount}
          page={page}
          onPageChange={(_, p) => setPage(p)}
          rowsPerPage={pageSize}
          onRowsPerPageChange={(e) => {
            setPageSize(Number(e.target.value))
            setPage(0)
          }}
          rowsPerPageOptions={[50, 100]}
          labelRowsPerPage="Sayfa başına"
          labelDisplayedRows={({ from, to, count }) => `${from}–${to} / ${count}`}
        />
      )}
      <TransactionFormDialog state={dialog} onClose={() => setDialog(null)} onDone={setMessage} />
      <Snackbar
        open={message !== null}
        autoHideDuration={4000}
        onClose={() => setMessage(null)}
        message={message ?? ''}
      />
    </Box>
  )
}
