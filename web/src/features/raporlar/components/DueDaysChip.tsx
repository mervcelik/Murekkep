import Chip from '@mui/material/Chip'
import { daysLabel } from '../format'

/** Vade durumu: geçmiş kırmızı, 7 gün içinde turuncu. */
export function DueDaysChip({ days }: { days: number }) {
  return (
    <Chip
      size="small"
      label={daysLabel(days)}
      color={days < 0 ? 'error' : days <= 7 ? 'warning' : 'default'}
      variant={days < 0 ? 'filled' : 'outlined'}
    />
  )
}
