import { useEffect } from 'react'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Link from '@mui/material/Link'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Link as RouterLink, useSearchParams } from 'react-router'
import { z } from 'zod'
import { getErrorMessage } from '@/shared/api/errors'
import { FormTextField } from '@/shared/components/FormTextField'
import { useServerFormErrors } from '@/shared/hooks/useServerFormErrors'
import { passwordSchema } from '@/shared/validation/schemas'
import { useResetPasswordMutation } from '../api'

const schema = z
  .object({ newPassword: passwordSchema, confirmPassword: z.string() })
  .refine((v) => v.newPassword === v.confirmPassword, {
    path: ['confirmPassword'],
    message: 'Şifreler aynı değil.',
  })
type FormValues = z.infer<typeof schema>

export default function ResetPasswordPage() {
  const [params] = useSearchParams()
  const token = params.get('token') ?? ''
  const [reset, { isLoading, isSuccess, error }] = useResetPasswordMutation()
  const { control, handleSubmit, setError } = useForm<FormValues>({
    resolver: zodResolver(schema),
    defaultValues: { newPassword: '', confirmPassword: '' },
  })
  useServerFormErrors(error, setError, ['newPassword'])

  useEffect(() => {
    document.title = 'Şifre sıfırla — Mürekkep'
  }, [])

  const onSubmit = handleSubmit(async ({ newPassword }) => {
    await reset({ token, newPassword })
  })

  return (
    <Stack component="form" onSubmit={onSubmit} noValidate spacing={2.5}>
      <Typography variant="h5" component="h1" sx={{ textAlign: 'center' }}>
        Yeni şifre belirle
      </Typography>
      {!token ? (
        <Alert severity="error">
          Bağlantı geçersiz. Lütfen yeni bir şifre sıfırlama bağlantısı isteyin.
        </Alert>
      ) : isSuccess ? (
        <Alert severity="success">
          Şifreniz değiştirildi. Yeni şifrenizle giriş yapabilirsiniz.
        </Alert>
      ) : (
        <>
          {error && <Alert severity="error">{getErrorMessage(error)}</Alert>}
          <FormTextField
            control={control}
            name="newPassword"
            label="Yeni şifre"
            type="password"
            autoComplete="new-password"
            helperText="En az 8 karakter; harf ve rakam içermeli."
            autoFocus
          />
          <FormTextField
            control={control}
            name="confirmPassword"
            label="Yeni şifre (tekrar)"
            type="password"
            autoComplete="new-password"
          />
          <Button type="submit" variant="contained" size="large" disabled={isLoading}>
            Şifreyi kaydet
          </Button>
        </>
      )}
      <Stack direction="row" sx={{ justifyContent: 'space-between' }}>
        <Link component={RouterLink} to="/giris" variant="body2">
          Giriş ekranı
        </Link>
        {!isSuccess && (
          <Link component={RouterLink} to="/sifremi-unuttum" variant="body2">
            Yeni bağlantı iste
          </Link>
        )}
      </Stack>
    </Stack>
  )
}
