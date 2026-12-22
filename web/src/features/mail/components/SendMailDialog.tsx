import { useState } from 'react'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Checkbox from '@mui/material/Checkbox'
import Chip from '@mui/material/Chip'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogTitle from '@mui/material/DialogTitle'
import FormControlLabel from '@mui/material/FormControlLabel'
import Link from '@mui/material/Link'
import Skeleton from '@mui/material/Skeleton'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import useMediaQuery from '@mui/material/useMediaQuery'
import { useTheme } from '@mui/material/styles'
import AttachFileOutlined from '@mui/icons-material/AttachFileOutlined'
import SendOutlined from '@mui/icons-material/SendOutlined'
import { skipToken } from '@reduxjs/toolkit/query'
import { Link as RouterLink } from 'react-router'
import { statementYears } from '@/features/ekstre'
import { getErrorMessage, getFieldErrors } from '@/shared/api/errors'
import { todayIstanbul } from '@/shared/utils'
import {
  useGetInvoiceMailDraftQuery,
  useGetStatementMailDraftQuery,
  useSendInvoiceMailMutation,
  useSendStatementMailMutation,
} from '../api'
import { MAIL_PATH, STATUS_LABELS } from '../constants'
import { isEmail, splitRecipients, unknownPlaceholders } from '../render'
import type { MailDraft, MailLog, MailTarget } from '../types'
import { RichTextEditor } from './RichTextEditor'

interface SendMailDialogProps {
  open: boolean
  target: MailTarget
  onClose: () => void
  /** Gönderim kuyruğa alınınca (sonuç kaydıyla). */
  onSent?: (log: MailLog) => void
}

/**
 * Göndermeden önce alıcı, konu ve metin önizlenip düzenlenir (01-PROJE-TANIMI.md §11). Fatura mailinin eki resmi
 * PDF'tir (K-024); ekstre mailinde seçilen yılın ekstre PDF'i. "Bana da gizli kopya gönder" isteğe bağlı (K-080).
 */
export function SendMailDialog({ open, target, onClose, onSent }: SendMailDialogProps) {
  const theme = useTheme()
  const fullScreen = useMediaQuery(theme.breakpoints.down('sm'))
  const currentYear = Number(todayIstanbul().slice(0, 4))
  const [year, setYear] = useState(currentYear)
  const invoiceDraft = useGetInvoiceMailDraftQuery(
    open && target.kind === 'invoice' ? target.invoiceId : skipToken,
  )
  const statementDraft = useGetStatementMailDraftQuery(
    open && target.kind === 'statement' ? { cariId: target.cariId, year } : skipToken,
  )
  const draft = target.kind === 'invoice' ? invoiceDraft : statementDraft

  return (
    <Dialog
      open={open}
      onClose={onClose}
      fullScreen={fullScreen}
      maxWidth="md"
      fullWidth
      aria-labelledby="mail-gonder-baslik"
    >
      <DialogTitle id="mail-gonder-baslik">
        {target.kind === 'invoice' ? 'Faturayı mail ile gönder' : 'Ekstreyi mail ile gönder'}
        <Typography variant="body2" color="text.secondary">
          {target.title}
        </Typography>
      </DialogTitle>
      {target.kind === 'statement' && (
        <DialogContent sx={{ flex: '0 0 auto', pb: 0 }}>
          <TextField
            select
            label="Yıl"
            value={year}
            onChange={(e) => setYear(Number(e.target.value))}
            slotProps={{ select: { native: true }, inputLabel: { shrink: true } }}
            sx={{ mt: 1, maxWidth: 160 }}
          >
            {statementYears(currentYear).map((y) => (
              <option key={y} value={y}>
                {y}
              </option>
            ))}
          </TextField>
        </DialogContent>
      )}
      {draft.isFetching && (
        <DialogContent>
          <Skeleton variant="rounded" height={320} aria-label="Taslak hazırlanıyor" />
        </DialogContent>
      )}
      {!draft.isFetching && draft.error && (
        <>
          <DialogContent>
            <Alert severity="error">{getErrorMessage(draft.error)}</Alert>
          </DialogContent>
          <DialogActions>
            <Button onClick={onClose}>Kapat</Button>
          </DialogActions>
        </>
      )}
      {!draft.isFetching && draft.data && (
        <DraftForm
          // Yıl değişince taslak baştan kurulur.
          key={`${target.kind}-${year}-${draft.fulfilledTimeStamp ?? 0}`}
          draft={draft.data}
          target={target}
          year={year}
          onClose={onClose}
          onSent={onSent}
        />
      )}
    </Dialog>
  )
}

