import { useRef, useState } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Typography from '@mui/material/Typography'
import DeleteOutlined from '@mui/icons-material/DeleteOutlined'
import PictureAsPdfOutlined from '@mui/icons-material/PictureAsPdfOutlined'
import UploadFileOutlined from '@mui/icons-material/UploadFileOutlined'
import { getErrorMessage } from '@/shared/api/errors'
import { ConfirmDialog } from '@/shared/components/ConfirmDialog'
import { formatDateTime } from '@/shared/utils'
import {
  useDeleteOfficialPdfMutation,
  useFetchOfficialPdfUrlMutation,
  useUploadOfficialPdfMutation,
} from '../api'
import { OFFICIAL_PDF_MAX_BYTES } from '../constants'
import type { OfficialPdf } from '../types'

const formatSize = (bytes: number) =>
  bytes < 1024 * 1024
    ? `${Math.max(1, Math.round(bytes / 1024))} KB`
    : `${(bytes / 1024 / 1024).toFixed(1).replace('.', ',')} MB`

/**
 * Faturaya yüklenen resmi PDF (K-024): yükle, görüntüle, değiştir, kaldır.
 * Dosya istemcide de kontrol edilir (uzantı, 10 MB); asıl doğrulama sunucudadır (imza dahil).
 */
export function OfficialPdfPanel({
  invoiceId,
  pdf,
}: {
  invoiceId: string
  pdf: OfficialPdf | null
}) {
  const input = useRef<HTMLInputElement>(null)
  const [localError, setLocalError] = useState<string | null>(null)
  const [confirmDelete, setConfirmDelete] = useState(false)
  const [upload, uploadState] = useUploadOfficialPdfMutation()
  const [remove, removeState] = useDeleteOfficialPdfMutation()
  const [fetchUrl, fetchState] = useFetchOfficialPdfUrlMutation()
  const error =
    localError ??
    (uploadState.error || removeState.error || fetchState.error
      ? getErrorMessage(uploadState.error ?? removeState.error ?? fetchState.error)
      : null)

  const onFile = async (file: File | undefined) => {
    if (input.current) input.current.value = ''
    if (!file) return
    setLocalError(null)
    if (!file.name.toLowerCase().endsWith('.pdf'))
      return setLocalError('Sadece PDF dosyası yüklenebilir.')
    if (file.size > OFFICIAL_PDF_MAX_BYTES) return setLocalError("Dosya 10 MB'tan büyük olamaz.")
    await upload({ invoiceId, file })
  }

  const view = async () => {
    // Sekme, tıklama anında açılır (açılır pencere engelleyicisine takılmasın), sonra adres verilir.
    const tab = window.open('', '_blank')
    const r = await fetchUrl(invoiceId)
    if ('data' in r && r.data) {
      if (tab) tab.location.href = r.data
      else window.location.href = r.data
      setTimeout(() => URL.revokeObjectURL(r.data), 60_000)
    } else {
      tab?.close()
    }
  }

  return (
    <Box>
      <Typography variant="subtitle1" sx={{ mb: 1 }}>
        Resmi fatura (PDF)
      </Typography>
      {error && (
        <Alert severity="error" sx={{ mb: 1 }} onClose={() => setLocalError(null)}>
          {error}
        </Alert>
      )}
      {pdf ? (
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 1, minWidth: 0 }}>
          <PictureAsPdfOutlined color="error" />
          <Box sx={{ minWidth: 0 }}>
            <Typography variant="body2" noWrap title={pdf.fileName}>
              {pdf.fileName}
            </Typography>
            <Typography variant="caption" color="text.secondary">
              {formatSize(pdf.size)} · {formatDateTime(pdf.uploadedAt)}
            </Typography>
          </Box>
        </Box>
      ) : (
        <Typography variant="body2" color="text.secondary" sx={{ mb: 1 }}>
          Resmi PDF yüklenmedi. Faturayı mail ile göndermek için önce resmi PDF'i yükleyin.
        </Typography>
      )}
      <input
        ref={input}
        type="file"
        accept="application/pdf,.pdf"
        hidden
        data-testid="official-pdf-input"
        onChange={(e) => void onFile(e.target.files?.[0])}
      />
      <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }}>
        {pdf && (
          <Button variant="outlined" onClick={() => void view()} disabled={fetchState.isLoading}>
            Görüntüle
          </Button>
        )}
        <Button
          variant={pdf ? 'text' : 'outlined'}
          startIcon={<UploadFileOutlined />}
          onClick={() => input.current?.click()}
          disabled={uploadState.isLoading}
        >
          {uploadState.isLoading ? 'Yükleniyor…' : pdf ? 'Değiştir' : 'PDF yükle'}
        </Button>
        {pdf && (
          <Button
            color="error"
            startIcon={<DeleteOutlined />}
            onClick={() => setConfirmDelete(true)}
          >
            Kaldır
          </Button>
        )}
      </Box>
      <ConfirmDialog
        open={confirmDelete}
        title="Resmi PDF kaldırılsın mı?"
        message="Dosya faturadan kaldırılır ve silinir. Fatura kaydı etkilenmez."
        confirmLabel="Kaldır"
        color="error"
        busy={removeState.isLoading}
        onClose={() => setConfirmDelete(false)}
        onConfirm={async () => {
          await remove(invoiceId)
          setConfirmDelete(false)
        }}
      />
    </Box>
  )
}
