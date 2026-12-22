import { useState } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogTitle from '@mui/material/DialogTitle'
import LinearProgress from '@mui/material/LinearProgress'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import FileDownloadOutlined from '@mui/icons-material/FileDownloadOutlined'
import { skipToken } from '@reduxjs/toolkit/query'
import { getErrorMessage } from '@/shared/api/errors'
import { saveDownloadedFile, todayIstanbul } from '@/shared/utils'
import {
  useDownloadStoredFileMutation,
  useGetExportJobQuery,
  useStartStatementsZipMutation,
} from '../api'
import { isActiveJob, statementYears } from '../constants'
import type { ExportJob } from '../types'

interface StatementsZipDialogProps {
  open: boolean
  onClose: () => void
  /** Durum sorgulama aralığı (ms); testte kısaltılır. */
  pollInterval?: number
}

/**
 * Seçilen yılın tüm ekstreleri tek ZIP'te (K-069: o yıl hareketi veya devri olan cariler). Sunucu arka planda
 * hazırlar; ekran durumu birkaç saniyede bir sorar, hazır olunca indirme düğmesi çıkar. Pencere kapatılsa da iş sürer;
 * aynı yıl için yeniden "Hazırla" denince çalışan iş kaldığı yerden izlenir.
 */
export function StatementsZipDialog({
  open,
  onClose,
  pollInterval = 1500,
}: StatementsZipDialogProps) {
  const currentYear = Number(todayIstanbul().slice(0, 4))
  const [year, setYear] = useState(currentYear)
  const [started, setStarted] = useState<ExportJob | null>(null)
  const [finished, setFinished] = useState<ExportJob | null>(null)
  const [start, startState] = useStartStatementsZipMutation()
  const [download, downloadState] = useDownloadStoredFileMutation()

  // Başlatılan iş bitene kadar durum sorulur; bitince son durum saklanır ve sorgu durur.
  const polling = started !== null && isActiveJob(started.status) && finished === null
  const { data: polled, error: pollError } = useGetExportJobQuery(
    polling ? started.id : skipToken,
    {
      pollingInterval: pollInterval,
      skipPollingIfUnfocused: false,
    },
  )
  if (
    polled &&
    polled.id === started?.id &&
    !isActiveJob(polled.status) &&
    finished?.id !== polled.id
  )
    setFinished(polled)
  const job = finished ?? (polled && polled.id === started?.id ? polled : started)
  const running = isActiveJob(job?.status)

  const reset = () => {
    setStarted(null)
    setFinished(null)
  }

  const close = () => {
    reset()
    startState.reset()
    downloadState.reset()
    onClose()
  }

  const progress = job && job.total > 0 ? Math.round((job.processed / job.total) * 100) : null
  const error = startState.error ?? pollError ?? downloadState.error

  return (
    <Dialog open={open} onClose={close} maxWidth="xs" fullWidth aria-labelledby="ekstre-zip-title">
      <DialogTitle id="ekstre-zip-title">Tüm ekstreleri indir (ZIP)</DialogTitle>
      <DialogContent>
        <Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
          Seçilen yılda hareketi olan veya o yıla bakiye devreden her cari için bir PDF hazırlanır.
        </Typography>
        <TextField
          select
          fullWidth
          label="Yıl"
          value={year}
          disabled={running}
          onChange={(e) => {
            setYear(Number(e.target.value))
            reset()
          }}
          slotProps={{ select: { native: true }, inputLabel: { shrink: true } }}
        >
          {statementYears(currentYear).map((y) => (
            <option key={y} value={y}>
              {y}
            </option>
          ))}
        </TextField>

        <Box role="status" aria-live="polite" sx={{ mt: 2 }}>
          {running && job && (
            <>
              <Typography variant="body2" sx={{ mb: 1 }}>
                {job.status === 'Queued'
                  ? 'Sırada bekliyor…'
                  : job.total > 0
                    ? `Hazırlanıyor… ${job.processed} / ${job.total} cari`
                    : 'Hazırlanıyor…'}
              </Typography>
              <LinearProgress
                variant={progress === null ? 'indeterminate' : 'determinate'}
                value={progress ?? undefined}
                aria-label="ZIP hazırlanıyor"
              />
            </>
          )}
          {job?.status === 'Completed' && job.fileId && (
            <Alert severity="success">
              {job.total} cari ekstresi hazır{job.fileName ? `: ${job.fileName}` : ''}.
            </Alert>
          )}
          {job?.status === 'Completed' && !job.fileId && (
            <Alert severity="info">
              {job.year} yılında hareketi veya devri olan cari yok; indirilecek ekstre yok.
            </Alert>
          )}
          {job?.status === 'Failed' && (
            <Alert severity="error">{job.error ?? 'Ekstreler hazırlanamadı.'}</Alert>
          )}
        </Box>
        {error && (
          <Alert severity="error" sx={{ mt: 2 }}>
            {getErrorMessage(error)}
          </Alert>
        )}
      </DialogContent>
      <DialogActions>
        <Button onClick={close}>Kapat</Button>
        {job?.status === 'Completed' && job.fileId ? (
          <Button
            variant="contained"
            startIcon={<FileDownloadOutlined />}
            disabled={downloadState.isLoading}
            onClick={async () => {
              const result = await download({
                fileId: job.fileId!,
                fileName: job.fileName ?? `Ekstreler-${job.year}.zip`,
              })
              if ('data' in result && result.data) saveDownloadedFile(result.data)
            }}
          >
            ZIP indir
          </Button>
        ) : (
          <Button
            variant="contained"
            disabled={running || startState.isLoading}
            onClick={async () => {
              reset()
              const result = await start(year)
              if ('data' in result && result.data) setStarted(result.data)
            }}
          >
            {job?.status === 'Failed' ? 'Tekrar dene' : 'Hazırla'}
          </Button>
        )}
      </DialogActions>
    </Dialog>
  )
}
