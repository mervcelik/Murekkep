import { useEffect, useState } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Chip from '@mui/material/Chip'
import IconButton from '@mui/material/IconButton'
import LinearProgress from '@mui/material/LinearProgress'
import Link from '@mui/material/Link'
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
import Tooltip from '@mui/material/Tooltip'
import Typography from '@mui/material/Typography'
import useMediaQuery from '@mui/material/useMediaQuery'
import { useTheme } from '@mui/material/styles'
import AutorenewOutlined from '@mui/icons-material/AutorenewOutlined'
import DeleteOutlined from '@mui/icons-material/DeleteOutlined'
import EditOutlined from '@mui/icons-material/EditOutlined'
import PlaylistAddOutlined from '@mui/icons-material/PlaylistAddOutlined'
import { Link as RouterLink, useSearchParams } from 'react-router'
import { cariPath } from '@/features/cariler'
import { getErrorMessage } from '@/shared/api/errors'
import { ConfirmDialog } from '@/shared/components/ConfirmDialog'
import { PageHeader } from '@/shared/components/PageHeader'
import { formatDateTime, todayIstanbul } from '@/shared/utils'
import {
  useDeleteManualCarryOverMutation,
  useGetCarryOversQuery,
  useGetCarryOverStatusQuery,
  useRunCarryOverMutation,
} from '../api'
import { ManualCarryOverDialog } from '../components/ManualCarryOverDialog'
import { ManualConflictsDialog } from '../components/ManualConflictsDialog'
import { formatCarryOver, selectableYears } from '../constants'
import type { CarryOver, ManualCarryOverConflict, RunCarryOverResult } from '../types'

const SOURCE_LABELS = { Calculated: 'Hesaplanan', Manual: 'Elle girilen' } as const

function summary(r: RunCarryOverResult) {
  const years = r.yearsProcessed.length > 1 ? ` (${r.yearsProcessed.join(', ')})` : ''
  return `Devir tamamlandı${years}: ${r.created} yeni, ${r.updated} güncellendi, ${r.removed} kaldırıldı.`
}

function Actions({
  c,
  onEdit,
  onDelete,
}: {
  c: CarryOver
  onEdit: () => void
  onDelete: () => void
}) {
  if (c.source !== 'Manual') return null
  return (
    <Stack direction="row" spacing={0.5} sx={{ justifyContent: 'flex-end' }}>
      <Tooltip title="Düzenle">
        <IconButton size="small" aria-label={`${c.cariTitle} devrini düzenle`} onClick={onEdit}>
          <EditOutlined fontSize="small" />
        </IconButton>
      </Tooltip>
      <Tooltip title="Sil">
        <IconButton size="small" aria-label={`${c.cariTitle} devrini sil`} onClick={onDelete}>
          <DeleteOutlined fontSize="small" />
        </IconButton>
      </Tooltip>
    </Stack>
  )
}

/**
 * Dönem sonu devir (01-PROJE-TANIMI.md §7): seçilen yılın devrini yapar/yeniden hesaplar, devirleri listeler,
 * önceki yıl verisi olmayan cariler için elle devir girdirir. Devir sadece kullanıcı tetikleyince çalışır (K-036).
 */
