import { useMemo, useState } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Chip from '@mui/material/Chip'
import Grid from '@mui/material/Grid'
import Paper from '@mui/material/Paper'
import Skeleton from '@mui/material/Skeleton'
import Stack from '@mui/material/Stack'
import Tab from '@mui/material/Tab'
import Tabs from '@mui/material/Tabs'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { useAppSelector } from '@/app/hooks'
import { getErrorMessage, getFieldErrors } from '@/shared/api/errors'
import {
  useGetMailTemplatesQuery,
  useResetMailTemplateMutation,
  useUpdateMailTemplateMutation,
} from '../api'
import { SAMPLE_VALUES, TEMPLATE_KIND_LABELS } from '../constants'
import { renderPreview, unknownPlaceholders } from '../render'
import type { MailTemplate, MailTemplateKind } from '../types'
import { RichTextEditor } from './RichTextEditor'

const KINDS: MailTemplateKind[] = ['Invoice', 'Statement', 'Signature']

/** Fatura, ekstre ve imza şablonları; yer tutucu ekleme ve örnek değerlerle canlı önizleme. */
export function MailTemplatesEditor() {
  const { data, isLoading, error } = useGetMailTemplatesQuery()
  const [kind, setKind] = useState<MailTemplateKind>('Invoice')

  if (isLoading) return <Skeleton variant="rounded" height={420} />
  if (error || !data) return <Alert severity="error">{getErrorMessage(error)}</Alert>

  const template = data.find((t) => t.kind === kind)
  const signature = data.find((t) => t.kind === 'Signature')
  return (
    <Box>
      <Tabs
        value={kind}
        onChange={(_, v: MailTemplateKind) => setKind(v)}
        variant="scrollable"
        allowScrollButtonsMobile
        aria-label="Şablon türü"
        sx={{ mb: 2 }}
      >
        {KINDS.map((k) => (
          <Tab key={k} value={k} label={TEMPLATE_KIND_LABELS[k]} />
        ))}
      </Tabs>
      {template && (
        <TemplateForm
          // Kayıt veya varsayılana dönüş sonrası düzenleyici yeni içerikle kurulur.
          key={`${template.kind}-${template.body}-${template.subject}`}
          template={template}
          signatureBody={kind === 'Signature' ? null : (signature?.body ?? '')}
        />
      )}
    </Box>
  )
}

function TemplateForm({
  template,
  signatureBody,
}: {
  template: MailTemplate
  signatureBody: string | null
}) {
  const companyTitle = useAppSelector((s) => s.auth.user?.company?.title) ?? 'Şirketiniz'
  const [subject, setSubject] = useState(template.subject ?? '')
  const [body, setBody] = useState(template.body)
  const [save, saveState] = useUpdateMailTemplateMutation()
  const [reset, resetState] = useResetMailTemplateMutation()
  const [saved, setSaved] = useState(false)
  const isSignature = template.kind === 'Signature'
  const subjectPlaceholders = template.placeholders.filter((p) => p !== 'SirketLogo')

  const serverErrors = getFieldErrors(saveState.error)
  const subjectUnknown = isSignature ? [] : unknownPlaceholders(subject, subjectPlaceholders)
  const bodyUnknown = unknownPlaceholders(body, template.placeholders)
  const subjectError =
    (subjectUnknown.length
      ? `Bilinmeyen yer tutucu: ${subjectUnknown.map((u) => `{{${u}}}`).join(', ')}.`
      : undefined) ??
    (!isSignature && !subject.trim() ? 'Konu girin.' : undefined) ??
    serverErrors.subject
  const bodyError =
    (bodyUnknown.length
      ? `Bilinmeyen yer tutucu: ${bodyUnknown.map((u) => `{{${u}}}`).join(', ')}.`
      : undefined) ?? serverErrors.body

  const values = useMemo(() => ({ ...SAMPLE_VALUES, SirketUnvan: companyTitle }), [companyTitle])
  const previewHtml = renderPreview(body + (signatureBody ?? ''), values)

  return (
    <Grid container spacing={2}>
      <Grid size={{ xs: 12, lg: 7 }}>
        <Paper variant="outlined" sx={{ p: 2 }}>
          <Stack spacing={2}>
            <Stack direction="row" spacing={1} sx={{ alignItems: 'center' }}>
              <Typography variant="subtitle1">{TEMPLATE_KIND_LABELS[template.kind]}</Typography>
              {template.isDefault && <Chip size="small" label="Varsayılan metin" />}
            </Stack>
            {!isSignature && (
              <TextField
                label="Konu"
                value={subject}
                onChange={(e) => {
                  setSaved(false)
                  setSubject(e.target.value)
                }}
                error={!!subjectError}
                helperText={
                  subjectError ??
                  `Kullanılabilir: ${subjectPlaceholders.map((p) => `{{${p}}}`).join(' ')}`
                }
                required
              />
            )}
            <RichTextEditor
              label={isSignature ? 'İmza' : 'Mail metni'}
              initialValue={template.body}
              onChange={(html) => {
                setSaved(false)
                setBody(html)
              }}
              placeholders={template.placeholders}
              error={bodyError}
              helperText={
                isSignature
                  ? 'İmza fatura ve ekstre maillerinin sonuna eklenir.'
                  : 'İmza bu metnin altına eklenir.'
              }
            />
            {saveState.error && Object.keys(serverErrors).length === 0 && (
              <Alert severity="error">{getErrorMessage(saveState.error)}</Alert>
            )}
            {saved && <Alert severity="success">Şablon kaydedildi.</Alert>}
            <Box sx={{ display: 'flex', gap: 1, justifyContent: 'flex-end', flexWrap: 'wrap' }}>
              <Button
                disabled={template.isDefault || resetState.isLoading}
                onClick={() => void reset(template.kind)}
              >
                Varsayılana dön
              </Button>
              <Button
                variant="contained"
                disabled={!!subjectError || !!bodyError || saveState.isLoading}
                onClick={async () => {
                  const r = await save({
                    kind: template.kind,
                    subject: isSignature ? null : subject,
                    body,
                  })
                  if ('data' in r) setSaved(true)
                }}
              >
                Kaydet
              </Button>
            </Box>
          </Stack>
        </Paper>
      </Grid>
      <Grid size={{ xs: 12, lg: 5 }}>
        <Paper variant="outlined" component="section" aria-label="Önizleme" sx={{ p: 2 }}>
          <Typography variant="subtitle2" color="text.secondary">
            Önizleme (örnek değerlerle)
          </Typography>
          {!isSignature && (
            <Typography variant="body2" sx={{ mt: 1, fontWeight: 600 }}>
              Konu:{' '}
              {renderPreview(subject, values)
                .replace(/&amp;/g, '&')
                .replace(/&lt;/g, '<')
                .replace(/&gt;/g, '>')}
            </Typography>
          )}
          <Box
            data-testid="mail-onizleme"
            sx={{
              mt: 1,
              p: 1.5,
              bgcolor: 'background.default',
              borderRadius: 1,
              '& p': { my: 0.75 },
              '& .logo-yeri': {
                display: 'inline-block',
                px: 1,
                py: 0.5,
                border: 1,
                borderColor: 'divider',
                fontSize: 12,
              },
            }}
            // İçerik TipTap çıktısıdır (şemaya uygun HTML); değerler encode edilir.
            dangerouslySetInnerHTML={{ __html: previewHtml }}
          />
        </Paper>
      </Grid>
    </Grid>
  )
}
