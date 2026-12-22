import { useEffect, useState } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Card from '@mui/material/Card'
import CardActionArea from '@mui/material/CardActionArea'
import CardContent from '@mui/material/CardContent'
import InputAdornment from '@mui/material/InputAdornment'
import LinearProgress from '@mui/material/LinearProgress'
import MenuItem from '@mui/material/MenuItem'
import Paper from '@mui/material/Paper'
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
import FolderZipOutlined from '@mui/icons-material/FolderZipOutlined'
import PersonAddAlt1Outlined from '@mui/icons-material/PersonAddAlt1Outlined'
import { StatementsZipDialog } from '@/features/ekstre'
import SearchOutlined from '@mui/icons-material/SearchOutlined'
import { Link as RouterLink, useNavigate, useSearchParams } from 'react-router'
import { getErrorMessage } from '@/shared/api/errors'
import GridOnOutlined from '@mui/icons-material/GridOnOutlined'
import { CARI_AKTARIM_PATH } from '@/features/aktarim'
import { PageHeader } from '@/shared/components/PageHeader'
import { StatusChip } from '@/shared/components/StatusChip'
import { useDebounce } from '@/shared/hooks/useDebounce'
import { useCreateCariMutation, useGetCarilerQuery } from '../api'
import { CariFormDialog } from '../components/CariFormDialog'
import { cariPath, SEARCH_DEBOUNCE_MS } from '../constants'

type StatusFilter = 'all' | 'active' | 'passive'

