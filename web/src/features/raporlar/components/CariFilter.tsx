import Box from '@mui/material/Box'
import { CariPicker, useGetCariQuery } from '@/features/cariler'

interface CariFilterProps {
  cariId: string | undefined
  onChange: (cariId: string | undefined) => void
  size?: 'small' | 'medium'
}

/** Rapor filtresindeki cari seçici: adreste sadece id tutulur, ünvan sunucudan okunur; pasif cariler de seçilebilir. */
export function CariFilter({ cariId, onChange, size = 'small' }: CariFilterProps) {
  const { data: cari } = useGetCariQuery(cariId ?? '', { skip: !cariId })
  return (
    <Box sx={{ minWidth: { md: 260 }, flex: { md: 1 } }}>
      <CariPicker
        size={size}
        includeInactive
        value={cariId ? { id: cariId, title: cari?.title ?? '…' } : null}
        onChange={(c) => onChange(c?.id)}
      />
    </Box>
  )
}
