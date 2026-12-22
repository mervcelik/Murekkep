import { useEffect, useState } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import FormControlLabel from '@mui/material/FormControlLabel'
import Grid from '@mui/material/Grid'
import MenuItem from '@mui/material/MenuItem'
import Paper from '@mui/material/Paper'
import Skeleton from '@mui/material/Skeleton'
import Stack from '@mui/material/Stack'
import Switch from '@mui/material/Switch'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import SendOutlined from '@mui/icons-material/SendOutlined'
import { zodResolver } from '@hookform/resolvers/zod'
import { Controller, useForm, useWatch } from 'react-hook-form'
import { z } from 'zod'
import { useAppSelector } from '@/app/hooks'
import { getErrorMessage, getFieldErrors } from '@/shared/api/errors'
import { FormTextField } from '@/shared/components/FormTextField'
import { useServerFormErrors } from '@/shared/hooks/useServerFormErrors'
import {
  useGetMailSettingsQuery,
  useSendTestMailMutation,
  useUpdateMailSettingsMutation,
} from '../api'
import { SECURITY_LABELS } from '../constants'
import { isEmail } from '../render'
import type { MailSecurity, MailSettings, MailSettingsInput } from '../types'

const schema = z.object({
  host: z
    .string()
    .trim()
    .min(1, 'SMTP sunucusunu girin.')
    .regex(
      /^[A-Za-z0-9]([A-Za-z0-9.-]*[A-Za-z0-9])?$/,
      'Sadece sunucu adını girin (ör. smtp.gmail.com).',
    ),
  port: z
    .string()
    .regex(/^\d{1,5}$/, 'Port 1 ile 65535 arasında olmalı.')
    .refine((v) => {
      const n = Number(v)
      return n >= 1 && n <= 65535
    }, 'Port 1 ile 65535 arasında olmalı.'),
  security: z.enum(['None', 'SslOnConnect', 'StartTls']),
  username: z.string().trim().max(256),
  password: z.string().max(256),
  fromName: z.string().trim().max(100),
  fromAddress: z
    .string()
    .trim()
    .min(1, 'Gönderen e-posta adresini girin.')
    .refine(isEmail, 'Geçerli bir e-posta adresi girin.'),
  bccSelfByDefault: z.boolean(),
})

type FormValues = z.infer<typeof schema>

const SERVER_FIELDS = ['host', 'port', 'username', 'password', 'fromName', 'fromAddress'] as const

const toForm = (s: MailSettings): FormValues => ({
  host: s.host,
  port: String(s.port),
  security: s.security,
  username: s.username ?? '',
  password: '',
  fromName: s.fromName,
  fromAddress: s.fromAddress,
  bccSelfByDefault: s.bccSelfByDefault,
})

const toInput = (v: FormValues): MailSettingsInput => ({
  host: v.host.trim(),
  port: Number(v.port),
  security: v.security,
  username: v.username.trim() || null,
  password: v.password || null,
  fromName: v.fromName.trim() || null,
  fromAddress: v.fromAddress.trim(),
  bccSelfByDefault: v.bccSelfByDefault,
})

/** Şirketin SMTP hesabı (01-PROJE-TANIMI.md §11). Şifre hiç gösterilmez; boş bırakılırsa kayıtlı şifre korunur. */
export function MailSettingsForm() {
  const { data, isLoading, error } = useGetMailSettingsQuery()

  if (isLoading) return <Skeleton variant="rounded" height={420} />
  if (error || !data) return <Alert severity="error">{getErrorMessage(error)}</Alert>
  return <SettingsEditor settings={data} />
}

