import { useId, useRef, useState, type DragEvent } from 'react'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import CircularProgress from '@mui/material/CircularProgress'
import Typography from '@mui/material/Typography'
import UploadFileOutlined from '@mui/icons-material/UploadFileOutlined'

interface FileDropZoneProps {
  /** Uzantı, ör. ".xml". */
  extension: string
  maxBytes: number
  label: string
  hint: string
  busy?: boolean
  onFile: (file: File) => void
  onReject: (message: string) => void
}

/** Dosya bırakma alanı; tıklayınca dosya seçici açılır. Uzantı ve boyut istemcide de kontrol edilir. */
export function FileDropZone({
  extension,
  maxBytes,
  label,
  hint,
  busy,
  onFile,
  onReject,
}: FileDropZoneProps) {
  const input = useRef<HTMLInputElement>(null)
  const inputId = useId()
  const [dragging, setDragging] = useState(false)

  const take = (file: File | undefined) => {
    if (!file) return
    if (!file.name.toLowerCase().endsWith(extension)) {
      onReject(`Sadece ${extension} uzantılı dosya yüklenebilir.`)
      return
    }
    if (file.size > maxBytes) {
      onReject(`Dosya ${Math.round(maxBytes / 1024 / 1024)} MB'tan büyük olamaz.`)
      return
    }
    onFile(file)
  }

  const onDrop = (e: DragEvent) => {
    e.preventDefault()
    setDragging(false)
    if (!busy) take(e.dataTransfer.files[0])
  }

  return (
    <Box
      onDragOver={(e) => {
        e.preventDefault()
        setDragging(true)
      }}
      onDragLeave={() => setDragging(false)}
      onDrop={onDrop}
      sx={{
        border: 2,
        borderStyle: 'dashed',
        borderColor: dragging ? 'primary.main' : 'divider',
        bgcolor: dragging ? 'action.hover' : 'background.paper',
        borderRadius: 2,
        p: { xs: 3, md: 5 },
        textAlign: 'center',
      }}
    >
      {busy ? (
        <CircularProgress aria-label="Dosya okunuyor" />
      ) : (
        <UploadFileOutlined color="action" sx={{ fontSize: 48 }} />
      )}
      <Typography variant="subtitle1" sx={{ mt: 1 }}>
        {label}
      </Typography>
      <Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
        {hint}
      </Typography>
      <input
        ref={input}
        id={inputId}
        type="file"
        accept={extension}
        hidden
        aria-label={label}
        onChange={(e) => {
          take(e.target.files?.[0])
          e.target.value = ''
        }}
      />
      <Button variant="contained" onClick={() => input.current?.click()} disabled={busy}>
        Dosya seç
      </Button>
    </Box>
  )
}
