import { useState } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import IconButton from '@mui/material/IconButton'
import List from '@mui/material/List'
import ListItem from '@mui/material/ListItem'
import ListItemText from '@mui/material/ListItemText'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import DeleteOutlined from '@mui/icons-material/DeleteOutlined'
import { getErrorMessage } from '@/shared/api/errors'
import { formatDateTime } from '@/shared/utils'
import { useAddInvoiceNoteMutation, useDeleteInvoiceNoteMutation } from '../api'
import type { InvoiceNote } from '../types'

const NOTE_MAX_LENGTH = 1000

/** Fatura notları. Notlar tutarı etkilemez. */
export function NotesPanel({ invoiceId, notes }: { invoiceId: string; notes: InvoiceNote[] }) {
  const [text, setText] = useState('')
  const [add, addState] = useAddInvoiceNoteMutation()
  const [remove, removeState] = useDeleteInvoiceNoteMutation()
  const error = addState.error ?? removeState.error

  const submit = async () => {
    if (!text.trim()) return
    const r = await add({ invoiceId, text: text.trim() })
    if ('data' in r) setText('')
  }

  return (
    <Box>
      <Typography variant="subtitle1" sx={{ mb: 1 }}>
        Notlar
      </Typography>
      {error && (
        <Alert severity="error" sx={{ mb: 1 }}>
          {getErrorMessage(error)}
        </Alert>
      )}
      {notes.length === 0 ? (
        <Typography variant="body2" color="text.secondary" sx={{ mb: 1 }}>
          Henüz not yok.
        </Typography>
      ) : (
        <List dense disablePadding aria-label="Notlar">
          {notes.map((note) => (
            <ListItem
              key={note.id}
              disableGutters
              secondaryAction={
                <IconButton
                  edge="end"
                  aria-label="Notu sil"
                  size="small"
                  disabled={removeState.isLoading}
                  onClick={() => void remove({ invoiceId, noteId: note.id })}
                >
                  <DeleteOutlined fontSize="small" />
                </IconButton>
              }
            >
              <ListItemText
                primary={note.text}
                secondary={`${note.authorName} · ${formatDateTime(note.createdAt)}`}
                slotProps={{ primary: { sx: { whiteSpace: 'pre-line', wordBreak: 'break-word' } } }}
              />
            </ListItem>
          ))}
        </List>
      )}
      <Box sx={{ display: 'flex', gap: 1, mt: 1, alignItems: 'flex-start' }}>
        <TextField
          label="Not ekle"
          value={text}
          onChange={(e) => setText(e.target.value)}
          multiline
          minRows={1}
          maxRows={5}
          size="small"
          fullWidth
          slotProps={{ htmlInput: { maxLength: NOTE_MAX_LENGTH } }}
        />
        <Button
          variant="outlined"
          onClick={() => void submit()}
          disabled={!text.trim() || addState.isLoading}
        >
          Ekle
        </Button>
      </Box>
    </Box>
  )
}
