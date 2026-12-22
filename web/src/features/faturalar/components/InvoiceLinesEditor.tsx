import type { KeyboardEvent } from 'react'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import IconButton from '@mui/material/IconButton'
import Paper from '@mui/material/Paper'
import Tooltip from '@mui/material/Tooltip'
import Typography from '@mui/material/Typography'
import AddOutlined from '@mui/icons-material/AddOutlined'
import DeleteOutlined from '@mui/icons-material/DeleteOutlined'
import type {
  Control,
  FieldArrayWithId,
  UseFieldArrayAppend,
  UseFieldArrayRemove,
} from 'react-hook-form'
import { FormTextField } from '@/shared/components/FormTextField'
import { formatMoney } from '@/shared/utils'
import type { LineResult } from '../calculation'
import { DISCOUNT_LABELS, OTHER_UNIT, UNITS, VAT_RATES } from '../constants'
import { emptyLine, type InvoiceFormValues, type InvoiceLineFormValues } from '../schema'

interface InvoiceLinesEditorProps {
  control: Control<InvoiceFormValues>
  fields: FieldArrayWithId<InvoiceFormValues, 'lines'>[]
  lines: InvoiceLineFormValues[]
  results: LineResult[]
  append: UseFieldArrayAppend<InvoiceFormValues, 'lines'>
  remove: UseFieldArrayRemove
  isDesktop: boolean
  error?: string
}

const desktopColumns = '28px minmax(180px, 3fr) 88px 112px 120px 176px 84px 120px 40px'

const nativeSelect = { select: { native: true } } as const

/**
 * Dinamik kalem tablosu. Masaüstünde tek satır, küçük ekranda kart. Klavye: bir kalemde Enter →
 * sonraki kalemin açıklamasına geçer; son kalemdeyse yeni kalem ekler.
 */
