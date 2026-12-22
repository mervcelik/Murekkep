import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Grid from '@mui/material/Grid'
import Typography from '@mui/material/Typography'
import PersonAddAltOutlined from '@mui/icons-material/PersonAddAltOutlined'
import type { Control } from 'react-hook-form'
import { FormTextField } from '@/shared/components/FormTextField'
import type { InvoiceFormValues } from '../schema'

interface NewCariFieldsProps {
  control: Control<InvoiceFormValues>
  onChooseExisting: () => void
}

/**
 * XML'deki karşı taraf carilerde yoksa (K-075): bilgiler XML'den dolu gelir, kullanıcı düzeltebilir;
 * fatura kaydedilirken cari de aynı işlemde açılır.
 */
export function NewCariFields({ control, onChooseExisting }: NewCariFieldsProps) {
  return (
    <Box
      component="fieldset"
      sx={{ border: 1, borderColor: 'info.main', borderRadius: 1, p: 1.5, m: 0 }}
      aria-label="Yeni cari"
    >
      <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 1.5, flexWrap: 'wrap' }}>
        <PersonAddAltOutlined color="info" fontSize="small" />
        <Typography variant="subtitle2" component="legend" sx={{ flexGrow: 1 }}>
          Yeni cari açılacak
        </Typography>
        <Button size="small" onClick={onChooseExisting}>
          Mevcut cari seç
        </Button>
      </Box>
      <Grid container spacing={1.5}>
        <Grid size={12}>
          <FormTextField
            control={control}
            name="newCari.title"
            label="Cari ünvanı"
            size="small"
            required
          />
        </Grid>
        <Grid size={{ xs: 12, sm: 6 }}>
          <FormTextField
            control={control}
            name="newCari.taxNumber"
            label="Vergi No / TCKN"
            size="small"
            required
            slotProps={{ htmlInput: { inputMode: 'numeric', maxLength: 11 } }}
          />
        </Grid>
        <Grid size={{ xs: 12, sm: 6 }}>
          <FormTextField
            control={control}
            name="newCari.taxOffice"
            label="Vergi dairesi"
            size="small"
          />
        </Grid>
        <Grid size={{ xs: 12, sm: 6 }}>
          <FormTextField
            control={control}
            name="newCari.email"
            label="E-posta"
            size="small"
            type="email"
          />
        </Grid>
        <Grid size={{ xs: 12, sm: 6 }}>
          <FormTextField control={control} name="newCari.city" label="İl" size="small" />
        </Grid>
      </Grid>
      <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mt: 1 }}>
        Adres ve telefon XML'den alınır; cari kartından sonra da düzenlenebilir.
      </Typography>
    </Box>
  )
}
