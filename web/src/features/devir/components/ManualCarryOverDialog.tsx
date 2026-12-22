import { useEffect, useState } from 'react'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Dialog from '@mui/material/Dialog'
import DialogContent from '@mui/material/DialogContent'
import DialogTitle from '@mui/material/DialogTitle'
import Grid from '@mui/material/Grid'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import useMediaQuery from '@mui/material/useMediaQuery'
import { useTheme } from '@mui/material/styles'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { CariPicker, type CariOption } from '@/features/cariler'
import { getErrorMessage, getFieldErrors } from '@/shared/api/errors'
import { FormTextField } from '@/shared/components/FormTextField'
import { hasAtMostDecimals, parseDecimalInput } from '@/shared/utils'
import { useSetManualCarryOverMutation } from '../api'
import type { CarryOver } from '../types'

const schema = z.object({
  cariId: z.string().min(1, 'Cari seçin.'),
  amount: z
    .string()
    .refine((v) => parseDecimalInput(v) > 0, 'Tutar sıfırdan büyük olmalı.')
    .refine((v) => hasAtMostDecimals(v, 2), 'En fazla 2 ondalık.'),
  debitCredit: z.enum(['Debit', 'Credit']),
})
type Values = z.infer<typeof schema>

interface ManualCarryOverDialogProps {
  open: boolean
  year: number
  /** Düzenlenen elle devir; verilmezse yeni giriş. */
  editing?: CarryOver | null
  onClose: () => void
  onDone: (message: string) => void
}

/**
 * Elle devir (01-PROJE-TANIMI.md §7): önceki yıl verisi olmayan cari için açılış bakiyesi. Önceki yılda hareketi olan
 * caride sunucu reddeder; o cariler "Devir yap" ile hesaplanır.
 */
export function ManualCarryOverDialog({
  open,
  year,
  editing,
  onClose,
  onDone,
}: ManualCarryOverDialogProps) {
  const theme = useTheme()
  const fullScreen = useMediaQuery(theme.breakpoints.down('sm'))
  const [busy, setBusy] = useState(false)
  return (
    <Dialog
      open={open}
      onClose={busy ? undefined : onClose}
      fullWidth
      maxWidth="sm"
      fullScreen={fullScreen}
      aria-labelledby="elle-devir-title"
    >
      <DialogTitle id="elle-devir-title">
        {editing ? 'Elle devri düzenle' : 'Elle devir gir'}
      </DialogTitle>
      <DialogContent>
        {/* Her açılışta form yeniden kurulur: önceki girişin değerleri ve hatası kalmaz. */}
        {open && (
          <ManualCarryOverForm
            key={editing?.id ?? 'new'}
            year={year}
            editing={editing ?? null}
            onBusyChange={setBusy}
            onClose={onClose}
            onDone={onDone}
          />
        )}
      </DialogContent>
    </Dialog>
  )
}

interface ManualCarryOverFormProps {
  year: number
  editing: CarryOver | null
  onBusyChange: (busy: boolean) => void
  onClose: () => void
  onDone: (message: string) => void
}

function ManualCarryOverForm({
  year,
  editing,
  onBusyChange,
  onClose,
  onDone,
}: ManualCarryOverFormProps) {
  const [save, { isLoading, error }] = useSetManualCarryOverMutation()
  const [cari, setCari] = useState<CariOption | null>(
    editing ? { id: editing.cariId, title: editing.cariTitle } : null,
  )
  const { control, handleSubmit, setValue, setError, formState } = useForm<Values>({
    resolver: zodResolver(schema),
    defaultValues: {
      cariId: editing?.cariId ?? '',
      amount: editing ? String(editing.amount).replace('.', ',') : '',
      debitCredit: editing?.debitCredit ?? 'Debit',
    },
  })

  useEffect(() => onBusyChange(isLoading), [isLoading, onBusyChange])
  useEffect(() => {
    const fields = getFieldErrors(error)
    if (fields.amount) setError('amount', { type: 'server', message: fields.amount })
    if (fields.cariId) setError('cariId', { type: 'server', message: fields.cariId })
  }, [error, setError])

  return (
    <Stack
      component="form"
      noValidate
      spacing={2}
      onSubmit={handleSubmit(async (v) => {
        const result = await save({
          cariId: v.cariId,
          year,
          amount: parseDecimalInput(v.amount),
          debitCredit: v.debitCredit,
        })
        if (!('error' in result)) {
          onDone(`${result.data.cariTitle} için ${year} devri kaydedildi.`)
          onClose()
        }
      })}
    >
      <Typography variant="body2" color="text.secondary">
        Programa yeni geçen ve {year - 1} hareketi girilmemiş cariler için {year} açılış bakiyesi.
        Tutar carinin hareketlerine 01.01.{year} tarihli devir olarak yazılır.
      </Typography>
      {error && <Alert severity="error">{getErrorMessage(error)}</Alert>}
      <Grid container spacing={2}>
        <Grid size={12}>
          {editing ? (
            <Typography sx={{ fontWeight: 600 }}>{editing.cariTitle}</Typography>
          ) : (
            <CariPicker
              value={cari}
              onChange={(next) => {
                setCari(next)
                setValue('cariId', next?.id ?? '', { shouldValidate: formState.isSubmitted })
              }}
              error={formState.errors.cariId?.message}
              autoFocus
            />
          )}
        </Grid>
        <Grid size={{ xs: 12, sm: 6 }}>
          <FormTextField
            control={control}
            name="amount"
            label="Tutar (₺)"
            required
            autoFocus={!!editing}
            slotProps={{ htmlInput: { inputMode: 'decimal', style: { textAlign: 'right' } } }}
          />
        </Grid>
        <Grid size={{ xs: 12, sm: 6 }}>
          <FormTextField
            control={control}
            name="debitCredit"
            label="Yön"
            select
            slotProps={{ select: { native: true }, inputLabel: { shrink: true } }}
          >
            <option value="Debit">Borç (B) — cari bize borçlu</option>
            <option value="Credit">Alacak (A) — biz cariye borçluyuz</option>
          </FormTextField>
        </Grid>
      </Grid>
      <Stack direction="row" spacing={1} sx={{ justifyContent: 'flex-end' }}>
        <Button onClick={onClose} disabled={isLoading}>
          Vazgeç
        </Button>
        <Button type="submit" variant="contained" disabled={isLoading}>
          Kaydet
        </Button>
      </Stack>
    </Stack>
  )
}
