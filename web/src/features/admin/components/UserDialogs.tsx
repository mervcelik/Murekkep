import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogTitle from '@mui/material/DialogTitle'
import Stack from '@mui/material/Stack'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { getErrorMessage, type ApiError } from '@/shared/api/errors'
import { FormTextField } from '@/shared/components/FormTextField'
import { useServerFormErrors } from '@/shared/hooks/useServerFormErrors'
import { createUserSchema, resetUserPasswordSchema } from '../schema'
import type { CreateUserRequest } from '../types'

const PASSWORD_HINT = 'En az 8 karakter; harf ve rakam. Kullanıcı ilk girişte değiştirmek zorunda.'

interface CreateUserDialogProps {
  open: boolean
  busy?: boolean
  error?: ApiError
  onSubmit: (values: CreateUserRequest) => void
  onClose: () => void
}

export function CreateUserDialog({ open, busy, error, onSubmit, onClose }: CreateUserDialogProps) {
  const { control, handleSubmit, setError, reset } = useForm<CreateUserRequest>({
    resolver: zodResolver(createUserSchema),
    defaultValues: { fullName: '', email: '', temporaryPassword: '' },
  })
  useServerFormErrors(error, setError, ['fullName', 'email', 'temporaryPassword'])

  const close = () => {
    reset()
    onClose()
  }

  return (
    <Dialog open={open} onClose={busy ? undefined : close} fullWidth maxWidth="xs">
      <Stack component="form" noValidate onSubmit={handleSubmit(onSubmit)}>
        <DialogTitle>Kullanıcı ekle</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ pt: 1 }}>
            {error && <Alert severity="error">{getErrorMessage(error)}</Alert>}
            <FormTextField control={control} name="fullName" label="Ad soyad" required autoFocus />
            <FormTextField control={control} name="email" label="E-posta" type="email" required />
            <FormTextField
              control={control}
              name="temporaryPassword"
              label="Geçici şifre"
              required
              helperText={PASSWORD_HINT}
            />
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={close} disabled={busy}>
            Vazgeç
          </Button>
          <Button type="submit" variant="contained" disabled={busy}>
            Ekle
          </Button>
        </DialogActions>
      </Stack>
    </Dialog>
  )
}

interface ResetPasswordDialogProps {
  open: boolean
  userName: string
  busy?: boolean
  error?: ApiError
  onSubmit: (temporaryPassword: string) => void
  onClose: () => void
}

export function ResetUserPasswordDialog({
  open,
  userName,
  busy,
  error,
  onSubmit,
  onClose,
}: ResetPasswordDialogProps) {
  const { control, handleSubmit, setError, reset } = useForm<{ temporaryPassword: string }>({
    resolver: zodResolver(resetUserPasswordSchema),
    defaultValues: { temporaryPassword: '' },
  })
  useServerFormErrors(error, setError, ['temporaryPassword'])

  const close = () => {
    reset()
    onClose()
  }

  return (
    <Dialog open={open} onClose={busy ? undefined : close} fullWidth maxWidth="xs">
      <Stack
        component="form"
        noValidate
        onSubmit={handleSubmit((v) => onSubmit(v.temporaryPassword))}
      >
        <DialogTitle>Şifre sıfırla</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ pt: 1 }}>
            <Alert severity="info">
              {userName} için yeni geçici şifre belirleyin. Kullanıcının açık oturumları kapanır.
            </Alert>
            {error && <Alert severity="error">{getErrorMessage(error)}</Alert>}
            <FormTextField
              control={control}
              name="temporaryPassword"
              label="Geçici şifre"
              required
              autoFocus
              helperText={PASSWORD_HINT}
            />
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={close} disabled={busy}>
            Vazgeç
          </Button>
          <Button type="submit" variant="contained" disabled={busy}>
            Şifreyi sıfırla
          </Button>
        </DialogActions>
      </Stack>
    </Dialog>
  )
}
