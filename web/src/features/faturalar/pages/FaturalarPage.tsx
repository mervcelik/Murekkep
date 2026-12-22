import { useEffect, useState } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Card from '@mui/material/Card'
import CardActionArea from '@mui/material/CardActionArea'
import CardContent from '@mui/material/CardContent'
import Chip from '@mui/material/Chip'
import InputAdornment from '@mui/material/InputAdornment'
import LinearProgress from '@mui/material/LinearProgress'
import Paper from '@mui/material/Paper'
import Snackbar from '@mui/material/Snackbar'
import Stack from '@mui/material/Stack'
import Table from '@mui/material/Table'
import TableBody from '@mui/material/TableBody'
import TableCell from '@mui/material/TableCell'
import TableContainer from '@mui/material/TableContainer'
import TableHead from '@mui/material/TableHead'
import TablePagination from '@mui/material/TablePagination'
import TableRow from '@mui/material/TableRow'
import TextField from '@mui/material/TextField'
import ToggleButton from '@mui/material/ToggleButton'
import ToggleButtonGroup from '@mui/material/ToggleButtonGroup'
import Tooltip from '@mui/material/Tooltip'
import Typography from '@mui/material/Typography'
import useMediaQuery from '@mui/material/useMediaQuery'
import { useTheme } from '@mui/material/styles'
import AddOutlined from '@mui/icons-material/AddOutlined'
import PictureAsPdfOutlined from '@mui/icons-material/PictureAsPdfOutlined'
import SearchOutlined from '@mui/icons-material/SearchOutlined'
import { Link as RouterLink, useLocation, useNavigate, useSearchParams } from 'react-router'
import { useGetCariQuery } from '@/features/cariler'
import { getErrorMessage } from '@/shared/api/errors'
import UploadFileOutlined from '@mui/icons-material/UploadFileOutlined'
import { XML_YUKLE_PATH } from '@/features/aktarim'
import { PageHeader } from '@/shared/components/PageHeader'
import { useDebounce } from '@/shared/hooks/useDebounce'
import { formatDate, formatMoney } from '@/shared/utils'
import { useGetInvoicesQuery } from '../api'
import { faturaPath, invoiceTypeLabel, yeniFaturaPath } from '../constants'
import type { InvoiceDirection, InvoiceListItem } from '../types'

type DirectionFilter = 'all' | InvoiceDirection

function PdfIndicator({ item }: { item: InvoiceListItem }) {
  return item.hasOfficialPdf ? (
    <Tooltip title="Resmi PDF yüklü">
      <PictureAsPdfOutlined color="error" fontSize="small" aria-label="Resmi PDF var" />
    </Tooltip>
  ) : (
    <Tooltip title="Resmi PDF yüklenmedi">
      <PictureAsPdfOutlined color="disabled" fontSize="small" aria-label="Resmi PDF yok" />
    </Tooltip>
  )
}

