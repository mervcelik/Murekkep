import { useState } from 'react'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Card from '@mui/material/Card'
import CardActions from '@mui/material/CardActions'
import CardContent from '@mui/material/CardContent'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogTitle from '@mui/material/DialogTitle'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { CARI_FIELDS, type CariFormValues } from '@/features/cariler'
import { COLUMN_LABELS, type CariField, type EditableCariRow, type RowErrors } from '../cariImport'

interface CariImportCardsProps {
  rows: EditableCariRow[]
  errors: Map<string, RowErrors>
  onSave: (key: string, values: CariFormValues) => void
  onDelete: (key: string) => void
}

/** Küçük ekranda aktarım satırları kart listesi; düzenleme diyalogda. */
export function CariImportCards({ rows, errors, onSave, onDelete }: CariImportCardsProps) {
  const [editing, setEditing] = useState<EditableCariRow | null>(null)
  const [draft, setDraft] = useState<CariFormValues | null>(null)
  const draftErrors = editing ? errors.get(editing.key) : undefined

  return (
    <>
      <Stack
        component="ul"
        aria-label="Aktarılacak cariler"
        spacing={1.5}
        sx={{ p: 0, m: 0, listStyle: 'none' }}
      >
        {rows.map((row) => {
          const rowErrors = errors.get(row.key)
          return (
            <Card
              key={row.key}
              component="li"
              variant="outlined"
              sx={{ borderColor: rowErrors ? 'error.main' : undefined }}
            >
              <CardContent sx={{ pb: 1 }}>
                <Typography variant="caption" color="text.secondary">
                  {row.rowNo}. satır
                </Typography>
                <Typography variant="subtitle1" sx={{ wordBreak: 'break-word' }}>
                  {row.values.title || '(ünvan yok)'}
                </Typography>
                <Typography variant="body2" color="text.secondary">
                  {row.values.taxNumber || '(vergi no yok)'}
                  {row.values.city ? ` · ${row.values.city}` : ''}
                </Typography>
                {rowErrors && (
                  <Box sx={{ mt: 1, color: 'error.main' }}>
                    {Object.entries(rowErrors).map(([field, message]) => (
                      <Typography key={field} variant="body2">
                        {COLUMN_LABELS[field as CariField]}: {message}
                      </Typography>
                    ))}
                  </Box>
                )}
              </CardContent>
              <CardActions>
                <Button
                  size="small"
                  onClick={() => {
                    setEditing(row)
                    setDraft(row.values)
                  }}
                >
                  Düzenle
                </Button>
                <Button size="small" color="error" onClick={() => onDelete(row.key)}>
                  Sil
                </Button>
              </CardActions>
            </Card>
          )
        })}
      </Stack>

      <Dialog open={editing !== null} onClose={() => setEditing(null)} fullScreen>
        <DialogTitle>{editing?.rowNo}. satırı düzenle</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ pt: 1 }}>
            {draft &&
              CARI_FIELDS.map((field) => (
                <TextField
                  key={field}
                  label={COLUMN_LABELS[field]}
                  value={draft[field]}
                  required={field === 'title' || field === 'taxNumber'}
                  onChange={(e) => setDraft({ ...draft, [field]: e.target.value })}
                  error={
                    draftErrors?.[field] !== undefined && draft[field] === editing?.values[field]
                  }
                  helperText={
                    draft[field] === editing?.values[field] ? draftErrors?.[field] : undefined
                  }
                  multiline={field === 'address' || field === 'note'}
                />
              ))}
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setEditing(null)}>Vazgeç</Button>
          <Button
            variant="contained"
            onClick={() => {
              if (editing && draft) onSave(editing.key, draft)
              setEditing(null)
            }}
          >
            Tamam
          </Button>
        </DialogActions>
      </Dialog>
    </>
  )
}
