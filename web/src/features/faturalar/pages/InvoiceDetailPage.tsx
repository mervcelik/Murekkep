import { useEffect, useState } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Chip from '@mui/material/Chip'
import Grid from '@mui/material/Grid'
import Link from '@mui/material/Link'
import Paper from '@mui/material/Paper'
import Skeleton from '@mui/material/Skeleton'
import Snackbar from '@mui/material/Snackbar'
import Stack from '@mui/material/Stack'
import Table from '@mui/material/Table'
import TableBody from '@mui/material/TableBody'
import TableCell from '@mui/material/TableCell'
import TableContainer from '@mui/material/TableContainer'
import TableHead from '@mui/material/TableHead'
import TableRow from '@mui/material/TableRow'
import Tooltip from '@mui/material/Tooltip'
import Typography from '@mui/material/Typography'
import useMediaQuery from '@mui/material/useMediaQuery'
import { useTheme } from '@mui/material/styles'
import ArrowBackOutlined from '@mui/icons-material/ArrowBackOutlined'
import DeleteOutlined from '@mui/icons-material/DeleteOutlined'
import EditOutlined from '@mui/icons-material/EditOutlined'
import MailOutlined from '@mui/icons-material/MailOutlined'
import { Link as RouterLink, useLocation, useNavigate, useParams } from 'react-router'
import { cariPath } from '@/features/cariler'
import { MailLogList, SendMailDialog } from '@/features/mail'
import { getErrorMessage } from '@/shared/api/errors'
import { ConfirmDialog } from '@/shared/components/ConfirmDialog'
import { PageHeader } from '@/shared/components/PageHeader'
import { formatDate, formatMoney } from '@/shared/utils'
import { useDeleteInvoiceMutation, useGetInvoiceQuery } from '../api'
import { InvoiceTotalsPanel } from '../components/InvoiceTotalsPanel'
import { NotesPanel } from '../components/NotesPanel'
import { OfficialPdfPanel } from '../components/OfficialPdfPanel'
import { DISCOUNT_LABELS, FATURALAR_PATH, faturaEditPath, invoiceTypeLabel } from '../constants'
import type { InvoiceLine } from '../types'

const quantityFormat = new Intl.NumberFormat('tr-TR', { maximumFractionDigits: 4 })
// Birim fiyat 4 haneye kadar girilebilir (ör. 33,335); 2 haneye yuvarlanıp gösterilmez.
const unitPriceFormat = new Intl.NumberFormat('tr-TR', {
  minimumFractionDigits: 2,
  maximumFractionDigits: 4,
})
const formatUnitPrice = (value: number) => `${unitPriceFormat.format(value)} ₺`

const discountText = (line: InvoiceLine) =>
  line.discountType === 'None'
    ? '—'
    : line.discountType === 'Rate'
      ? `%${quantityFormat.format(line.discountValue)} (${formatMoney(line.discountAmount)})`
      : formatMoney(line.discountAmount)