/** Fatura listesi: yön, tarih aralığı, fatura no ve (cari detayından gelince) cari filtresi. */
export default function FaturalarPage() {
  const theme = useTheme()
  const isDesktop = useMediaQuery(theme.breakpoints.up('md'))
  const navigate = useNavigate()
  const location = useLocation()
  const [params, setParams] = useSearchParams()
  const cariId = params.get('cari') ?? undefined
  const { data: cari } = useGetCariQuery(cariId ?? '', { skip: !cariId })
  const [direction, setDirection] = useState<DirectionFilter>('all')
  const [search, setSearch] = useState('')
  const [from, setFrom] = useState('')
  const [to, setTo] = useState('')
  const [page, setPage] = useState(0)
  const [pageSize, setPageSize] = useState(20)
  const [message, setMessage] = useState<string | null>(
    (location.state as { deleted?: boolean } | null)?.deleted ? 'Fatura silindi.' : null,
  )
  const debouncedSearch = useDebounce(search.trim(), 300)

  const { data, isFetching, error } = useGetInvoicesQuery({
    direction: direction === 'all' ? undefined : direction,
    from: from || undefined,
    to: to || undefined,
    cariId,
    search: debouncedSearch || undefined,
    page: page + 1,
    pageSize,
  })

  useEffect(() => {
    document.title = 'Faturalar — Mürekkep'
  }, [])

  const filtered = direction !== 'all' || !!debouncedSearch || !!from || !!to || !!cariId
  const open = (id: string) => void navigate(faturaPath(id))
  const resetPage = () => setPage(0)

  return (
    <>
      <PageHeader
        title="Faturalar"
        subtitle="Alış ve satış faturalarınız. Kaydettiğiniz fatura carinin hesabına otomatik işlenir."
        actions={
          <>
            <Button
              variant="contained"
              startIcon={<AddOutlined />}
              component={RouterLink}
              to={yeniFaturaPath('Sales', cariId)}
            >
              Satış faturası
            </Button>
            <Button
              variant="outlined"
              startIcon={<AddOutlined />}
              component={RouterLink}
              to={yeniFaturaPath('Purchase', cariId)}
            >
              Alış faturası
            </Button>
            <Button
              variant="outlined"
              startIcon={<UploadFileOutlined />}
              component={RouterLink}
              to={XML_YUKLE_PATH}
            >
              XML yükle
            </Button>
          </>
        }
      />

      <Stack
        direction={{ xs: 'column', md: 'row' }}
        spacing={2}
        sx={{ mb: 2, alignItems: { md: 'center' } }}
      >
        <ToggleButtonGroup
          exclusive
          size="small"
          value={direction}
          onChange={(_, v: DirectionFilter | null) => {
            if (v) {
              setDirection(v)
              resetPage()
            }
          }}
          aria-label="Fatura yönü"
        >
          <ToggleButton value="all">Tümü</ToggleButton>
          <ToggleButton value="Sales">Satış</ToggleButton>
          <ToggleButton value="Purchase">Alış</ToggleButton>
        </ToggleButtonGroup>
        <TextField
          label="Fatura no"
          size="small"
          value={search}
          onChange={(e) => {
            setSearch(e.target.value)
            resetPage()
          }}
          slotProps={{
            input: {
              startAdornment: (
                <InputAdornment position="start">
                  <SearchOutlined />
                </InputAdornment>
              ),
            },
          }}
        />
        <Stack direction="row" spacing={1}>
          <TextField
            label="Başlangıç"
            type="date"
            size="small"
            value={from}
            onChange={(e) => {
              setFrom(e.target.value)
              resetPage()
            }}
            slotProps={{ inputLabel: { shrink: true } }}
            sx={{ flex: 1 }}
          />
          <TextField
            label="Bitiş"
            type="date"
            size="small"
            value={to}
            onChange={(e) => {
              setTo(e.target.value)
              resetPage()
            }}
            slotProps={{ inputLabel: { shrink: true } }}
            sx={{ flex: 1 }}
          />
        </Stack>
        {cariId && (
          <Chip
            label={`Cari: ${cari?.title ?? '…'}`}
            onDelete={() => {
              setParams({}, { replace: true })
              resetPage()
            }}
          />
        )}
      </Stack>

      {error && (
        <Alert severity="error" sx={{ mb: 2 }}>
          {getErrorMessage(error)}
        </Alert>
      )}

      <Paper variant="outlined">
        {isFetching && <LinearProgress />}
        {data && data.items.length === 0 && (
          <Box sx={{ p: 4, textAlign: 'center' }}>
            <Typography color="text.secondary">
              {filtered ? 'Filtreye uyan fatura yok.' : 'Henüz fatura girilmedi.'}
            </Typography>
          </Box>
        )}
        {data && data.items.length > 0 && isDesktop && (
          <TableContainer>
            <Table aria-label="Fatura listesi">
              <TableHead>
                <TableRow>
                  <TableCell>Tarih</TableCell>
                  <TableCell>Fatura no</TableCell>
                  <TableCell>Tür</TableCell>
                  <TableCell>Cari</TableCell>
                  <TableCell align="right">Genel toplam</TableCell>
                  <TableCell align="right">Cariye yansıyan</TableCell>
                  <TableCell align="center">Resmi PDF</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {data.items.map((item) => (
                  <TableRow
                    key={item.id}
                    hover
                    onClick={() => open(item.id)}
                    sx={{ cursor: 'pointer' }}
                  >
                    <TableCell sx={{ whiteSpace: 'nowrap' }}>
                      {formatDate(item.invoiceDate)}
                    </TableCell>
                    <TableCell>
                      <RouterLink to={faturaPath(item.id)} onClick={(e) => e.stopPropagation()}>
                        {item.invoiceNo}
                      </RouterLink>
                    </TableCell>
                    <TableCell sx={{ whiteSpace: 'nowrap' }}>
                      {invoiceTypeLabel(item.direction, item.kind)}
                    </TableCell>
                    <TableCell>{item.cariTitle}</TableCell>
                    <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                      {formatMoney(item.grandTotal)}
                    </TableCell>
                    <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                      {formatMoney(item.payableTotal)}
                    </TableCell>
                    <TableCell align="center">
                      <PdfIndicator item={item} />
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        )}
        {data && data.items.length > 0 && !isDesktop && (
          <Stack spacing={1} sx={{ p: 1 }} component="ul" aria-label="Fatura listesi">
            {data.items.map((item) => (
              <Card key={item.id} variant="outlined" component="li" sx={{ listStyle: 'none' }}>
                <CardActionArea onClick={() => open(item.id)}>
                  <CardContent sx={{ py: 1.5 }}>
                    <Box sx={{ display: 'flex', justifyContent: 'space-between', gap: 1 }}>
                      <Typography sx={{ fontWeight: 600, wordBreak: 'break-word' }}>
                        {item.cariTitle}
                      </Typography>
                      <PdfIndicator item={item} />
                    </Box>
                    <Typography variant="body2" color="text.secondary">
                      {item.invoiceNo} · {formatDate(item.invoiceDate)} ·{' '}
                      {invoiceTypeLabel(item.direction, item.kind)}
                    </Typography>
                    <Typography sx={{ textAlign: 'right', fontWeight: 600 }}>
                      {formatMoney(item.payableTotal)}
                    </Typography>
                  </CardContent>
                </CardActionArea>
              </Card>
            ))}
          </Stack>
        )}
        {data && data.totalCount > 0 && (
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
            rowsPerPageOptions={[20, 50, 100]}
            labelRowsPerPage="Sayfa başına"
            labelDisplayedRows={({ from: a, to: b, count }) => `${a}–${b} / ${count}`}
          />
        )}
      </Paper>

      <Snackbar
        open={message !== null}
        autoHideDuration={3000}
        onClose={() => setMessage(null)}
        message={message ?? ''}
      />
    </>
  )
}
