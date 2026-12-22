import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Grid from '@mui/material/Grid'
import Stack from '@mui/material/Stack'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { getErrorMessage, type ApiError } from '@/shared/api/errors'
import { FormTextField } from '@/shared/components/FormTextField'
import { useServerFormErrors } from '@/shared/hooks/useServerFormErrors'
import {
  CARI_FIELDS,
  cariSchema,
  toCariFormValues,
  toCariInfo,
  type CariFormValues,
} from '../schema'
import type { CariInfo } from '../types'

interface CariFormProps {
  initial?: Partial<CariInfo> | null
  submitLabel: string
  busy?: boolean
  error?: ApiError
  onSubmit: (info: CariInfo) => void
  onCancel?: () => void
}

/** Cari ekle/düzenle formu. Zorunlu alanlar: ünvan ve vergi no (01-PROJE-TANIMI.md §4). */
export function CariForm({ initial, submitLabel, busy, error, onSubmit, onCancel }: CariFormProps) {
  const { control, handleSubmit, setError } = useForm<CariFormValues>({
    resolver: zodResolver(cariSchema),
    defaultValues: toCariFormValues(initial),
  })
  useServerFormErrors(error, setError, CARI_FIELDS)

  return (
    <Stack
      component="form"
      noValidate
      spacing={2}
      onSubmit={handleSubmit((v) => onSubmit(toCariInfo(v)))}
    >
      {error && <Alert severity="error">{getErrorMessage(error)}</Alert>}
      <Grid container spacing={2}>
        <Grid size={12}>
          <FormTextField control={control} name="title" label="Ünvan" required autoFocus />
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
        <Grid size={{ xs: 12, sm: 6 }}>
          <FormTextField control={control} name="email" label="E-posta" type="email" />
        </Grid>
        <Grid size={{ xs: 12, sm: 6 }}>
          <FormTextField control={control} name="phone" label="Telefon" type="tel" />
        </Grid>
        <Grid size={{ xs: 12, sm: 6 }}>
          <FormTextField control={control} name="contactPerson" label="Yetkili kişi" />
        </Grid>
        <Grid size={{ xs: 6, sm: 3 }}>
          <FormTextField control={control} name="city" label="İl" />
        </Grid>
        <Grid size={{ xs: 6, sm: 3 }}>
          <FormTextField control={control} name="district" label="İlçe" />
        </Grid>
        <Grid size={12}>
          <FormTextField control={control} name="address" label="Adres" multiline minRows={2} />
        </Grid>
        <Grid size={12}>
          <FormTextField control={control} name="note" label="Not" multiline minRows={2} />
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