/** Fatura detayı: kalemler, toplamlar ve KDV dökümü, notlar, resmi PDF; düzenle/sil. */
export default function InvoiceDetailPage() {
  const { id = '' } = useParams()
  const theme = useTheme()
  const isDesktop = useMediaQuery(theme.breakpoints.up('md'))
  const navigate = useNavigate()
  const location = useLocation()
  const { data: invoice, isLoading, error } = useGetInvoiceQuery(id)
  const [remove, removeState] = useDeleteInvoiceMutation()
  const [confirmDelete, setConfirmDelete] = useState(false)
  const [mailOpen, setMailOpen] = useState(false)
  const [message, setMessage] = useState<string | null>(
    (location.state as { saved?: boolean } | null)?.saved ? 'Fatura kaydedildi.' : null,
  )

  useEffect(() => {
    if (invoice) document.title = `Fatura ${invoice.invoiceNo} — Mürekkep`
  }, [invoice])

  return (
    <>
      <Link
        component={RouterLink}
        to={FATURALAR_PATH}
        variant="body2"
        sx={{ display: 'inline-flex', alignItems: 'center', gap: 0.5, mb: 2 }}
      >
        <ArrowBackOutlined fontSize="small" /> Faturalar
      </Link>

      {isLoading && <Skeleton variant="rounded" height={400} />}
      {error && <Alert severity="error">{getErrorMessage(error)}</Alert>}

      {invoice && (
        <>
          <PageHeader
            title={`Fatura ${invoice.invoiceNo}`}
            subtitle={
              <Stack
                component="span"
                direction="row"
                spacing={1}
                sx={{ alignItems: 'center', flexWrap: 'wrap' }}
              >
                <Chip
                  size="small"
                  label={invoiceTypeLabel(invoice.direction, invoice.kind)}
                  color={invoice.direction === 'Sales' ? 'primary' : 'default'}
                  variant="outlined"
                />
                <span>
                  Cari hesaba {invoice.debitCredit === 'Debit' ? 'borç' : 'alacak'} olarak işlendi
                </span>
              </Stack>
            }
            actions={
              <>
                <Tooltip title={invoice.officialPdf ? '' : "Önce resmi PDF'i yükleyin"}>
                  {/* Devre dışı düğmede ipucu görünsün diye span ile sarılır. */}
                  <span>
                    <Button
                      variant="contained"
                      startIcon={<MailOutlined />}
                      disabled={!invoice.officialPdf}
                      onClick={() => setMailOpen(true)}
                    >
                      Mail gönder
                    </Button>
                  </span>
                </Tooltip>
                <Button
                  variant="outlined"
                  startIcon={<EditOutlined />}
                  component={RouterLink}
                  to={faturaEditPath(invoice.id)}
                >
                  Düzenle
                </Button>
                <Button
                  variant="outlined"
                  color="error"
                  startIcon={<DeleteOutlined />}
                  onClick={() => setConfirmDelete(true)}
                >
                  Sil
                </Button>
              </>
            }
          />

          {removeState.error && (
            <Alert severity="error" sx={{ mb: 2 }}>
              {getErrorMessage(removeState.error)}
            </Alert>
          )}

          <Grid container spacing={2}>
            <Grid size={{ xs: 12, lg: 8 }}>
              <Paper variant="outlined" sx={{ p: 2, mb: 2 }}>
                <Grid container spacing={2}>
                  <Grid size={{ xs: 12, sm: 6 }}>
                    <Typography variant="caption" color="text.secondary">
                      Cari
                    </Typography>
                    <Typography>
                      <Link component={RouterLink} to={cariPath(invoice.cariId)}>
                        {invoice.cariTitle}
                      </Link>
                    </Typography>
                  </Grid>
                  <Grid size={{ xs: 6, sm: 3 }}>
                    <Typography variant="caption" color="text.secondary">
                      Fatura tarihi
                    </Typography>
                    <Typography>{formatDate(invoice.invoiceDate)}</Typography>
                  </Grid>
                  <Grid size={{ xs: 6, sm: 3 }}>
                    <Typography variant="caption" color="text.secondary">
                      Vade
                    </Typography>
                    <Typography>{invoice.dueDate ? formatDate(invoice.dueDate) : '—'}</Typography>
                  </Grid>
                  {invoice.ettn && (
                    <Grid size={12}>
                      <Typography variant="caption" color="text.secondary">
                        ETTN
                      </Typography>
                      <Typography sx={{ wordBreak: 'break-all' }}>{invoice.ettn}</Typography>
                    </Grid>
                  )}
                </Grid>
              </Paper>

              <Paper variant="outlined" sx={{ mb: 2 }}>
                {isDesktop ? (
                  <TableContainer>
                    <Table size="small" aria-label="Fatura kalemleri">
                      <TableHead>
                        <TableRow>
                          <TableCell>#</TableCell>
                          <TableCell>Ürün / hizmet</TableCell>
                          <TableCell align="right">Miktar</TableCell>
                          <TableCell align="right">Birim fiyat</TableCell>
                          <TableCell align="right">İskonto</TableCell>
                          <TableCell align="right">KDV</TableCell>
                          <TableCell align="right">Tutar</TableCell>
                        </TableRow>
                      </TableHead>
                      <TableBody>
                        {invoice.lines.map((line) => (
                          <TableRow key={line.id}>
                            <TableCell>{line.lineNo}</TableCell>
                            <TableCell sx={{ wordBreak: 'break-word' }}>
                              {line.description}
                            </TableCell>
                            <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                              {quantityFormat.format(line.quantity)} {line.unitName}
                            </TableCell>
                            <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                              {formatUnitPrice(line.unitPrice)}
                            </TableCell>
                            <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                              {discountText(line)}
                            </TableCell>
                            <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                              %{line.vatRate}
                            </TableCell>
                            <TableCell align="right" sx={{ whiteSpace: 'nowrap', fontWeight: 600 }}>
                              {formatMoney(line.lineTotal)}
                            </TableCell>
                          </TableRow>
                        ))}
                      </TableBody>
                    </Table>
                  </TableContainer>
                ) : (
                  <Box
                    aria-label="Fatura kalemleri"
                    component="ul"
                    sx={{ listStyle: 'none', m: 0, p: 0 }}
                  >
                    {invoice.lines.map((line) => (
                      <Box
                        component="li"
                        key={line.id}
                        sx={{ p: 2, borderBottom: 1, borderColor: 'divider' }}
                      >
                        <Typography sx={{ fontWeight: 600, wordBreak: 'break-word' }}>
                          {line.lineNo}. {line.description}
                        </Typography>
                        <Typography variant="body2" color="text.secondary">
                          {quantityFormat.format(line.quantity)} {line.unitName} ×{' '}
                          {formatUnitPrice(line.unitPrice)}
                          {line.discountType !== 'None' &&
                            ` · İskonto ${DISCOUNT_LABELS[line.discountType]} ${discountText(line)}`}
                          {` · KDV %${line.vatRate}`}
                        </Typography>
                        <Typography sx={{ textAlign: 'right', fontWeight: 600 }}>
                          {formatMoney(line.lineTotal)}
                        </Typography>
                      </Box>
                    ))}
                  </Box>
                )}
                <Box sx={{ p: 2, display: 'flex', justifyContent: 'flex-end' }}>
                  <Box sx={{ width: { xs: '100%', sm: 380 } }}>
                    <InvoiceTotalsPanel
                      totals={invoice}
                      withholdingTenths={invoice.withholdingTenths}
                    />
                  </Box>
                </Box>
              </Paper>
            </Grid>

            <Grid size={{ xs: 12, lg: 4 }}>
              <Paper variant="outlined" sx={{ p: 2, mb: 2 }}>
                <OfficialPdfPanel invoiceId={invoice.id} pdf={invoice.officialPdf} />
              </Paper>
              <Paper variant="outlined" sx={{ p: 2, mb: 2 }}>
                <NotesPanel invoiceId={invoice.id} notes={invoice.notes} />
              </Paper>
              <Paper
                variant="outlined"
                component="section"
                aria-label="Mail gönderimleri"
                sx={{ p: 2 }}
              >
                <Typography variant="subtitle1" sx={{ mb: 1 }}>
                  Mail gönderimleri
                </Typography>
                <MailLogList invoiceId={invoice.id} compact />
              </Paper>
            </Grid>
          </Grid>

          <SendMailDialog
            open={mailOpen}
            target={{
              kind: 'invoice',
              invoiceId: invoice.id,
              title: `Fatura ${invoice.invoiceNo} · ${invoice.cariTitle}`,
            }}
            onClose={() => setMailOpen(false)}
          />
          <ConfirmDialog
            open={confirmDelete}
            title="Fatura silinsin mi?"
            message={
              <>
                <strong>{invoice.invoiceNo}</strong> numaralı fatura ve carideki hareketi silinecek.
              </>
            }
            confirmLabel="Sil"
            color="error"
            busy={removeState.isLoading}
            onClose={() => setConfirmDelete(false)}
            onConfirm={async () => {
              const r = await remove(invoice.id)
              setConfirmDelete(false)
              if (!('error' in r))
                void navigate(FATURALAR_PATH, { replace: true, state: { deleted: true } })
            }}
          />
        </>
      )}

      <Snackbar
        open={message !== null}
        autoHideDuration={3000}
        onClose={() => setMessage(null)}
        message={message ?? ''}
      />
    </>
  )
}
