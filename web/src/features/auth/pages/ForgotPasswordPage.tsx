import { useEffect } from 'react'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Link from '@mui/material/Link'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Link as RouterLink } from 'react-router'
import { z } from 'zod'
import { getErrorMessage } from '@/shared/api/errors'
import { FormTextField } from '@/shared/components/FormTextField'
import { emailSchema } from '@/shared/validation/schemas'
import { useForgotPasswordMutation } from '../api'

const schema = z.object({ email: emailSchema })
type FormValues = z.infer<typeof schema>

export default function ForgotPasswordPage() {
  const [forgot, { isLoading, isSuccess, error }] = useForgotPasswordMutation()
  const { control, handleSubmit } = useForm<FormValues>({
    resolver: zodResolver(schema),
    defaultValues: { email: '' },
  })

  useEffect(() => {
    document.title = 'Şifremi unuttum — Mürekkep'
  }, [])

  const onSubmit = handleSubmit(async (values) => {
    await forgot(values)
  })

  return (
    <Stack component="form" onSubmit={onSubmit} noValidate spacing={2.5}>
      <Typography variant="h5" component="h1" sx={{ textAlign: 'center' }}>
        Şifremi unuttum
      </Typography>
      {isSuccess ? (
        // Kayıtlı olsun olmasın aynı mesaj: e-postanın sistemde olup olmadığı belli edilmez.
        <Alert severity="success">
          Bu e-posta adresi kayıtlıysa şifre sıfırlama bağlantısı gönderildi. Bağlantı 30 dakika
          geçerlidir.
        </Alert>
      ) : (
        <>
          <Typography color="text.secondary" variant="body2">
            Hesabınızın e-posta adresini girin; şifrenizi sıfırlamanız için bir bağlantı gönderelim.
          </Typography>
          {error && <Alert severity="error">{getErrorMessage(error)}</Alert>}
          <FormTextField
            control={control}
            name="email"
            label="E-posta"
            type="email"
            autoComplete="email"
            autoFocus
          />
          <Button type="submit" variant="contained" size="large" disabled={isLoading}>
            Bağlantı gönder
          </Button>
        </>
      )}
      <Link component={RouterLink} to="/giris" variant="body2" sx={{ textAlign: 'center' }}>
        Giriş ekranına dön
      </Link>
    </Stack>
  )
}
