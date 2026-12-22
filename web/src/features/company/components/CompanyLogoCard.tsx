import { useEffect, useRef, useState } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Paper from '@mui/material/Paper'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import DeleteOutlined from '@mui/icons-material/DeleteOutlined'
import UploadFileOutlined from '@mui/icons-material/UploadFileOutlined'
import { getErrorMessage } from '@/shared/api/errors'
import { ConfirmDialog } from '@/shared/components/ConfirmDialog'
import {
  useDeleteCompanyLogoMutation,
  useFetchCompanyLogoUrlMutation,
  useUploadCompanyLogoMutation,
} from '../api'

const MAX_SIZE = 1024 * 1024
const ACCEPTED = ['image/png', 'image/jpeg']

interface CompanyLogoCardProps {
  hasLogo: boolean
  onMessage: (message: string) => void
}

/**
 * Ekstre PDF başlığındaki şirket logosu (K-068): PNG/JPG, en fazla 1 MB. Logo yoksa başlıkta yalnız şirket bilgileri
 * yer alır. Önizleme yetkili istekle alınır (token bellekte; img src ile doğrudan istenemez).
 */
export function CompanyLogoCard({ hasLogo, onMessage }: CompanyLogoCardProps) {
  const input = useRef<HTMLInputElement>(null)
  const [preview, setPreview] = useState<string | null>(null)
  const [localError, setLocalError] = useState<string | null>(null)
  const [confirmDelete, setConfirmDelete] = useState(false)
  const [fetchUrl] = useFetchCompanyLogoUrlMutation()
  const [upload, uploadState] = useUploadCompanyLogoMutation()
  const [remove, removeState] = useDeleteCompanyLogoMutation()
  const [version, setVersion] = useState(0)

  useEffect(() => {
    if (!hasLogo) return
    let url: string | null = null
    let cancelled = false
    void fetchUrl().then((result) => {
      if ('data' in result && result.data) {
        url = result.data
        if (cancelled) URL.revokeObjectURL(url)
        else setPreview(url)
      }
    })
    return () => {
      cancelled = true
      if (url) URL.revokeObjectURL(url)
      setPreview(null)
    }
  }, [hasLogo, version, fetchUrl])

  const error = localError ?? (uploadState.error ? getErrorMessage(uploadState.error) : null)

  return (
    <Paper variant="outlined" sx={{ p: { xs: 2, md: 3 }, maxWidth: 800, mt: 2 }}>
      <Typography variant="h6" component="h2" sx={{ mb: 0.5 }}>
        Logo
      </Typography>
      <Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
        Cari ekstre PDF'lerinin başlığında görünür. PNG veya JPG, en fazla 1 MB.
      </Typography>
      <Stack
        direction={{ xs: 'column', sm: 'row' }}
        spacing={2}
        sx={{ alignItems: { sm: 'center' } }}
      >
        <Box
          sx={{
            width: 180,
            height: 80,
            border: 1,
            borderColor: 'divider',
            borderRadius: 1,
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'center',
            bgcolor: 'background.default',
          }}
        >
          {hasLogo && preview ? (
            <Box
              component="img"
              src={preview}
              alt="Şirket logosu"
              sx={{ maxWidth: '90%', maxHeight: '90%', objectFit: 'contain' }}
            />
          ) : (
            <Typography variant="body2" color="text.secondary">
              {hasLogo ? 'Yükleniyor…' : 'Logo yok'}
            </Typography>
          )}
        </Box>
        <Stack direction="row" spacing={1} sx={{ flexWrap: 'wrap', rowGap: 1 }}>
          <Button
            variant="outlined"
            startIcon={<UploadFileOutlined />}
            disabled={uploadState.isLoading}
            onClick={() => input.current?.click()}
          >
            {hasLogo ? 'Logoyu değiştir' : 'Logo yükle'}
          </Button>
          {hasLogo && (
            <Button
              variant="outlined"
              color="error"
              startIcon={<DeleteOutlined />}
              onClick={() => setConfirmDelete(true)}
            >
              Kaldır
            </Button>
          )}
        </Stack>
        <input
          ref={input}
          type="file"
          accept="image/png,image/jpeg"
          hidden
          aria-label="Logo dosyası"
          onChange={async (e) => {
            const file = e.target.files?.[0]
            e.target.value = ''
            setLocalError(null)
            if (!file) return
            if (!ACCEPTED.includes(file.type)) return setLocalError('Logo PNG veya JPG olmalı.')
            if (file.size > MAX_SIZE) return setLocalError("Logo 1 MB'tan büyük olamaz.")
            const result = await upload(file)
            if (!('error' in result)) {
              setVersion((v) => v + 1)
              onMessage('Logo kaydedildi.')
            }
          }}
        />
      </Stack>
      {error && (
        <Alert severity="error" sx={{ mt: 2 }}>
          {error}
        </Alert>
      )}
      <ConfirmDialog
        open={confirmDelete}
        title="Logo kaldırılsın mı?"
        message="Ekstre PDF'lerinin başlığında yalnız şirket bilgileri yer alır."
        confirmLabel="Kaldır"
        color="error"
        busy={removeState.isLoading}
        onClose={() => setConfirmDelete(false)}
        onConfirm={async () => {
          const result = await remove()
          setConfirmDelete(false)
          if (!('error' in result)) onMessage('Logo kaldırıldı.')
        }}
      />
    </Paper>
  )
}
