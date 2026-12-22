import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Grid from '@mui/material/Grid'
import Stack from '@mui/material/Stack'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { getErrorMessage, type ApiError } from '@/shared/api/errors'
import { FormTextField } from '@/shared/components/FormTextField'
import { useServerFormErrors } from '@/shared/hooks/useServerFormErrors'
import type { CompanyInfo } from '../types'
import {
  COMPANY_INFO_FIELDS,
  companyInfoSchema,
  toCompanyInfo,
  toFormValues,
  type CompanyInfoFormValues,
} from '../schema'

interface CompanyInfoFormProps {
  initial?: Partial<CompanyInfo> | null
  submitLabel: string
  busy?: boolean
  error?: ApiError
  onSubmit: (info: CompanyInfo) => void
  onCancel?: () => void
}

/** Şirket bilgileri formu — şirket ekranında ve admin panelinde ortak. */
export function CompanyInfoForm({
  initial,
  submitLabel,
  busy,
  error,
  onSubmit,
  onCancel,
}: CompanyInfoFormProps) {
  const { control, handleSubmit, setError } = useForm<CompanyInfoFormValues>({
    resolver: zodResolver(companyInfoSchema),
    defaultValues: toFormValues(initial),
  })
  useServerFormErrors(error, setError, COMPANY_INFO_FIELDS)

  return (
    <Stack
      component="form"
      noValidate
      spacing={2}
      onSubmit={handleSubmit((v) => onSubmit(toCompanyInfo(v)))}
    >
      {error && <Alert severity="error">{getErrorMessage(error)}</Alert>}
      <Grid container spacing={2}>
        <Grid size={12}>
          <FormTextField control={control} name="title" label="Ünvan" required />
        </Grid>
        <Grid size={{ xs: 12, sm: 6 }}>
          <FormTextField
            control={control}
            name="taxNumber"
            label="Vergi No / TCKN"
            required
            slotProps={{ htmlInput: { inputMode: 'numeric', maxLength: 11 } }}
          />
        </Grid>
        <Grid size={{ xs: 12, sm: 6 }}>
          <FormTextField control={control} name="taxOffice" label="Vergi dairesi" />
        </Grid>
        <Grid size={12}>
          <FormTextField control={control} name="address" label="Adres" multiline minRows={2} />
        </Grid>
        <Grid size={{ xs: 12, sm: 6 }}>
          <FormTextField control={control} name="city" label="İl" />
        </Grid>
        <Grid size={{ xs: 12, sm: 6 }}>
          <FormTextField control={control} name="district" label="İlçe" />
        </Grid>
        <Grid size={{ xs: 12, sm: 6 }}>
          <FormTextField control={control} name="phone" label="Telefon" type="tel" />
        </Grid>
        <Grid size={{ xs: 12, sm: 6 }}>
          <FormTextField control={control} name="email" label="E-posta" type="email" />
        </Grid>
      </Grid>
      <Stack direction="row" spacing={1} sx={{ justifyContent: 'flex-end' }}>
        {onCancel && (
          <Button onClick={onCancel} disabled={busy}>
            Vazgeç
          </Button>
        )}
        <Button type="submit" variant="contained" disabled={busy}>
          {submitLabel}
        </Button>
      </Stack>
    </Stack>
  )
}
