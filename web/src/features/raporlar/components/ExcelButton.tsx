import { useState } from 'react'
import Button from '@mui/material/Button'
import Snackbar from '@mui/material/Snackbar'
import GridOnOutlined from '@mui/icons-material/GridOnOutlined'
import PictureAsPdfOutlined from '@mui/icons-material/PictureAsPdfOutlined'
import { getErrorMessage, type ApiError } from '@/shared/api/errors'
import { saveDownloadedFile } from '@/shared/utils'
import { useDownloadReportFileMutation, type ExcelRequest } from '../api'

interface ExcelButtonProps {
  request: ExcelRequest
  format?: 'xlsx' | 'pdf'
  disabled?: boolean
}

/** Raporu mevcut filtrelerle Excel (veya PDF) olarak indirir (K-071). */
export function ExcelButton({ request, format = 'xlsx', disabled }: ExcelButtonProps) {
  const [download, { isLoading }] = useDownloadReportFileMutation()
  const [error, setError] = useState<string | null>(null)

  const onClick = async () => {
    try {
      saveDownloadedFile(await download({ ...request, format }).unwrap())
    } catch (e) {
      setError(getErrorMessage(e as ApiError))
    }
  }

  return (
    <>
      <Button
        variant="outlined"
        startIcon={format === 'pdf' ? <PictureAsPdfOutlined /> : <GridOnOutlined />}
        onClick={() => void onClick()}
        disabled={disabled || isLoading}
      >
        {isLoading ? 'Hazırlanıyor…' : format === 'pdf' ? 'PDF indir' : "Excel'e aktar"}
      </Button>
      <Snackbar
        open={error !== null}
        autoHideDuration={6000}
        onClose={() => setError(null)}
        message={error ?? ''}
      />
    </>
  )
}