function SettingsEditor({ settings }: { settings: MailSettings }) {
  const userEmail = useAppSelector((s) => s.auth.user?.email) ?? ''
  const [update, updateState] = useUpdateMailSettingsMutation()
  const [sendTest, testState] = useSendTestMailMutation()
  const [testTo, setTestTo] = useState(userEmail)
  const [saved, setSaved] = useState(false)
  const { control, handleSubmit, setError, reset, trigger, getValues } = useForm<FormValues>({
    resolver: zodResolver(schema),
    defaultValues: toForm(settings),
  })
  useServerFormErrors(updateState.error, setError, SERVER_FIELDS)
  useServerFormErrors(testState.error, setError, SERVER_FIELDS)
  const username = useWatch({ control, name: 'username' })

  useEffect(() => reset(toForm(settings)), [settings, reset])

  const onSave = handleSubmit(async (values) => {
    setSaved(false)
    const r = await update(toInput(values))
    if ('data' in r) setSaved(true)
  })

  const onTest = async () => {
    if (!(await trigger()) || !isEmail(testTo)) return
    const input = toInput(getValues())
    await sendTest({
      host: input.host,
      port: input.port,
      security: input.security,
      username: input.username,
      password: input.password,
      fromName: input.fromName,
      fromAddress: input.fromAddress,
      to: testTo.trim(),
    })
  }

  return (
    <Stack spacing={2}>
      <Alert severity="info">
        Mailler şirketinizin kendi e-posta hesabından gönderilir. <strong>Gmail</strong>:
        smtp.gmail.com, 587, STARTTLS. <strong>Outlook / Office 365</strong>: smtp.office365.com,
        587, STARTTLS. Bu hizmetlerde normal şifre yerine hesap ayarlarından alınan{' '}
        <strong>uygulama şifresi</strong> girilmelidir (iki adımlı doğrulama açık olmalıdır).
      </Alert>

      <Paper variant="outlined" component="form" noValidate onSubmit={onSave} sx={{ p: 2 }}>
        <Typography variant="subtitle1" sx={{ mb: 2 }}>
          SMTP hesabı
        </Typography>
        <Grid container spacing={2}>
          <Grid size={{ xs: 12, md: 6 }}>
            <FormTextField
              control={control}
              name="host"
              label="SMTP sunucusu"
              required
              placeholder="smtp.ornek.com"
            />
          </Grid>
          <Grid size={{ xs: 6, md: 2 }}>
            <FormTextField
              control={control}
              name="port"
              label="Port"
              required
              slotProps={{ htmlInput: { inputMode: 'numeric' } }}
            />
          </Grid>
          <Grid size={{ xs: 6, md: 4 }}>
            <Controller
              control={control}
              name="security"
              render={({ field }) => (
                <TextField {...field} select label="Güvenlik" fullWidth>
                  {(Object.keys(SECURITY_LABELS) as MailSecurity[]).map((k) => (
                    <MenuItem key={k} value={k}>
                      {SECURITY_LABELS[k]}
                    </MenuItem>
                  ))}
                </TextField>
              )}
            />
          </Grid>
          <Grid size={{ xs: 12, md: 6 }}>
            <FormTextField
              control={control}
              name="username"
              label="Kullanıcı adı"
              autoComplete="off"
              helperText="Genelde e-posta adresinizdir."
            />
          </Grid>
          <Grid size={{ xs: 12, md: 6 }}>
            <FormTextField
              control={control}
              name="password"
              label="Şifre"
              type="password"
              autoComplete="new-password"
              disabled={!username.trim()}
              helperText={
                settings.hasPassword
                  ? 'Kayıtlı şifre var; değiştirmek için yeni şifreyi yazın, boş bırakırsanız korunur.'
                  : 'Uygulama şifresi önerilir.'
              }
            />
          </Grid>
          <Grid size={{ xs: 12, md: 6 }}>
            <FormTextField
              control={control}
              name="fromName"
              label="Gönderen adı"
              helperText="Boşsa şirket ünvanı kullanılır."
            />
          </Grid>
          <Grid size={{ xs: 12, md: 6 }}>
            <FormTextField
              control={control}
              name="fromAddress"
              label="Gönderen e-posta"
              required
              type="email"
            />
          </Grid>
          <Grid size={12}>
            <Controller
              control={control}
              name="bccSelfByDefault"
              render={({ field }) => (
                <FormControlLabel
                  control={
                    <Switch
                      checked={field.value}
                      onChange={(e) => field.onChange(e.target.checked)}
                    />
                  }
                  label='Gönderim penceresinde "Bana da gizli kopya gönder" işaretli gelsin'
                />
              )}
            />
          </Grid>
        </Grid>
        {updateState.error && Object.keys(getFieldErrors(updateState.error)).length === 0 && (
          <Alert severity="error" sx={{ mt: 2 }}>
            {getErrorMessage(updateState.error)}
          </Alert>
        )}
        {saved && !updateState.error && (
          <Alert severity="success" sx={{ mt: 2 }}>
            SMTP ayarları kaydedildi.
          </Alert>
        )}
        <Box sx={{ mt: 2, display: 'flex', gap: 1, justifyContent: 'flex-end' }}>
          <Button type="submit" variant="contained" disabled={updateState.isLoading}>
            Kaydet
          </Button>
        </Box>
      </Paper>

      <Paper variant="outlined" component="section" aria-label="Test maili" sx={{ p: 2 }}>
        <Typography variant="subtitle1">Test maili</Typography>
        <Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
          Formdaki ayarlarla (kaydetmeden) bir deneme maili gönderir. Günlük gönderim hakkı:{' '}
          {settings.remainingToday} / {settings.dailyLimit}.
        </Typography>
        <Stack
          direction={{ xs: 'column', sm: 'row' }}
          spacing={1}
          sx={{ alignItems: { sm: 'flex-start' } }}
        >
          <TextField
            label="Alıcı"
            type="email"
            value={testTo}
            onChange={(e) => setTestTo(e.target.value)}
            error={testTo !== '' && !isEmail(testTo)}
            helperText={
              testTo !== '' && !isEmail(testTo) ? 'Geçerli bir e-posta adresi girin.' : ' '
            }
          />
          <Button
            variant="outlined"
            startIcon={<SendOutlined />}
            onClick={() => void onTest()}
            disabled={testState.isLoading || !isEmail(testTo)}
            sx={{ flexShrink: 0, mt: { sm: 0.25 } }}
          >
            Test maili gönder
          </Button>
        </Stack>
        {testState.isSuccess && (
          <Alert severity="success">Test maili gönderildi: {testState.data.to.join(', ')}</Alert>
        )}
        {testState.error && Object.keys(getFieldErrors(testState.error)).length === 0 && (
          <Alert severity="error">{getErrorMessage(testState.error)}</Alert>
        )}
      </Paper>
    </Stack>
  )
}
