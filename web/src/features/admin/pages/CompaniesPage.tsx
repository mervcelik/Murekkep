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
import AddBusinessOutlined from '@mui/icons-material/AddBusinessOutlined'
import SearchOutlined from '@mui/icons-material/SearchOutlined'
import { useNavigate } from 'react-router'
import { getErrorMessage } from '@/shared/api/errors'
import { PageHeader } from '@/shared/components/PageHeader'
import { useDebounce } from '@/shared/hooks/useDebounce'
import { formatDate } from '@/shared/utils'
import { useCreateCompanyMutation, useGetCompaniesQuery } from '../api'
import { CompanyFormDialog } from '../components/CompanyFormDialog'
import { StatusChip } from '@/shared/components/StatusChip'

type StatusFilter = 'all' | 'active' | 'passive'

/** Admin şirket listesi: arama, aktif/pasif filtresi, sayfalama; mobilde kart listesi. */
export default function CompaniesPage() {
  const theme = useTheme()
  const isDesktop = useMediaQuery(theme.breakpoints.up('md'))
  const navigate = useNavigate()
  const [search, setSearch] = useState('')
  const [status, setStatus] = useState<StatusFilter>('all')
  const [page, setPage] = useState(0)
  const [pageSize, setPageSize] = useState(20)
  const [createOpen, setCreateOpen] = useState(false)
  const debouncedSearch = useDebounce(search.trim(), 300)

  const { data, isFetching, error } = useGetCompaniesQuery({
    search: debouncedSearch || undefined,
    isActive: status === 'all' ? undefined : status === 'active',
    page: page + 1,
    pageSize,
  })
  const [createCompany, createState] = useCreateCompanyMutation()

  useEffect(() => {
    document.title = 'Şirketler — Mürekkep Yönetim'
  }, [])

  const open = (id: string) => void navigate(`/admin/sirketler/${id}`)

  return (
    <>
      <PageHeader
        title="Şirketler"
        subtitle="Şirketleri ve kullanıcılarını buradan yönetin."
        actions={
          <Button
            variant="contained"
            startIcon={<AddBusinessOutlined />}
            onClick={() => setCreateOpen(true)}
          >
            Şirket ekle
          </Button>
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
          <MenuItem value="all">Tümü</MenuItem>
          <MenuItem value="active">Aktif</MenuItem>
          <MenuItem value="passive">Pasif</MenuItem>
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
            <Typography color="text.secondary">
              {debouncedSearch || status !== 'all'
                ? 'Aramaya uyan şirket yok.'
                : 'Henüz şirket eklenmedi.'}
            </Typography>
          </Box>
        )}
        {data && data.items.length > 0 && isDesktop && (
          <TableContainer>
            <Table aria-label="Şirket listesi">
              <TableHead>
                <TableRow>
                  <TableCell>Ünvan</TableCell>
                  <TableCell>Vergi No / TCKN</TableCell>
                  <TableCell align="right">Kullanıcı</TableCell>
                  <TableCell>Oluşturma</TableCell>
                  <TableCell>Durum</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {data.items.map((c) => (
                  <TableRow key={c.id} hover sx={{ cursor: 'pointer' }} onClick={() => open(c.id)}>
                    <TableCell>
                      <Typography
                        component="a"
                        href={`/admin/sirketler/${c.id}`}
                        onClick={(e) => {
                          e.preventDefault()
                          open(c.id)
                        }}
                        sx={{ color: 'inherit', textDecoration: 'none', fontWeight: 500 }}
                      >
                        {c.title}
                      </Typography>
                    </TableCell>
                    <TableCell>{c.taxNumber}</TableCell>
                    <TableCell align="right">{c.userCount}</TableCell>
                    <TableCell>{formatDate(c.createdAt)}</TableCell>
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
            aria-label="Şirket listesi"
            style={{ listStyle: 'none', margin: 0 }}
          >
            {data.items.map((c) => (
              <Card key={c.id} variant="outlined" component="li">
                <CardActionArea onClick={() => open(c.id)}>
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
                      {c.taxNumber} · {c.userCount} kullanıcı · {formatDate(c.createdAt)}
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

      <CompanyFormDialog
        open={createOpen}
        title="Şirket ekle"
        submitLabel="Oluştur"
        busy={createState.isLoading}
        error={createState.error}
        onClose={() => {
          setCreateOpen(false)
          createState.reset()
        }}
        onSubmit={async (info) => {
          const result = await createCompany(info)
          if ('data' in result && result.data) {
            setCreateOpen(false)
            open(result.data.id)
          }
        }}
      />
    </>
  )
}
