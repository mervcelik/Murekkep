import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'

interface DateRangeProps {
  from: string
  to: string
  onChange: (range: { from: string; to: string }) => void
  /** Boş bırakılabilir (birim fiyat aramasında tarih opsiyonel). */
  optional?: boolean
}

/** Başlangıç–bitiş tarihi. Geçersiz/boş değer zorunlu alanlarda yok sayılır. */
export function DateRange({ from, to, onChange, optional }: DateRangeProps) {
  return (
    <Stack direction="row" spacing={1} sx={{ flex: { md: '0 0 auto' } }}>
      <TextField
        label="Başlangıç"
        type="date"
        size="small"
        value={from}
        onChange={(e) => {
          if (optional || e.target.value) onChange({ from: e.target.value, to })
        }}
        slotProps={{ inputLabel: { shrink: true } }}
        sx={{ flex: 1 }}
      />
      <TextField
        label="Bitiş"
        type="date"
        size="small"
        value={to}
        onChange={(e) => {
          if (optional || e.target.value) onChange({ from, to: e.target.value })
        }}
        slotProps={{ inputLabel: { shrink: true } }}
        sx={{ flex: 1 }}
      />
    </Stack>
  )
}
