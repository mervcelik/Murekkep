import { useEffect, useState } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Link from '@mui/material/Link'
import Paper from '@mui/material/Paper'
import Typography from '@mui/material/Typography'
import ArrowBackOutlined from '@mui/icons-material/ArrowBackOutlined'
import { Link as RouterLink, useNavigate } from 'react-router'
import {
  draftToForm,
  FATURALAR_PATH,
  faturaPath,
  InvoiceForm,
  useCreateInvoiceMutation,
} from '@/features/faturalar'
import { getErrorMessage } from '@/shared/api/errors'
import { PageHeader } from '@/shared/components/PageHeader'
import { formatMoney } from '@/shared/utils'
import { usePreviewInvoiceXmlMutation } from '../api'
import { FileDropZone } from '../components/FileDropZone'
import { XML_MAX_BYTES } from '../constants'
import type { InvoiceXmlPreview } from '../types'

const profileLabel = (profile: string) =>
  profile === 'EARSIVFATURA' ? 'e-Arşiv fatura' : profile ? `e-Fatura (${profile})` : 'Fatura'

/**
 * XML ile fatura girişi (01-PROJE-TANIMI.md §10.1): dosya → sunucuda önizleme (kaydetmez) → fatura formu dolu açılır
 * → kullanıcı düzenler → kaydet. Cari bulunamadıysa formda "yeni cari" alanları dolu gelir (K-075).
 */
export default function XmlYuklePage() {
  const navigate = useNavigate()
  const [preview, previewState] = usePreviewInvoiceXmlMutation()
  const [create, createState] = useCreateInvoiceMutation()
  const [result, setResult] = useState<InvoiceXmlPreview | null>(null)
  const [localError, setLocalError] = useState<string | null>(null)

  useEffect(() => {
    document.title = "XML'den fatura — Mürekkep"
  }, [])

  const onFile = async (file: File) => {
    setLocalError(null)
    const r = await preview(file)
    if ('data' in r && r.data) setResult(r.data)
  }

  const error = localError ?? (previewState.error ? getErrorMessage(previewState.error) : null)
  const mismatch = result?.warnings.some((w) => w.code === 'TOTAL_MISMATCH')

  return (
    <>
      <Link
        component={RouterLink}
        to={FATURALAR_PATH}
        variant="body2"
        sx={{ display: 'inline-flex', alignItems: 'center', gap: 0.5, mb: 2 }}
      >
        <ArrowBackOutlined fontSize="small" /> Faturalar
      </Link>
      <PageHeader
        title="XML'den fatura"
        subtitle="e-Arşiv veya e-Fatura XML dosyasını yükleyin; bilgiler forma dolar. Kontrol edip kaydedin."
        actions={
          result && (
            <Button
              variant="outlined"
              onClick={() => {
                setResult(null)
                previewState.reset()
                createState.reset()
              }}
            >
              Başka dosya seç
            </Button>
          )
        }
      />

      {!result && (
        <>
          {error && (
            <Alert severity="error" sx={{ mb: 2 }}>
              {error}
            </Alert>
          )}
          <FileDropZone
            extension=".xml"
            maxBytes={XML_MAX_BYTES}
            label="Fatura XML dosyasını buraya bırakın"
            hint="Sadece TL faturalar · en fazla 5 MB · tek dosya"
            busy={previewState.isLoading}
            onFile={(f) => void onFile(f)}
            onReject={setLocalError}
          />
        </>
      )}

      {result && (
        <>
          <Paper variant="outlined" component="section" aria-label="XML özeti" sx={{ p: 2, mb: 2 }}>
            <Box
              sx={{
                display: 'flex',
                flexWrap: 'wrap',
                gap: { xs: 1, md: 3 },
                justifyContent: 'space-between',
              }}
            >
              <Box sx={{ minWidth: 0 }}>
                <Typography variant="subtitle2" sx={{ wordBreak: 'break-all' }}>
                  {result.fileName}
                </Typography>
                <Typography variant="body2" color="text.secondary">
                  {profileLabel(result.profileId)} · {result.draft.invoiceNo}
                </Typography>
              </Box>
              <Box sx={{ textAlign: { md: 'right' } }}>
                <Typography variant="body2">
                  XML'deki ödenecek tutar:{' '}
                  <strong>{formatMoney(result.xmlTotals.payableTotal)}</strong>
                </Typography>
                <Typography variant="body2" color={mismatch ? 'error' : 'text.secondary'}>
                  Hesaplanan: {formatMoney(result.calculatedTotals.payableTotal)}
                </Typography>
              </Box>
            </Box>
            {result.warnings.map((w) => (
              <Alert
                key={w.code + w.message}
                severity={w.code === 'CARI_NOT_FOUND' ? 'info' : 'warning'}
                sx={{ mt: 1.5 }}
              >
                {w.message}
              </Alert>
            ))}
            {result.notes.length > 0 && (
              <Box component="details" sx={{ mt: 1.5 }}>
                <Typography component="summary" variant="body2" sx={{ cursor: 'pointer' }}>
                  Faturadaki notlar ({result.notes.length})
                </Typography>
                <Box component="ul" sx={{ my: 1, pl: 3 }}>
                  {result.notes.map((note, i) => (
                    <Typography key={i} component="li" variant="body2">
                      {note}
                    </Typography>
                  ))}
                </Box>
              </Box>
            )}
          </Paper>

          <InvoiceForm
            key={result.fileId}
            initial={draftToForm(result.draft)}
            initialCari={
              result.draft.cariId
                ? { id: result.draft.cariId, title: result.draft.cariTitle ?? '' }
                : null
            }
            source="Xml"
            submitLabel="Faturayı kaydet"
            busy={createState.isLoading}
            error={createState.error}
            onCancel={() => void navigate(FATURALAR_PATH)}
            onSubmit={async (input) => {
              const r = await create(input)
              if ('data' in r && r.data)
                void navigate(faturaPath(r.data.id), { replace: true, state: { saved: true } })
            }}
          />
        </>
      )}
    </>
  )
}
