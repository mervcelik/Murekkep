import { useEffect } from 'react'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Checkbox from '@mui/material/Checkbox'
import FormControlLabel from '@mui/material/FormControlLabel'
import Link from '@mui/material/Link'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { zodResolver } from '@hookform/resolvers/zod'
import { Controller, useForm } from 'react-hook-form'
import { Link as RouterLink, Navigate, useLocation, useNavigate } from 'react-router'
import { z } from 'zod'
import { useAppDispatch, useAppSelector } from '@/app/hooks'
import { useRestoreSessionMutation } from '@/shared/api/baseApi'
import { getErrorMessage } from '@/shared/api/errors'
import { noticeDismissed, selectAuth } from '@/shared/auth/slice'
import { FormTextField } from '@/shared/components/FormTextField'
import { useLoginMutation } from '../api'
import { SessionLoading } from '../components/RequireAuth'
import { CHANGE_PASSWORD_PATH, redirectAfterLogin } from '../homePath'

const schema = z.object({
  email: z.string().trim().min(1, 'E-posta boş olamaz.'),
  password: z.string().min(1, 'Şifre boş olamaz.'),
  rememberMe: z.boolean(),
})
type FormValues = z.infer<typeof schema>

export default function GirisPage() {
  const { status, user, notice } = useAppSelector(selectAuth)
  const dispatch = useAppDispatch()
  const navigate = useNavigate()
  const location = useLocation()
  const from = (location.state as { from?: string } | null)?.from ?? null
  const [restore] = useRestoreSessionMutation()
  const [login, { isLoading, error }] = useLoginMutation()

  const { control, handleSubmit } = useForm<FormValues>({
    resolver: zodResolver(schema),
    // K-063: varsayılan işaretsiz (ortak bilgisayarda oturum açık kalmasın).
    defaultValues: { email: '', password: '', rememberMe: false },
  })

  useEffect(() => {
    document.title = 'Giriş — Mürekkep'
    // Açık oturum varsa (cookie) kullanıcıyı tekrar giriş yaptırmadan yönlendir.
    if (status === 'unknown') void restore()
  }, [status, restore])

  if (status === 'unknown') return <SessionLoading />
  if (status === 'authenticated' && user) {
    return (
      <Navigate
        to={user.mustChangePassword ? CHANGE_PASSWORD_PATH : redirectAfterLogin(user, from)}
        replace
      />
    )
  }

  const onSubmit = handleSubmit(async (values) => {
    dispatch(noticeDismissed())
    const result = await login(values)
    if ('data' in result && result.data) {
      const next = result.data.user.mustChangePassword
        ? CHANGE_PASSWORD_PATH
        : redirectAfterLogin(result.data.user, from)
      void navigate(next, { replace: true })
    }
  })

  return (
    <Stack component="form" onSubmit={onSubmit} noValidate spacing={2.5}>
      <Typography variant="h5" component="h1" sx={{ textAlign: 'center' }}>
        Giriş yap
      </Typography>
      {notice && !error && <Alert severity="info">{notice}</Alert>}
      {error && <Alert severity="error">{getErrorMessage(error)}</Alert>}
      <FormTextField
        control={control}
        name="email"
        label="E-posta"
        type="email"
        autoComplete="username"
        autoFocus
      />
      <FormTextField
        control={control}
        name="password"
        label="Şifre"
        type="password"
        autoComplete="current-password"
      />
      <Controller
        control={control}
        name="rememberMe"
        render={({ field }) => (
          <FormControlLabel
            sx={{ mt: -1, alignItems: 'flex-start' }}
            control={
              <Checkbox
                sx={{ mt: -1 }}
                checked={field.value}
                onChange={(e) => field.onChange(e.target.checked)}
                onBlur={field.onBlur}
                slotProps={{ input: { ref: field.ref } }}
              />
            }
            label={
              <span>
                Beni hatırla
                <Typography
                  component="span"
                  variant="caption"
                  color="text.secondary"
                  sx={{ display: 'block' }}
                >
                  Bu cihazda 14 gün oturum açık kalır. Ortak bilgisayarda işaretlemeyin.
                </Typography>
              </span>
            }
          />
        )}
      />
      <Button type="submit" variant="contained" size="large" disabled={isLoading}>
        {isLoading ? 'Giriş yapılıyor…' : 'Giriş yap'}
      </Button>
      <Stack direction="row" sx={{ justifyContent: 'space-between' }}>
        <Link component={RouterLink} to="/sifremi-unuttum" variant="body2">
          Şifremi unuttum
        </Link>
        <Link component={RouterLink} to="/" variant="body2">
          Ana sayfa
        </Link>
      </Stack>
    </Stack>
  )
}
