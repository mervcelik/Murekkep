import { useEffect, useState } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Grid from '@mui/material/Grid'
import Paper from '@mui/material/Paper'
import ToggleButton from '@mui/material/ToggleButton'
import ToggleButtonGroup from '@mui/material/ToggleButtonGroup'
import Typography from '@mui/material/Typography'
import useMediaQuery from '@mui/material/useMediaQuery'
import { useTheme } from '@mui/material/styles'
import { zodResolver } from '@hookform/resolvers/zod'
import { Controller, useFieldArray, useForm, useWatch, type Path } from 'react-hook-form'
import { getErrorCode, getErrorMessage, getFieldErrors, type ApiError } from '@/shared/api/errors'
import { FormTextField } from '@/shared/components/FormTextField'
import { WITHHOLDING_TENTHS } from '../constants'
import { useInvoiceTotals } from '../hooks/useInvoiceTotals'
import { formToInput, invoiceFormSchema, type InvoiceFormValues } from '../schema'
import type { InvoiceInput, InvoiceSource } from '../types'
import { CariPicker, type CariOption } from '@/features/cariler'
import { InvoiceLinesEditor } from './InvoiceLinesEditor'
import { NewCariFields } from './NewCariFields'
import { InvoiceTotalsPanel } from './InvoiceTotalsPanel'

interface InvoiceFormProps {
  initial: InvoiceFormValues
  initialCari: CariOption | null
  submitLabel: string
  busy: boolean
  error: ApiError
  onSubmit: (input: InvoiceInput) => void
  onCancel: () => void
  /** XML'den girişte "Xml"; verilmezse sunucu "Manual" sayar. */
  source?: InvoiceSource
}

/** Sunucu alan adı ("lines[0].unitPrice") → form alan adı ("lines.0.unitPrice"). */
const toFormPath = (key: string) => key.replace(/\[(\d+)\]/g, '.$1')

/**
 * Fatura formu: başlık bilgileri, cari seçici, dinamik kalemler, anlık toplam ve KDV dökümü.
 * Toplamlar sadece gösterim içindir; sunucu kayıtta aynı kurallarla yeniden hesaplar.
 */
