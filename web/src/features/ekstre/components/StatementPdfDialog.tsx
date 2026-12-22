import { useState } from 'react'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogTitle from '@mui/material/DialogTitle'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import PictureAsPdfOutlined from '@mui/icons-material/PictureAsPdfOutlined'
import { getErrorMessage } from '@/shared/api/errors'
import { saveDownloadedFile, todayIstanbul } from '@/shared/utils'
import { useDownloadStatementPdfMutation } from '../api'
import { statementYears } from '../constants'

interface StatementPdfDialogProps {
  open: boolean
  cariId: string
  cariTitle: string
  onClose: () => void
}

/** Seçilen yılın cari ekstresini PDF olarak indirir (01-PROJE-TANIMI.md §8). */
export function StatementPdfDialog({ open, cariId, cariTitle, onClose }: StatementPdfDialogProps) {
  const currentYear = Number(todayIstanbul().slice(0, 4))
  const [year, setYear] = useState(currentYear)
  const [download, { isLoading, error, reset }] = useDownloadStatementPdfMutation()

  const close = () => {
    reset()
    onClose()
  }

  return (
    <Dialog
      open={open}
      onClose={isLoading ? undefined : close}
      maxWidth="xs"
      fullWidth
      aria-labelledby="ekstre-pdf-title"
    >
      <DialogTitle id="ekstre-pdf-title">Ekstre PDF</DialogTitle>
      <DialogContent>
        <Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
          {cariTitle} carisinin seçilen yıla ait devir, hareketler ve kapanış bakiyesi.
        </Typography>
        <TextField
          select
          fullWidth
          label="Yıl"
          value={year}
          onChange={(e) => setYear(Number(e.target.value))}
          slotProps={{ select: { native: true }, inputLabel: { shrink: true } }}
        >
          {statementYears(currentYear).map((y) => (
            <option key={y} value={y}>
              {y}
            </option>
          ))}
        </TextField>
        {error && (
          <Alert severity="error" sx={{ mt: 2 }}>
            {getErrorMessage(error)}
          </Alert>
        )}
      </DialogContent>
      <DialogActions>
        <Button onClick={close} disabled={isLoading}>
          Kapat
        </Button>
        <Button
          variant="contained"
          startIcon={<PictureAsPdfOutlined />}
          disabled={isLoading}
          onClick={async () => {
            const result = await download({ cariId, year })
            if ('data' in result && result.data) {
              saveDownloadedFile(result.data)
              close()
            }
          }}
        >
          {isLoading ? 'Hazırlanıyor…' : 'PDF indir'}
        </Button>
      </DialogActions>
    </Dialog>
  )
}
