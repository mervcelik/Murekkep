import { useEffect, useState } from 'react'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Grid from '@mui/material/Grid'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { CariPicker, type CariOption } from '@/features/cariler'
import { getErrorMessage, getFieldErrors, type ApiError } from '@/shared/api/errors'
import { FormTextField } from '@/shared/components/FormTextField'
import {
  debitCreditOf,
  hasInstrument,
  hasParty,
  hasPaymentMethod,
  isCheque,
  MANUAL_TYPE_GROUPS,
  PAYMENT_METHOD_LABELS,
  PAYMENT_METHODS,
  TRANSACTION_TYPE_LABELS,
} from '../constants'
import { SERVER_FIELD_MAP, toInput, transactionSchema, type TransactionFormValues } from '../schema'
import type { CariTransactionInput } from '../types'

interface TransactionFormProps {
  defaultValues: TransactionFormValues
  /** Verilirse cari sabittir (cari detayından açıldı); verilmezse cari seçici gösterilir. */
  fixedCari?: CariOption | null
  initialCari?: CariOption | null
  submitLabel: string
  busy?: boolean
  error?: ApiError
  onSubmit: (input: CariTransactionInput) => void
  onCancel?: () => void
  extraActions?: React.ReactNode
}

const EFFECT_TEXT = {
  Debit: 'Cari hesaba Borç yazılır (carinin borcu artar).',
  Credit: 'Cari hesaba Alacak yazılır (carinin borcu azalır).',
} as const

/** Tahsilat, ödeme, çek, senet ve dekont için ortak form; türe özel alanlar seçilen türe göre görünür. */
export function TransactionForm({
  defaultValues,
  fixedCari,
  initialCari,
  submitLabel,
  busy,
  error,
  onSubmit,
  onCancel,
  extraActions,
}: TransactionFormProps) {
  const { control, handleSubmit, setError, setValue, formState } = useForm<TransactionFormValues>({
    resolver: zodResolver(transactionSchema),
    defaultValues,
  })
  const [cari, setCari] = useState<CariOption | null>(initialCari ?? null)
  const type = useWatch({ control, name: 'type' })

  useEffect(() => {
    for (const [key, message] of Object.entries(getFieldErrors(error))) {
      const field = SERVER_FIELD_MAP[key]
      if (field && message) setError(field, { type: 'server', message })
    }
  }, [error, setError])

  const cheque = isCheque(type)
  const instrument = hasInstrument(type)

  return (
    <Stack
      component="form"
      noValidate
      spacing={2}
      onSubmit={handleSubmit((v) => onSubmit(toInput(v)))}
    >
      {error && <Alert severity="error">{getErrorMessage(error)}</Alert>}
      <Grid container spacing={2}>
        {fixedCari ? (
          <Grid size={12}>
            <Typography variant="body2" color="text.secondary">
              Cari
            </Typography>
            <Typography sx={{ fontWeight: 600 }}>{fixedCari.title}</Typography>
          </Grid>
        ) : (
          <Grid size={12}>
            <CariPicker
              value={cari}
              onChange={(next) => {
                setCari(next)
                setValue('cariId', next?.id ?? '', { shouldValidate: formState.isSubmitted })
              }}
              error={formState.errors.cariId?.message}
              autoFocus
            />
          </Grid>
        )}
        <Grid size={{ xs: 12, sm: 6 }}>
          <FormTextField
            control={control}
            name="type"
            label="Hareket türü"
            select
            slotProps={{ select: { native: true }, inputLabel: { shrink: true } }}
            helperText={EFFECT_TEXT[debitCreditOf(type)]}
          >
            {MANUAL_TYPE_GROUPS.map((g) => (
              <optgroup key={g.label} label={g.label}>
                {g.types.map((t) => (
                  <option key={t} value={t}>
                    {TRANSACTION_TYPE_LABELS[t]}
                  </option>
                ))}
              </optgroup>
            ))}
          </FormTextField>
        </Grid>
        <Grid size={{ xs: 6, sm: 3 }}>
          <FormTextField
            control={control}
            name="date"
            label="Tarih"
            type="date"
            required
            slotProps={{ inputLabel: { shrink: true } }}
          />
        </Grid>
        <Grid size={{ xs: 6, sm: 3 }}>
          <FormTextField
            control={control}
            name="amount"
            label="Tutar (₺)"
            required
            autoFocus={!!fixedCari}
            slotProps={{ htmlInput: { inputMode: 'decimal', style: { textAlign: 'right' } } }}
          />
        </Grid>

        {hasPaymentMethod(type) && (
          <Grid size={{ xs: 12, sm: 6 }}>
            <FormTextField
              control={control}
              name="paymentMethod"
              label="Ödeme şekli"
              select
              required
              slotProps={{ select: { native: true }, inputLabel: { shrink: true } }}
            >
              {PAYMENT_METHODS.map((m) => (
                <option key={m} value={m}>
                  {PAYMENT_METHOD_LABELS[m]}
                </option>
              ))}
            </FormTextField>
          </Grid>
        )}

        {instrument && (
          <Grid size={{ xs: 12, sm: 6 }}>
            <FormTextField
              control={control}
              name="instrumentNumber"
              label={cheque ? 'Çek no' : 'Senet no'}
              required
            />
          </Grid>
        )}
        <Grid size={{ xs: 12, sm: 6 }}>
          <FormTextField
            control={control}
            name="dueDate"
            label="Vade tarihi"
            type="date"
            required={instrument}
            slotProps={{ inputLabel: { shrink: true } }}
          />
        </Grid>
        {cheque && (
          <>
            <Grid size={{ xs: 12, sm: 6 }}>
              <FormTextField control={control} name="bankName" label="Banka" required />
            </Grid>
            <Grid size={{ xs: 12, sm: 6 }}>
              <FormTextField control={control} name="branchName" label="Şube" />
            </Grid>
          </>
        )}
        {hasParty(type) && (
          <Grid size={{ xs: 12, sm: 6 }}>
            <FormTextField
              control={control}
              name="partyName"
              label={cheque ? 'Keşideci' : 'Borçlu'}
            />
          </Grid>
        )}

        <Grid size={{ xs: 12, sm: 6 }}>
          <FormTextField control={control} name="documentNo" label="Belge no" />
        </Grid>
        <Grid size={12}>
          <FormTextField
            control={control}
            name="description"
            label="Açıklama"
            multiline
            minRows={2}
          />
        </Grid>
      </Grid>
      <Stack direction="row" spacing={1} sx={{ justifyContent: 'flex-end', alignItems: 'center' }}>
        {extraActions}
        <span style={{ flex: 1 }} />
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
