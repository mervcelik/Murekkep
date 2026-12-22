import Chip from '@mui/material/Chip'

/** Aktif/Pasif durum etiketi (şirket, kullanıcı, cari). */
export function StatusChip({ active }: { active: boolean }) {
  return (
    <Chip
      size="small"
      label={active ? 'Aktif' : 'Pasif'}
      color={active ? 'success' : 'default'}
      variant={active ? 'filled' : 'outlined'}
    />
  )
}
