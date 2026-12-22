import { useMemo, useState } from 'react'
import Autocomplete from '@mui/material/Autocomplete'
import TextField from '@mui/material/TextField'
import { useGetCarilerQuery } from '../api'
import { useDebounce } from '@/shared/hooks/useDebounce'

export interface CariOption {
  id: string
  title: string
  taxNumber?: string
}

interface CariPickerProps {
  value: CariOption | null
  onChange: (value: CariOption | null) => void
  error?: string
  disabled?: boolean
  autoFocus?: boolean
  /** Raporlarda pasif cariler de seçilebilir. */
  includeInactive?: boolean
  size?: 'small' | 'medium'
}

/** Cari seçici: ünvan veya vergi no ile sunucuda arar; varsayılan olarak sadece aktif cariler seçilebilir. */
export function CariPicker({
  value,
  onChange,
  error,
  disabled,
  autoFocus,
  includeInactive,
  size,
}: CariPickerProps) {
  const [input, setInput] = useState('')
  const search = useDebounce(input.trim(), 300)
  // Seçili değerin metni yazılı aramaya dönüşmesin: seçiliyken tüm liste istenir.
  const term = value && input === value.title ? '' : search
  const { data, isFetching } = useGetCarilerQuery({
    search: term || undefined,
    isActive: includeInactive ? undefined : true,
    page: 1,
    pageSize: 20,
  })

  const options = useMemo<CariOption[]>(() => {
    const items = (data?.items ?? []).map((c) => ({
      id: c.id,
      title: c.title,
      taxNumber: c.taxNumber,
    }))
    // Düzenlenen faturanın carisi ilk sayfada olmayabilir (ör. pasif); seçili değer listede kalsın.
    return value && !items.some((c) => c.id === value.id) ? [value, ...items] : items
  }, [data, value])

  return (
    <Autocomplete
      value={value}
      onChange={(_, next) => onChange(next)}
      inputValue={input}
      onInputChange={(_, next) => setInput(next)}
      options={options}
      loading={isFetching}
      disabled={disabled}
      size={size}
      filterOptions={(x) => x}
      isOptionEqualToValue={(a, b) => a.id === b.id}
      getOptionLabel={(o) => o.title}
      renderOption={({ key, ...props }, option) => (
        <li key={key} {...props}>
          <span>
            {option.title}
            {option.taxNumber && (
              <span style={{ opacity: 0.6, marginLeft: 8, fontSize: '0.85em' }}>
                {option.taxNumber}
              </span>
            )}
          </span>
        </li>
      )}
      noOptionsText={
        term ? `Aramaya uyan ${includeInactive ? '' : 'aktif '}cari yok.` : 'Henüz cari yok.'
      }
      loadingText="Aranıyor…"
      renderInput={(params) => (
        <TextField
          {...params}
          label="Cari"
          placeholder="Ünvan veya vergi no ile arayın"
          error={!!error}
          helperText={error}
          autoFocus={autoFocus}
        />
      )}
    />
  )
}
