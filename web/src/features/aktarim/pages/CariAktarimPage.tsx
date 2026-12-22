import { useEffect, useMemo, useState } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import FormControlLabel from '@mui/material/FormControlLabel'
import Link from '@mui/material/Link'
import Paper from '@mui/material/Paper'
import Switch from '@mui/material/Switch'
import Typography from '@mui/material/Typography'
import useMediaQuery from '@mui/material/useMediaQuery'
import { useTheme } from '@mui/material/styles'
import ArrowBackOutlined from '@mui/icons-material/ArrowBackOutlined'
import GridOnOutlined from '@mui/icons-material/GridOnOutlined'
import { Link as RouterLink } from 'react-router'
import { CARILER_PATH } from '@/features/cariler'
import { getErrorMessage, getFieldErrors, type ApiError } from '@/shared/api/errors'
import { PageHeader } from '@/shared/components/PageHeader'
import { saveDownloadedFile } from '@/shared/utils'
import {
  useCommitCariImportMutation,
  useDownloadCariTemplateMutation,
  usePreviewCariExcelMutation,
} from '../api'
import {
  applyCommitErrors,
  toCommitRows,
  toEditableRows,
  validateRows,
  type EditableCariRow,
} from '../cariImport'
import { CariImportCards } from '../components/CariImportCards'
import { CariImportGrid } from '../components/CariImportGrid'
import { FileDropZone } from '../components/FileDropZone'
import { EXCEL_MAX_BYTES, EXCEL_MAX_ROWS } from '../constants'

/**
 * Excel ile cari aktarımı (01-PROJE-TANIMI.md §10.2): şablon indir → doldur → yükle → satırları düzelt/sil →
 * onayla. Kayıt hepsi ya da hiçbiri (K-076); hata varken onay pasif.
 */