export default function DevirPage() {
  const theme = useTheme()
  const isDesktop = useMediaQuery(theme.breakpoints.up('md'))
  const currentYear = Number(todayIstanbul().slice(0, 4))
  const [params, setParams] = useSearchParams()
  const parsed = Number(params.get('yil'))
  const year = selectableYears(currentYear).includes(parsed) ? parsed : currentYear
  const [page, setPage] = useState(0)
  const [pageSize, setPageSize] = useState(50)
  const [confirmRun, setConfirmRun] = useState(false)
  const [conflicts, setConflicts] = useState<ManualCarryOverConflict[]>([])
  const [manual, setManual] = useState<{ editing: CarryOver | null } | null>(null)
  const [deleting, setDeleting] = useState<CarryOver | null>(null)
  const [message, setMessage] = useState<string | null>(null)

  const status = useGetCarryOverStatusQuery(year)
  const list = useGetCarryOversQuery({ year, page: page + 1, pageSize })
  const [run, runState] = useRunCarryOverMutation()
  const [remove, removeState] = useDeleteManualCarryOverMutation()

  useEffect(() => {
    document.title = 'Devir — Mürekkep'
  }, [])

  const doRun = async (overwriteManual: boolean) => {
    const result = await run({ year, overwriteManual })
    setConfirmRun(false)
    if ('error' in result) return
    setConflicts(result.data.manualConflicts)
    setMessage(summary(result.data))
  }

  const s = status.data
  const runLabel = s?.isDone ? 'Yeniden hesapla' : 'Devir yap'

  return (
    <>
      <PageHeader
        title="Dönem sonu devir"
        subtitle="Her carinin yıl sonu bakiyesi bir sonraki yıla açılış bakiyesi olarak aktarılır."
        actions={
          <Stack direction="row" spacing={1} sx={{ flexWrap: 'wrap', rowGap: 1 }}>
            <Button
              variant="outlined"
              startIcon={<PlaylistAddOutlined />}
              onClick={() => setManual({ editing: null })}
            >
              Elle devir gir
            </Button>
            <Button
              variant="contained"
              startIcon={<AutorenewOutlined />}
              onClick={() => setConfirmRun(true)}
              disabled={!s || runState.isLoading}
            >
              {runLabel}
            </Button>
          </Stack>
        }
      />

      <Paper variant="outlined" sx={{ p: 2, mb: 2 }}>
        <Stack
          direction={{ xs: 'column', sm: 'row' }}
          spacing={2}
          sx={{ alignItems: { sm: 'center' } }}
        >
          <TextField
            select
            label="Devir yılı"
            value={year}
            onChange={(e) => {
              setPage(0)
              setParams({ yil: e.target.value }, { replace: true })
            }}
            slotProps={{ select: { native: true }, inputLabel: { shrink: true } }}
            sx={{ minWidth: 160 }}
            helperText={`${year - 1} sonu → ${year} açılış`}
          >
            {selectableYears(currentYear).map((y) => (
              <option key={y} value={y}>
                {y}
              </option>
            ))}
          </TextField>
          {s && (
            <Box aria-label="Devir durumu" role="status">
              <Typography sx={{ fontWeight: 600 }}>
                {s.isDone ? `${year} devri yapıldı` : `${year} devri henüz yapılmadı`}
              </Typography>
              <Typography variant="body2" color="text.secondary">
                {s.isDone && s.lastRunAt ? `Son hesaplama: ${formatDateTime(s.lastRunAt)} · ` : ''}
                {s.carryOverCount} cari devirli
                {s.manualCount > 0 ? ` (${s.manualCount} elle girilen)` : ''}
              </Typography>
            </Box>
          )}
        </Stack>
      </Paper>

      {s?.isStale && (
        <Alert
          severity="warning"
          sx={{ mb: 2 }}
          action={
            <Button color="inherit" size="small" onClick={() => setConfirmRun(true)}>
              Yeniden hesapla
            </Button>
          }
        >
          {year} devri güncel değil: devirden sonra {year - 1} veya öncesine kayıt girildi
          {s.staleCount > 0 ? ` (${s.staleCount} cari)` : ''}.
        </Alert>
      )}
      {s?.needsReminder && (
        <Alert severity="info" sx={{ mb: 2 }}>
          {year - 1} yılında hareket var; {year} devrini yapmanız önerilir.
        </Alert>
      )}
      {(runState.error ?? list.error ?? status.error) && (
        <Alert severity="error" sx={{ mb: 2 }}>
          {getErrorMessage(runState.error ?? list.error ?? status.error)}
        </Alert>
      )}

      <Paper variant="outlined">
        {(list.isFetching || runState.isLoading) && <LinearProgress />}
        {list.data && list.data.items.length === 0 && (
          <Typography color="text.secondary" sx={{ p: 3 }}>
            {s?.isDone
              ? `${year} için devredilecek bakiye yok.`
              : `${year} için henüz devir yok. "Devir yap" ile ${year - 1} sonu bakiyelerini aktarın.`}
          </Typography>
        )}
        {list.data && list.data.items.length > 0 && isDesktop && (
          <TableContainer>
            <Table size="small" aria-label="Devirler">
              <TableHead>
                <TableRow>
                  <TableCell>Cari</TableCell>
                  <TableCell align="right">Devir</TableCell>
                  <TableCell>Kaynak</TableCell>
                  <TableCell>Durum</TableCell>
                  <TableCell />
                </TableRow>
              </TableHead>
              <TableBody>
                {list.data.items.map((c) => (
                  <TableRow key={c.id}>
                    <TableCell>
                      <Link component={RouterLink} to={cariPath(c.cariId)}>
                        {c.cariTitle}
                      </Link>
                    </TableCell>
                    <TableCell align="right" sx={{ whiteSpace: 'nowrap', fontWeight: 600 }}>
                      {formatCarryOver(c.amount, c.debitCredit)}
                    </TableCell>
                    <TableCell>{SOURCE_LABELS[c.source]}</TableCell>
                    <TableCell>
                      {c.isStale ? (
                        <Chip size="small" color="warning" label="Güncel değil" />
                      ) : (
                        <Chip size="small" variant="outlined" label="Güncel" />
                      )}
                    </TableCell>
                    <TableCell align="right">
                      <Actions
                        c={c}
                        onEdit={() => setManual({ editing: c })}
                        onDelete={() => setDeleting(c)}
                      />
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        )}
        {list.data && list.data.items.length > 0 && !isDesktop && (
          <Box component="ul" aria-label="Devirler" sx={{ listStyle: 'none', m: 0, p: 0 }}>
            {list.data.items.map((c) => (
              <Box
                component="li"
                key={c.id}
                sx={{ px: 2, py: 1.5, borderBottom: 1, borderColor: 'divider' }}
              >
                <Box sx={{ display: 'flex', justifyContent: 'space-between', gap: 1 }}>
                  <Link component={RouterLink} to={cariPath(c.cariId)} sx={{ fontWeight: 600 }}>
                    {c.cariTitle}
                  </Link>
                  <Typography variant="body2" sx={{ fontWeight: 600, whiteSpace: 'nowrap' }}>
                    {formatCarryOver(c.amount, c.debitCredit)}
                  </Typography>
                </Box>
                <Box
                  sx={{
                    display: 'flex',
                    justifyContent: 'space-between',
                    alignItems: 'center',
                    gap: 1,
                  }}
                >
                  <Typography variant="body2" color="text.secondary">
                    {SOURCE_LABELS[c.source]}
                    {c.isStale ? ' · Güncel değil' : ''}
                  </Typography>
                  <Actions
                    c={c}
                    onEdit={() => setManual({ editing: c })}
                    onDelete={() => setDeleting(c)}
                  />
                </Box>
              </Box>
            ))}
          </Box>
        )}
        {list.data && list.data.totalCount > pageSize && (
          <TablePagination
            component="div"
            count={list.data.totalCount}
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
      </Paper>

      <ConfirmDialog
        open={confirmRun}
        title={`${year} devri: ${runLabel.toLowerCase()}`}
        message={`${year - 1} sonu bakiyeleri ${year} yılına devredilir. Devri yapılmış sonraki yıllar da yeniden hesaplanır. Elle girilen devirler onayınız olmadan değişmez.`}
        confirmLabel={runLabel}
        busy={runState.isLoading}
        onClose={() => setConfirmRun(false)}
        onConfirm={() => doRun(false)}
      />
      <ManualConflictsDialog
        conflicts={conflicts}
        busy={runState.isLoading}
        onKeep={() => setConflicts([])}
        onOverwrite={async () => {
          await doRun(true)
        }}
      />
      <ManualCarryOverDialog
        open={manual !== null}
        year={year}
        editing={manual?.editing}
        onClose={() => setManual(null)}
        onDone={setMessage}
      />
      <ConfirmDialog
        open={deleting !== null}
        title="Elle devir silinsin mi?"
        message={
          deleting
            ? `${deleting.cariTitle} carisinin ${year} açılış bakiyesi ve hareketi silinir.`
            : ''
        }
        confirmLabel="Sil"
        color="error"
        busy={removeState.isLoading}
        onClose={() => setDeleting(null)}
        onConfirm={async () => {
          if (!deleting) return
          const result = await remove(deleting.id)
          setDeleting(null)
          if (!('error' in result)) setMessage('Elle devir silindi.')
        }}
      />
      <Snackbar
        open={message !== null}
        autoHideDuration={5000}
        onClose={() => setMessage(null)}
        message={message ?? ''}
      />
    </>
  )
}