/** Cari listesi: arama, aktif/pasif filtresi, sayfalama; küçük ekranda kart listesi. */
export default function CarilerPage() {
  const theme = useTheme()
  const isDesktop = useMediaQuery(theme.breakpoints.up('md'))
  const navigate = useNavigate()
  const [searchParams, setSearchParams] = useSearchParams()
  const [search, setSearch] = useState('')
  const [status, setStatus] = useState<StatusFilter>('active')
  const [page, setPage] = useState(0)
  const [pageSize, setPageSize] = useState(20)
  const debouncedSearch = useDebounce(search.trim(), SEARCH_DEBOUNCE_MS)
  // Ana ekrandaki "Cari ekle" hızlı işlemi bu sayfayı ?yeni=1 ile açar.
  const createOpen = searchParams.get('yeni') === '1'
  const [zipOpen, setZipOpen] = useState(false)
  const setCreateOpen = (value: boolean) =>
    setSearchParams(value ? { yeni: '1' } : {}, { replace: true })

  const { data, isFetching, error } = useGetCarilerQuery({
    search: debouncedSearch || undefined,
    isActive: status === 'all' ? undefined : status === 'active',
    page: page + 1,
    pageSize,
  })
  const [createCari, createState] = useCreateCariMutation()

  useEffect(() => {
    document.title = 'Cariler — Mürekkep'
  }, [])

  const open = (id: string) => void navigate(cariPath(id))
  const filtered = debouncedSearch !== '' || status !== 'active'

  return (
    <>
      <PageHeader
        title="Cariler"
        subtitle="Müşteri ve tedarikçileriniz. Bir cari hem alış hem satış faturasında kullanılabilir."
        actions={
          <Stack direction="row" spacing={1} sx={{ flexWrap: 'wrap', rowGap: 1 }}>
            <Button
              variant="outlined"
              startIcon={<FolderZipOutlined />}
              onClick={() => setZipOpen(true)}
            >
              Tüm ekstreler (ZIP)
            </Button>
            <Button
              variant="outlined"
              startIcon={<GridOnOutlined />}
              component={RouterLink}
              to={CARI_AKTARIM_PATH}
            >
              Excel'den aktar
            </Button>
            <Button
              variant="contained"
              startIcon={<PersonAddAlt1Outlined />}
              onClick={() => setCreateOpen(true)}
            >
              Cari ekle
            </Button>
          </Stack>
        }
      />

      <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} sx={{ mb: 2 }}>
        <TextField
          label="Ara"
          placeholder="Ünvan veya vergi no"
          value={search}
          onChange={(e) => {
            setSearch(e.target.value)
            setPage(0)
          }}
          size="small"
          sx={{ flexGrow: 1, maxWidth: { sm: 400 } }}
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
        <TextField
          select
          label="Durum"
          value={status}
          onChange={(e) => {
            setStatus(e.target.value as StatusFilter)
            setPage(0)
          }}
          size="small"
          sx={{ minWidth: 160 }}
        >
          <MenuItem value="active">Aktif</MenuItem>
          <MenuItem value="passive">Pasif</MenuItem>
          <MenuItem value="all">Tümü</MenuItem>
        </TextField>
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
            <Typography color="text.secondary" sx={{ mb: filtered ? 0 : 2 }}>
              {filtered ? 'Aramaya uyan cari yok.' : 'Henüz cari eklenmedi.'}
            </Typography>
            {!filtered && (
              <Button variant="outlined" onClick={() => setCreateOpen(true)}>
                İlk cariyi ekleyin
              </Button>
            )}
          </Box>
        )}
        {data && data.items.length > 0 && isDesktop && (
          <TableContainer>
            <Table aria-label="Cari listesi">
              <TableHead>
                <TableRow>
                  <TableCell>Ünvan</TableCell>
                  <TableCell>Vergi No / TCKN</TableCell>
                  <TableCell>İl</TableCell>
                  <TableCell>Telefon</TableCell>
                  <TableCell>Durum</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {data.items.map((c) => (
                  <TableRow key={c.id} hover sx={{ cursor: 'pointer' }} onClick={() => open(c.id)}>
                    <TableCell>
                      <Typography
                        component={RouterLink}
                        to={cariPath(c.id)}
                        onClick={(e) => e.stopPropagation()}
                        sx={{ color: 'inherit', textDecoration: 'none', fontWeight: 500 }}
                      >
                        {c.title}
                      </Typography>
                    </TableCell>
                    <TableCell>{c.taxNumber}</TableCell>
                    <TableCell>{c.city ?? '—'}</TableCell>
                    <TableCell>{c.phone ?? '—'}</TableCell>
                    <TableCell>
                      <StatusChip active={c.isActive} />
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        )}
        {data && data.items.length > 0 && !isDesktop && (
          <Stack
            spacing={1}
            sx={{ p: 1 }}
            component="ul"
            aria-label="Cari listesi"
            style={{ listStyle: 'none', margin: 0 }}
          >
            {data.items.map((c) => (
              <Card key={c.id} variant="outlined" component="li">
                <CardActionArea component={RouterLink} to={cariPath(c.id)}>
                  <CardContent>
                    <Stack
                      direction="row"
                      spacing={1}
                      sx={{ justifyContent: 'space-between', alignItems: 'flex-start' }}
                    >
                      <Typography sx={{ fontWeight: 500 }}>{c.title}</Typography>
                      <StatusChip active={c.isActive} />
                    </Stack>
                    <Typography variant="body2" color="text.secondary">
                      {[c.taxNumber, c.city, c.phone].filter(Boolean).join(' · ')}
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
            rowsPerPage={pageSize}
            rowsPerPageOptions={[10, 20, 50, 100]}
            onPageChange={(_, p) => setPage(p)}
            onRowsPerPageChange={(e) => {
              setPageSize(Number(e.target.value))
              setPage(0)
            }}
            labelRowsPerPage="Sayfa başına"
            labelDisplayedRows={({ from, to, count }) => `${from}–${to} / ${count}`}
          />
        )}
      </Paper>

      <CariFormDialog
        open={createOpen}
        title="Cari ekle"
        submitLabel="Kaydet"
        busy={createState.isLoading}
        error={createState.error}
        onClose={() => {
          setCreateOpen(false)
          createState.reset()
        }}
        onSubmit={async (info) => {
          const result = await createCari(info)
          if ('data' in result && result.data) {
            createState.reset()
            void navigate(cariPath(result.data.id), { state: { created: true } })
          }
        }}
      />
      <StatementsZipDialog open={zipOpen} onClose={() => setZipOpen(false)} />
    </>
  )
}