export function InvoiceForm({
  initial,
  initialCari,
  submitLabel,
  busy,
  error,
  onSubmit,
  onCancel,
  source,
}: InvoiceFormProps) {
  const theme = useTheme()
  const isDesktop = useMediaQuery(theme.breakpoints.up('md'))
  const [cari, setCari] = useState<CariOption | null>(initialCari)
  const { control, handleSubmit, setError, setValue, formState } = useForm<InvoiceFormValues>({
    resolver: zodResolver(invoiceFormSchema),
    defaultValues: initial,
  })
  const { fields, append, remove } = useFieldArray({ control, name: 'lines' })
  const lines = useWatch({ control, name: 'lines' })
  const withholding = useWatch({ control, name: 'withholdingTenths' })
  const creatingCari = useWatch({ control, name: 'newCari' }) !== null
  const withholdingTenths = withholding ? Number(withholding) : null
  const totals = useInvoiceTotals(lines, withholdingTenths)

  useEffect(() => {
    if (!error) return
    const code = getErrorCode(error)
    if (code === 'INVOICE_NO_EXISTS')
      setError('invoiceNo', { type: 'server', message: getErrorMessage(error) })
    if (code === 'INVOICE_ETTN_EXISTS')
      setError('ettn', { type: 'server', message: getErrorMessage(error) })
    if (code === 'CARI_TAX_NUMBER_EXISTS')
      setError('newCari.taxNumber', { type: 'server', message: getErrorMessage(error) })
    for (const [key, message] of Object.entries(getFieldErrors(error)))
      if (key) setError(toFormPath(key) as Path<InvoiceFormValues>, { type: 'server', message })
  }, [error, setError])

  const showGeneralError =
    error &&
    !['INVOICE_NO_EXISTS', 'INVOICE_ETTN_EXISTS', 'CARI_TAX_NUMBER_EXISTS'].includes(
      getErrorCode(error) ?? '',
    )

  return (
    <Box
      component="form"
      noValidate
      onSubmit={handleSubmit((values) => onSubmit(formToInput(values, source)))}
    >
      {showGeneralError && (
        <Alert severity="error" sx={{ mb: 2 }}>
          {getErrorMessage(error)}
        </Alert>
      )}

      <Paper variant="outlined" sx={{ p: { xs: 2, md: 3 }, mb: 2 }}>
        <Grid container spacing={2}>
          <Grid size={{ xs: 12, md: 6 }}>
            <Controller
              control={control}
              name="direction"
              render={({ field }) => (
                <ToggleButtonGroup
                  exclusive
                  color="primary"
                  size="small"
                  value={field.value}
                  onChange={(_, v: InvoiceFormValues['direction'] | null) => v && field.onChange(v)}
                  aria-label="Fatura yönü"
                  sx={{ mr: 1, mb: 1 }}
                >
                  <ToggleButton value="Sales">Satış</ToggleButton>
                  <ToggleButton value="Purchase">Alış</ToggleButton>
                </ToggleButtonGroup>
              )}
            />
            <Controller
              control={control}
              name="kind"
              render={({ field }) => (
                <ToggleButtonGroup
                  exclusive
                  size="small"
                  value={field.value}
                  onChange={(_, v: InvoiceFormValues['kind'] | null) => v && field.onChange(v)}
                  aria-label="Fatura türü"
                  sx={{ mb: 1 }}
                >
                  <ToggleButton value="Normal">Normal</ToggleButton>
                  <ToggleButton value="Return">İade</ToggleButton>
                </ToggleButtonGroup>
              )}
            />
          </Grid>
          <Grid size={{ xs: 12, md: 6 }}>
            {creatingCari ? (
              <NewCariFields
                control={control}
                onChooseExisting={() => setValue('newCari', null, { shouldValidate: false })}
              />
            ) : (
              <CariPicker
                value={cari}
                onChange={(next) => {
                  setCari(next)
                  setValue('cariId', next?.id ?? '', { shouldValidate: formState.isSubmitted })
                }}
                error={formState.errors.cariId?.message}
                autoFocus={!initialCari && source === undefined}
              />
            )}
          </Grid>
          <Grid size={{ xs: 12, sm: 6, md: 3 }}>
            <FormTextField control={control} name="invoiceNo" label="Fatura no" />
          </Grid>
          <Grid size={{ xs: 6, md: 3 }}>
            <FormTextField
              control={control}
              name="invoiceDate"
              label="Fatura tarihi"
              type="date"
              slotProps={{ inputLabel: { shrink: true } }}
            />
          </Grid>
          <Grid size={{ xs: 6, md: 3 }}>
            <FormTextField
              control={control}
              name="dueDate"
              label="Vade tarihi"
              type="date"
              slotProps={{ inputLabel: { shrink: true } }}
            />
          </Grid>
          <Grid size={{ xs: 12, sm: 6, md: 3 }}>
            <FormTextField
              control={control}
              name="withholdingTenths"
              label="Tevkifat"
              select
              slotProps={{ select: { native: true }, inputLabel: { shrink: true } }}
            >
              <option value="">Yok</option>
              {WITHHOLDING_TENTHS.map((t) => (
                <option key={t} value={String(t)}>
                  {t}/10
                </option>
              ))}
            </FormTextField>
          </Grid>
          <Grid size={{ xs: 12, md: 6 }}>
            <FormTextField
              control={control}
              name="ettn"
              label="ETTN (isteğe bağlı)"
              helperText="e-Fatura/e-Arşiv evrensel kimliği"
            />
          </Grid>
        </Grid>
      </Paper>

      <Paper variant="outlined" sx={{ p: { xs: 1.5, md: 2 }, mb: 2 }}>
        <Typography variant="subtitle1" sx={{ mb: 1, px: 1 }}>
          Kalemler
        </Typography>
        <InvoiceLinesEditor
          control={control}
          fields={fields}
          lines={lines}
          results={totals.lines}
          append={append}
          remove={remove}
          isDesktop={isDesktop}
          error={formState.errors.lines?.message ?? formState.errors.lines?.root?.message}
        />
      </Paper>

      <Box
        sx={{
          display: 'flex',
          flexDirection: { xs: 'column', md: 'row' },
          justifyContent: 'space-between',
          alignItems: { md: 'flex-end' },
          gap: 2,
        }}
      >
        <Box sx={{ display: 'flex', gap: 1, order: { xs: 2, md: 1 } }}>
          <Button type="submit" variant="contained" size="large" disabled={busy}>
            {submitLabel}
          </Button>
          <Button size="large" onClick={onCancel} disabled={busy}>
            Vazgeç
          </Button>
        </Box>
        <Paper
          variant="outlined"
          sx={{ p: 2, width: { xs: '100%', md: 380 }, order: { xs: 1, md: 2 } }}
        >
          <InvoiceTotalsPanel totals={totals} withholdingTenths={withholdingTenths} />
        </Paper>
      </Box>
    </Box>
  )
}
