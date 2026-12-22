import { useEffect } from 'react'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { useNavigate } from 'react-router'
import { z } from 'zod'
import { useAppSelector } from '@/app/hooks'
import { getErrorMessage } from '@/shared/api/errors'
import { selectCurrentUser } from '@/shared/auth/slice'
import { FormTextField } from '@/shared/components/FormTextField'
import { useServerFormErrors } from '@/shared/hooks/useServerFormErrors'
import { passwordSchema } from '@/shared/validation/schemas'
import { useChangePasswordMutation, useLogoutMutation } from '../api'
import { homePathFor } from '../homePath'

const schema = z
  .object({
    currentPassword: z.string().min(1, 'Mevcut şifre boş olamaz.'),
    newPassword: passwordSchema,
    confirmPassword: z.string(),
  })
  .refine((v) => v.newPassword === v.confirmPassword, {
    path: ['confirmPassword'],
    message: 'Şifreler aynı değil.',
  })
  .refine((v) => v.newPassword !== v.currentPassword, {
    path: ['newPassword'],
    message: 'Yeni şifre mevcut şifreyle aynı olamaz.',
  })
type FormValues = z.infer<typeof schema>

/**
 * Şifre değiştir. Geçici şifreyle giren kullanıcı buraya zorunlu yönlenir (K-051).
 * Başarılı olunca diğer cihazlardaki oturumlar düşer, bu cihazda devam edilir.
 */
export default function ChangePasswordPage() {
  const user = useAppSelector(selectCurrentUser)
  const navigate = useNavigate()
  const [changePassword, { isLoading, error }] = useChangePasswordMutation()
  const [logout] = useLogoutMutation()
  const forced = user?.mustChangePassword ?? false
  const { control, handleSubmit, setError } = useForm<FormValues>({
    resolver: zodResolver(schema),
    defaultValues: { currentPassword: '', newPassword: '', confirmPassword: '' },
  })
  useServerFormErrors(error, setError, ['currentPassword', 'newPassword'])

  useEffect(() => {
    document.title = 'Şifre değiştir — Mürekkep'
  }, [])

  const onSubmit = handleSubmit(async ({ currentPassword, newPassword }) => {
    const result = await changePassword({ currentPassword, newPassword })
    if ('data' in result && result.data)
      void navigate(homePathFor(result.data.user), {
        replace: true,
        state: { passwordChanged: true },
      })
  })

  return (
    <Stack component="form" onSubmit={onSubmit} noValidate spacing={2.5}>
      <Typography variant="h5" component="h1" sx={{ textAlign: 'center' }}>
        Şifre değiştir
      </Typography>
      {forced && (
        <Alert severity="warning">
          Yönetici tarafından verilen geçici şifreyle giriş yaptınız. Devam etmek için kendi
          şifrenizi belirleyin.
        </Alert>
      )}
      {error && <Alert severity="error">{getErrorMessage(error)}</Alert>}
      <FormTextField
        control={control}
        name="currentPassword"
        label={forced ? 'Geçici şifre' : 'Mevcut şifre'}
        type="password"
        autoComplete="current-password"
        autoFocus
      />
      <FormTextField
        control={control}
        name="newPassword"
        label="Yeni şifre"
        type="password"
        autoComplete="new-password"
        helperText="En az 8 karakter; harf ve rakam içermeli."
      />
      <FormTextField
        control={control}
        name="confirmPassword"
        label="Yeni şifre (tekrar)"
        type="password"
        autoComplete="new-password"
      />
      <Button type="submit" variant="contained" size="large" disabled={isLoading}>
        Şifreyi değiştir
      </Button>
      {forced ? (
        <Button onClick={() => void logout().then(() => navigate('/giris', { replace: true }))}>
          Çıkış yap
        </Button>
      ) : (
        user && <Button onClick={() => void navigate(homePathFor(user))}>Vazgeç</Button>
      )}
    </Stack>
  )
}
