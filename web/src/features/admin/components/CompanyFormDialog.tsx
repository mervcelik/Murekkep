import Dialog from '@mui/material/Dialog'
import DialogContent from '@mui/material/DialogContent'
import DialogTitle from '@mui/material/DialogTitle'
import useMediaQuery from '@mui/material/useMediaQuery'
import { useTheme } from '@mui/material/styles'
import { CompanyInfoForm, type CompanyInfo } from '@/features/company'
import type { ApiError } from '@/shared/api/errors'

interface CompanyFormDialogProps {
  open: boolean
  title: string
  initial?: Partial<CompanyInfo> | null
  submitLabel: string
  busy?: boolean
  error?: ApiError
  onSubmit: (info: CompanyInfo) => void
  onClose: () => void
}

/** Şirket oluştur/düzenle penceresi; küçük ekranda tam ekran. */
export function CompanyFormDialog({ open, title, onClose, ...form }: CompanyFormDialogProps) {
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
      <DialogContent>
        {/* key: pencere her açıldığında form başlangıç değerlerine döner */}
        {open && <CompanyInfoForm key={String(open)} {...form} onCancel={onClose} />}
      </DialogContent>
    </Dialog>
  )
}