function DraftForm({
  draft,
  target,
  year,
  onClose,
  onSent,
}: {
  draft: MailDraft
  target: MailTarget
  year: number
  onClose: () => void
  onSent?: (log: MailLog) => void
}) {
  const [to, setTo] = useState(draft.to.join(', '))
  const [subject, setSubject] = useState(draft.subject)
  const [body, setBody] = useState(draft.body)
  const [bccSelf, setBccSelf] = useState(draft.bccSelfByDefault)
  const [touched, setTouched] = useState(false)
  const [result, setResult] = useState<MailLog | null>(null)
  const [sendInvoice, invoiceState] = useSendInvoiceMailMutation()
  const [sendStatement, statementState] = useSendStatementMailMutation()
  const sendState = target.kind === 'invoice' ? invoiceState : statementState
  const serverErrors = getFieldErrors(sendState.error)

  const recipients = splitRecipients(to)
  const invalid = recipients.filter((r) => !isEmail(r))
  const toError =
    recipients.length === 0
      ? 'En az bir alıcı girin.'
      : invalid.length
        ? `Geçersiz adres: ${invalid.join(', ')}`
        : recipients.length > 10
          ? 'En fazla 10 alıcı girilebilir.'
          : serverErrors.to
  const subjectPlaceholders = draft.placeholders.filter((p) => p !== 'SirketLogo')
  const subjectUnknown = unknownPlaceholders(subject, subjectPlaceholders)
  const bodyUnknown = unknownPlaceholders(body, draft.placeholders)
  const subjectError = !subject.trim()
    ? 'Konu girin.'
    : subjectUnknown.length
      ? `Bilinmeyen yer tutucu: ${subjectUnknown.map((u) => `{{${u}}}`).join(', ')}.`
      : serverErrors.subject
  const bodyError = bodyUnknown.length
    ? `Bilinmeyen yer tutucu: ${bodyUnknown.map((u) => `{{${u}}}`).join(', ')}.`
    : serverErrors.body
  const blocked = !draft.isConfigured || draft.remainingToday <= 0

  const submit = async () => {
    setTouched(true)
    if (toError || subjectError || bodyError || blocked) return
    const input = { to: recipients, subject, body, bccSelf }
    const r =
      target.kind === 'invoice'
        ? await sendInvoice({ invoiceId: target.invoiceId, ...input })
        : await sendStatement({ cariId: target.cariId, year, ...input })
    if ('data' in r && r.data) {
      setResult(r.data)
      onSent?.(r.data)
    }
  }

  if (result) {
    return (
      <>
        <DialogContent>
          {result.status === 'Failed' ? (
            <Alert severity="error">Mail gönderilemedi: {result.error}</Alert>
          ) : result.status === 'Sent' ? (
            <Alert severity="success">Mail gönderildi: {result.to.join(', ')}</Alert>
          ) : (
            <Alert severity="info">
              Mail gönderim kuyruğuna alındı ({STATUS_LABELS[result.status]}). Sonucu gönderim
              geçmişinden izleyebilirsiniz.
            </Alert>
          )}
        </DialogContent>
        <DialogActions>
          <Button variant="contained" onClick={onClose}>
            Kapat
          </Button>
        </DialogActions>
      </>
    )
  }

  return (
    <>
      <DialogContent>
        <Stack spacing={2} sx={{ pt: 1 }}>
          {!draft.isConfigured && (
            <Alert severity="warning">
              Mail göndermek için önce{' '}
              <Link component={RouterLink} to={MAIL_PATH}>
                SMTP ayarlarını
              </Link>{' '}
              girin.
            </Alert>
          )}
          {draft.isConfigured && draft.remainingToday <= 0 && (
            <Alert severity="warning">
              Bugünkü gönderim sınırına ulaşıldı. Yarın tekrar deneyin.
            </Alert>
          )}
          <TextField
            label="Alıcılar"
            value={to}
            onChange={(e) => setTo(e.target.value)}
            onBlur={() => setTouched(true)}
            error={touched && !!toError}
            helperText={(touched && toError) || 'Birden fazla adresi virgülle ayırın.'}
            required
          />
          <TextField
            label="Konu"
            value={subject}
            onChange={(e) => setSubject(e.target.value)}
            error={!!subjectError}
            helperText={subjectError}
            required
          />
          <RichTextEditor
            label="Mail metni"
            initialValue={draft.body}
            onChange={setBody}
            placeholders={draft.placeholders}
            error={bodyError}
            helperText="{{SirketLogo}} gönderimde şirket logosuyla değişir."
            minHeight={200}
          />
          <Stack
            direction={{ xs: 'column', sm: 'row' }}
            spacing={1}
            sx={{ alignItems: { sm: 'center' }, justifyContent: 'space-between' }}
          >
            <Chip
              icon={<AttachFileOutlined />}
              label={draft.attachmentName}
              variant="outlined"
              sx={{ maxWidth: '100%' }}
            />
            <FormControlLabel
              control={
                <Checkbox checked={bccSelf} onChange={(e) => setBccSelf(e.target.checked)} />
              }
              label={`Bana da gizli kopya gönder${draft.fromAddress ? ` (${draft.fromAddress})` : ''}`}
            />
          </Stack>
          {sendState.error && Object.keys(serverErrors).length === 0 && (
            <Alert severity="error">{getErrorMessage(sendState.error)}</Alert>
          )}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Typography variant="caption" color="text.secondary" sx={{ mr: 'auto', pl: 2 }}>
          Bugün kalan: {draft.remainingToday}
        </Typography>
        <Button onClick={onClose} disabled={sendState.isLoading}>
          Vazgeç
        </Button>
        <Button
          variant="contained"
          startIcon={<SendOutlined />}
          disabled={blocked || sendState.isLoading}
          onClick={() => void submit()}
        >
          Gönder
        </Button>
      </DialogActions>
    </>
  )
}