export function InvoiceLinesEditor({
  control,
  fields,
  lines,
  results,
  append,
  remove,
  isDesktop,
  error,
}: InvoiceLinesEditorProps) {
  const addLine = () =>
    append(emptyLine(), { shouldFocus: true, focusName: `lines.${fields.length}.description` })

  const onKeyDown = (index: number) => (event: KeyboardEvent<HTMLDivElement>) => {
    const target = event.target as HTMLElement
    if (event.key !== 'Enter' || target.tagName !== 'INPUT') return
    event.preventDefault()
    if (index === fields.length - 1) {
      addLine()
    } else {
      document
        .querySelector<HTMLInputElement>(`input[name="lines.${index + 1}.description"]`)
        ?.focus()
    }
  }

  const label = (text: string) => (isDesktop ? undefined : text)
  const aria = (text: string, index: number) => ({
    htmlInput: { 'aria-label': `${index + 1}. kalem ${text.toLocaleLowerCase('tr-TR')}` },
  })

  return (
    <Box>
      {isDesktop && (
        <Box
          sx={{
            display: 'grid',
            gridTemplateColumns: desktopColumns,
            gap: 1,
            px: 1,
            pb: 1,
            color: 'text.secondary',
            typography: 'caption',
            fontWeight: 600,
          }}
        >
          <span>#</span>
          <span>Ürün / hizmet</span>
          <span>Miktar</span>
          <span>Birim</span>
          <span>Birim fiyat</span>
          <span>İskonto</span>
          <span>KDV</span>
          <Box component="span" sx={{ textAlign: 'right' }}>
            Tutar
          </Box>
          <span />
        </Box>
      )}

      {fields.map((field, index) => {
        const line = lines[index]
        const result = results[index]
        const otherUnit = line?.unitCode === OTHER_UNIT
        const discountType = line?.discountType ?? 'None'
        return (
          <Paper
            key={field.id}
            variant={isDesktop ? 'elevation' : 'outlined'}
            elevation={0}
            onKeyDown={onKeyDown(index)}
            data-testid="invoice-line"
            sx={{
              display: 'grid',
              gridTemplateColumns: isDesktop ? desktopColumns : '1fr 1fr',
              gap: 1,
              alignItems: 'start',
              p: 1,
              mb: 1,
              ...(isDesktop && { borderBottom: 1, borderColor: 'divider', borderRadius: 0 }),
            }}
          >
            {isDesktop ? (
              <Typography variant="body2" color="text.secondary" sx={{ pt: 1 }}>
                {index + 1}
              </Typography>
            ) : (
              <Box
                sx={{
                  gridColumn: '1 / -1',
                  display: 'flex',
                  justifyContent: 'space-between',
                  alignItems: 'center',
                }}
              >
                <Typography variant="subtitle2">{index + 1}. kalem</Typography>
                <IconButton
                  aria-label={`${index + 1}. kalemi sil`}
                  onClick={() => remove(index)}
                  disabled={fields.length === 1}
                  size="small"
                >
                  <DeleteOutlined fontSize="small" />
                </IconButton>
              </Box>
            )}

            <Box sx={{ gridColumn: isDesktop ? undefined : '1 / -1' }}>
              <FormTextField
                control={control}
                name={`lines.${index}.description`}
                label={label('Ürün / hizmet')}
                size="small"
                slotProps={aria('Açıklama', index)}
              />
            </Box>
            <FormTextField
              control={control}
              name={`lines.${index}.quantity`}
              label={label('Miktar')}
              size="small"
              slotProps={{
                htmlInput: { ...aria('Miktar', index).htmlInput, inputMode: 'decimal' },
              }}
            />
            <Box>
              <FormTextField
                control={control}
                name={`lines.${index}.unitCode`}
                label={label('Birim')}
                size="small"
                select
                slotProps={{ ...nativeSelect, ...aria('Birim', index) }}
              >
                {UNITS.map((u) => (
                  <option key={u.code} value={u.code}>
                    {u.name}
                  </option>
                ))}
                <option value={OTHER_UNIT}>Diğer…</option>
              </FormTextField>
              {otherUnit && (
                <Box sx={{ mt: 1 }}>
                  <FormTextField
                    control={control}
                    name={`lines.${index}.unitName`}
                    label="Birim adı"
                    size="small"
                    slotProps={aria('Birim adı', index)}
                  />
                </Box>
              )}
            </Box>
            <FormTextField
              control={control}
              name={`lines.${index}.unitPrice`}
              label={label('Birim fiyat (₺)')}
              size="small"
              slotProps={{
                htmlInput: { ...aria('Birim fiyat', index).htmlInput, inputMode: 'decimal' },
              }}
            />
            <Box sx={{ display: 'flex', gap: 0.5 }}>
              <Box sx={{ width: 80, flexShrink: 0 }}>
                <FormTextField
                  control={control}
                  name={`lines.${index}.discountType`}
                  label={label('İsk.')}
                  size="small"
                  select
                  slotProps={{ ...nativeSelect, ...aria('İskonto türü', index) }}
                >
                  {(['None', 'Rate', 'Amount'] as const).map((t) => (
                    <option key={t} value={t}>
                      {DISCOUNT_LABELS[t]}
                    </option>
                  ))}
                </FormTextField>
              </Box>
              <FormTextField
                control={control}
                name={`lines.${index}.discountValue`}
                label={label('İskonto')}
                size="small"
                disabled={discountType === 'None'}
                slotProps={{
                  htmlInput: { ...aria('İskonto', index).htmlInput, inputMode: 'decimal' },
                }}
              />
            </Box>
            <FormTextField
              control={control}
              name={`lines.${index}.vatRate`}
              label={label('KDV')}
              size="small"
              select
              slotProps={{ ...nativeSelect, ...aria('KDV oranı', index) }}
            >
              {VAT_RATES.map((rate) => (
                <option key={rate} value={String(rate)}>
                  %{rate}
                </option>
              ))}
            </FormTextField>
            <Box
              sx={{
                textAlign: 'right',
                pt: isDesktop ? 1 : 0,
                gridColumn: isDesktop ? undefined : '1 / -1',
                whiteSpace: 'nowrap',
              }}
            >
              {!isDesktop && (
                <Typography component="span" variant="body2" color="text.secondary" sx={{ mr: 1 }}>
                  Tutar (KDV dahil)
                </Typography>
              )}
              <Typography
                component="span"
                variant="body2"
                sx={{ fontWeight: 600 }}
                data-testid="line-total"
              >
                {formatMoney(result?.lineTotal ?? 0)}
              </Typography>
            </Box>
            {isDesktop && (
              <Tooltip title="Kalemi sil">
                <span>
                  <IconButton
                    aria-label={`${index + 1}. kalemi sil`}
                    onClick={() => remove(index)}
                    disabled={fields.length === 1}
                    size="small"
                  >
                    <DeleteOutlined fontSize="small" />
                  </IconButton>
                </span>
              </Tooltip>
            )}
          </Paper>
        )
      })}

      {error && (
        <Typography color="error" variant="body2" sx={{ mb: 1 }}>
          {error}
        </Typography>
      )}
      <Button startIcon={<AddOutlined />} onClick={addLine}>
        Kalem ekle
      </Button>
      <Typography variant="caption" color="text.secondary" sx={{ ml: 1 }}>
        İpucu: Son kalemde Enter yeni kalem ekler.
      </Typography>
    </Box>
  )
}
