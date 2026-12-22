import Dialog from '@mui/material/Dialog'
import DialogContent from '@mui/material/DialogContent'
import DialogTitle from '@mui/material/DialogTitle'
import useMediaQuery from '@mui/material/useMediaQuery'
import { useTheme } from '@mui/material/styles'
import type { ApiError } from '@/shared/api/errors'
import type { CariInfo } from '../types'
import { CariForm } from './CariForm'

interface CariFormDialogProps {
  open: boolean
  title: string
  initial?: Partial<CariInfo> | null
  submitLabel: string
  busy?: boolean
  error?: ApiError
  onSubmit: (info: CariInfo) => void
  onClose: () => void
}

/** Cari ekle/düzenle penceresi; küçük ekranda tam ekran. */
export function CariFormDialog({ open, title, onClose, ...form }: CariFormDialogProps) {
  const theme = useTheme()
  const fullScreen = useMediaQuery(theme.breakpoints.down('sm'))
  return (
    <Dialog
      open={open}
      onClose={form.busy ? undefined : onClose}
      fullWidth
      maxWidth="sm"
      fullScreen={fullScreen}
    >
      <DialogTitle>{title}</DialogTitle>
      <DialogContent>{open && <CariForm {...form} onCancel={onClose} />}</DialogContent>
    </Dialog>
  )
}