export default function CariAktarimPage() {
  const theme = useTheme()
  const isDesktop = useMediaQuery(theme.breakpoints.up('md'))
  const [downloadTemplate, templateState] = useDownloadCariTemplateMutation()
  const [preview, previewState] = usePreviewCariExcelMutation()
  const [commit, commitState] = useCommitCariImportMutation()
  const [rows, setRows] = useState<EditableCariRow[] | null>(null)
  const [fileName, setFileName] = useState('')
  const [onlyErrors, setOnlyErrors] = useState(false)
  const [localError, setLocalError] = useState<string | null>(null)
  const [created, setCreated] = useState<number | null>(null)

  useEffect(() => {
    document.title = "Excel'den cari aktarımı — Mürekkep"
  }, [])

  const errors = useMemo(() => validateRows(rows ?? []), [rows])
  const visible = (rows ?? []).filter((r) => !onlyErrors || errors.has(r.key))

  const onFile = async (file: File) => {
    setLocalError(null)
    setCreated(null)
    const r = await preview(file)
    if ('data' in r && r.data) {
      setRows(toEditableRows(r.data.rows))
      setFileName(r.data.fileName)
    }
  }

  const onTemplate = async () => {
    try {
      saveDownloadedFile(await downloadTemplate().unwrap())
    } catch (e) {
      setLocalError(getErrorMessage(e as ApiError))
    }
  }

  const update = (key: string, change: (row: EditableCariRow) => EditableCariRow) =>
    setRows((current) => current?.map((r) => (r.key === key ? change(r) : r)) ?? null)

  const onCommit = async () => {
    if (!rows) return
    const r = await commit(toCommitRows(rows))
    if ('data' in r && r.data) {
      setCreated(r.data.created)
      setRows(null)
    } else if ('error' in r) {
      setRows(applyCommitErrors(rows, getFieldErrors(r.error as ApiError)))
    }
  }

  const error =
    localError ??
    (previewState.error ? getErrorMessage(previewState.error) : null) ??
    (commitState.error && Object.keys(getFieldErrors(commitState.error)).length === 0
      ? getErrorMessage(commitState.error)
      : null)

  return (
    <>
      <Link
        component={RouterLink}
        to={CARILER_PATH}
        variant="body2"
        sx={{ display: 'inline-flex', alignItems: 'center', gap: 0.5, mb: 2 }}
      >
        <ArrowBackOutlined fontSize="small" /> Cariler
      </Link>
      <PageHeader
        title="Excel'den cari aktarımı"
        subtitle={`Şablonu indirip doldurun, sonra yükleyin. Satırları ekranda düzeltip onaylayın; en fazla ${EXCEL_MAX_ROWS} satır.`}
        actions={
          <Button
            variant="outlined"
            startIcon={<GridOnOutlined />}
            onClick={() => void onTemplate()}
            disabled={templateState.isLoading}
          >
            Şablonu indir
          </Button>
        }
      />

      {error && (
        <Alert severity="error" sx={{ mb: 2 }}>
          {error}
        </Alert>
      )}
      {created !== null && (
        <Alert severity="success" sx={{ mb: 2 }}>
          {created} cari eklendi.{' '}
          <Link component={RouterLink} to={CARILER_PATH}>
            Carilere git
          </Link>
        </Alert>
      )}

      {!rows && (
        <FileDropZone
          extension=".xlsx"
          maxBytes={EXCEL_MAX_BYTES}
          label="Doldurduğunuz Excel dosyasını buraya bırakın"
          hint="Sadece .xlsx · en fazla 5 MB"
          busy={previewState.isLoading}
          onFile={(f) => void onFile(f)}
          onReject={setLocalError}
        />
      )}

      {rows && (
        <>
          <Paper
            variant="outlined"
            component="section"
            aria-label="Aktarım özeti"
            sx={{
              p: 2,
              mb: 2,
              display: 'flex',
              flexWrap: 'wrap',
              alignItems: 'center',
              gap: 2,
              justifyContent: 'space-between',
            }}
          >
            <Box sx={{ minWidth: 0 }}>
              <Typography variant="subtitle2" sx={{ wordBreak: 'break-all' }}>
                {fileName}
              </Typography>
              <Typography variant="body2">
                {rows.length} satır ·{' '}
                <Box
                  component="span"
                  sx={{ color: errors.size ? 'error.main' : 'success.main', fontWeight: 600 }}
                >
                  {errors.size ? `${errors.size} satırda hata var` : 'Hata yok'}
                </Box>
              </Typography>
            </Box>
            <FormControlLabel
              control={
                <Switch checked={onlyErrors} onChange={(e) => setOnlyErrors(e.target.checked)} />
              }
              label="Sadece hatalı satırlar"
            />
            <Box sx={{ display: 'flex', gap: 1 }}>
              <Button
                onClick={() => {
                  setRows(null)
                  previewState.reset()
                  commitState.reset()
                }}
                disabled={commitState.isLoading}
              >
                Vazgeç
              </Button>
              <Button
                variant="contained"
                onClick={() => void onCommit()}
                disabled={errors.size > 0 || rows.length === 0 || commitState.isLoading}
              >
                Onayla ve kaydet
              </Button>
            </Box>
          </Paper>

          {rows.length === 0 ? (
            <Typography color="text.secondary">Tüm satırları sildiniz.</Typography>
          ) : isDesktop ? (
            <CariImportGrid
              rows={visible}
              errors={errors}
              onChange={(key, field, value) =>
                update(key, (r) => ({ ...r, values: { ...r.values, [field]: value } }))
              }
              onDelete={(key) => setRows((c) => c?.filter((r) => r.key !== key) ?? null)}
            />
          ) : (
            <CariImportCards
              rows={visible}
              errors={errors}
              onSave={(key, values) => update(key, (r) => ({ ...r, values }))}
              onDelete={(key) => setRows((c) => c?.filter((r) => r.key !== key) ?? null)}
            />
          )}
        </>
      )}
    </>
  )
}
