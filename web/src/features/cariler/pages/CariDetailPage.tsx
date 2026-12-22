import { useEffect, useState } from 'react'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Link from '@mui/material/Link'
import Paper from '@mui/material/Paper'
import Skeleton from '@mui/material/Skeleton'
import Snackbar from '@mui/material/Snackbar'
import Stack from '@mui/material/Stack'
import Tab from '@mui/material/Tab'
import Table from '@mui/material/Table'
import TableBody from '@mui/material/TableBody'
import TableCell from '@mui/material/TableCell'
import TableRow from '@mui/material/TableRow'
import Tabs from '@mui/material/Tabs'
import ArrowBackOutlined from '@mui/icons-material/ArrowBackOutlined'
import DeleteOutlined from '@mui/icons-material/DeleteOutlined'
import EditOutlined from '@mui/icons-material/EditOutlined'
import MailOutlined from '@mui/icons-material/MailOutlined'
import PictureAsPdfOutlined from '@mui/icons-material/PictureAsPdfOutlined'
import { Link as RouterLink, useLocation, useNavigate, useParams } from 'react-router'
import { getErrorMessage } from '@/shared/api/errors'
import { ConfirmDialog } from '@/shared/components/ConfirmDialog'
import { PageHeader } from '@/shared/components/PageHeader'
import { StatusChip } from '@/shared/components/StatusChip'
import {
  useDeleteCariMutation,
  useGetCariQuery,
  useSetCariActiveMutation,
  useUpdateCariMutation,
} from '../api'
import { CariFormDialog } from '../components/CariFormDialog'
import { StatementPdfDialog } from '@/features/ekstre'
import { SendMailDialog } from '@/features/mail'
import { CariBalanceSummary, CariTransactionsPanel } from '@/features/hareketler'
import { CARILER_PATH } from '../constants'
import type { Cari } from '../types'

const rows: { key: keyof Cari; label: string }[] = [
  { key: 'title', label: 'Ünvan' },
  { key: 'taxNumber', label: 'Vergi No / TCKN' },
  { key: 'taxOffice', label: 'Vergi dairesi' },
  { key: 'email', label: 'E-posta' },
  { key: 'phone', label: 'Telefon' },
  { key: 'contactPerson', label: 'Yetkili kişi' },
  { key: 'address', label: 'Adres' },
  { key: 'city', label: 'İl' },
  { key: 'district', label: 'İlçe' },
  { key: 'note', label: 'Not' },
]

type Confirm = 'deactivate' | 'delete' | null

/** Cari detayı: bilgiler, hareketler (faturalar), düzenle, pasifleştir/aktifleştir, sil. Bakiye Faz 4'te eklenir. */
export default function CariDetailPage() {
  const { id = '' } = useParams()
  const navigate = useNavigate()
  const location = useLocation()
  const { data: cari, isLoading, error } = useGetCariQuery(id)
  const [update, updateState] = useUpdateCariMutation()
  const [setActive, setActiveState] = useSetCariActiveMutation()
  const [remove, removeState] = useDeleteCariMutation()
  const [tab, setTab] = useState(0)
  const [editing, setEditing] = useState(false)
  const [statementOpen, setStatementOpen] = useState(false)
  const [mailOpen, setMailOpen] = useState(false)
  const [confirm, setConfirm] = useState<Confirm>(null)
  const [message, setMessage] = useState<string | null>(
    (location.state as { created?: boolean } | null)?.created ? 'Cari eklendi.' : null,
  )

  useEffect(() => {
    if (cari) document.title = `${cari.title} — Mürekkep`
  }, [cari])

  const actionError = setActiveState.error ?? removeState.error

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

      {isLoading && <Skeleton variant="rounded" height={300} />}
      {error && <Alert severity="error">{getErrorMessage(error)}</Alert>}

      {cari && (
        <>
          <PageHeader
            title={cari.title}
            subtitle={
              <Stack
                component="span"
                direction="row"
                spacing={1}
                sx={{ alignItems: 'center', flexWrap: 'wrap', rowGap: 0.5 }}
              >
                <span>{cari.taxNumber}</span>
                <StatusChip active={cari.isActive} />
                <CariBalanceSummary cariId={cari.id} />
              </Stack>
            }
            actions={
              <Stack direction="row" spacing={1} sx={{ flexWrap: 'wrap', rowGap: 1 }}>
                <Button
                  variant="outlined"
                  startIcon={<PictureAsPdfOutlined />}
                  onClick={() => setStatementOpen(true)}
                >
                  Ekstre PDF
                </Button>
                <Button
                  variant="outlined"
                  startIcon={<MailOutlined />}
                  onClick={() => setMailOpen(true)}
                >
                  Ekstreyi mail ile gönder
                </Button>
                <Button
                  variant="outlined"
                  startIcon={<EditOutlined />}
                  onClick={() => setEditing(true)}
                >
                  Düzenle
                </Button>
                {cari.isActive ? (
                  <Button variant="outlined" onClick={() => setConfirm('deactivate')}>
                    Pasifleştir
                  </Button>
                ) : (
                  <Button
                    variant="outlined"
                    disabled={setActiveState.isLoading}
                    onClick={async () => {
                      const r = await setActive({ id: cari.id, active: true })
                      if (!('error' in r)) setMessage('Cari aktifleştirildi.')
                    }}
                  >
                    Aktifleştir
                  </Button>
                )}
                <Button
                  color="error"
                  variant="outlined"
                  startIcon={<DeleteOutlined />}
                  onClick={() => setConfirm('delete')}
                >
                  Sil
                </Button>
              </Stack>
            }
          />

          {actionError && (
            <Alert severity="error" sx={{ mb: 2 }}>
              {getErrorMessage(actionError)}
            </Alert>
          )}

          <Paper variant="outlined">
            <Tabs
              value={tab}
              onChange={(_, v: number) => setTab(v)}
              aria-label="Cari bölümleri"
              sx={{ borderBottom: 1, borderColor: 'divider', px: 1 }}
            >
              <Tab label="Bilgiler" id="cari-tab-0" aria-controls="cari-panel-0" />
              <Tab label="Hareketler" id="cari-tab-1" aria-controls="cari-panel-1" />
            </Tabs>
            <div role="tabpanel" id="cari-panel-0" aria-labelledby="cari-tab-0" hidden={tab !== 0}>
              {tab === 0 && (
                <Table size="small" aria-label="Cari bilgileri">
                  <TableBody>
                    {rows.map(({ key, label }) => (
                      <TableRow key={key}>
                        <TableCell
                          component="th"
                          scope="row"
                          sx={{ width: { xs: '38%', sm: 200 }, color: 'text.secondary' }}
                        >
                          {label}
                        </TableCell>
                        <TableCell sx={{ wordBreak: 'break-word', whiteSpace: 'pre-line' }}>
                          {key === 'email' && cari.email ? (
                            <Link href={`mailto:${cari.email}`}>{cari.email}</Link>
                          ) : (
                            (cari[key] as string | null) || '—'
                          )}
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              )}
            </div>
            <div role="tabpanel" id="cari-panel-1" aria-labelledby="cari-tab-1" hidden={tab !== 1}>
              {tab === 1 && (
                <CariTransactionsPanel
                  cari={{ id: cari.id, title: cari.title }}
                  canAdd={cari.isActive}
                />
              )}
            </div>
          </Paper>

          <CariFormDialog
            open={editing}
            title="Cariyi düzenle"
            submitLabel="Kaydet"
            initial={cari}
            busy={updateState.isLoading}
            error={updateState.error}
            onClose={() => {
              setEditing(false)
              updateState.reset()
            }}
            onSubmit={async (info) => {
              const r = await update({ id: cari.id, ...info })
              if ('data' in r) {
                setEditing(false)
                setMessage('Cari kaydedildi.')
              }
            }}
          />

          <ConfirmDialog
            open={confirm === 'deactivate'}
            title="Cari pasifleştirilsin mi?"
            message="Pasif cari listede varsayılan olarak görünmez ve yeni işlemlerde seçilemez. Geçmiş kayıtları korunur; istediğiniz zaman yeniden aktifleştirebilirsiniz."
            confirmLabel="Pasifleştir"
            busy={setActiveState.isLoading}
            onClose={() => setConfirm(null)}
            onConfirm={async () => {
              const r = await setActive({ id: cari.id, active: false })
              setConfirm(null)
              if (!('error' in r)) setMessage('Cari pasifleştirildi.')
            }}
          />
          <ConfirmDialog
            open={confirm === 'delete'}
            title="Cari silinsin mi?"
            message={
              <>
                <strong>{cari.title}</strong> silinecek. Hareketi olan cariler silinemez; onları
                pasifleştirebilirsiniz.
              </>
            }
            confirmLabel="Sil"
            color="error"
            busy={removeState.isLoading}
            onClose={() => setConfirm(null)}
            onConfirm={async () => {
              const r = await remove(cari.id)
              setConfirm(null)
              if (!('error' in r)) void navigate(CARILER_PATH, { replace: true })
            }}
          />
          <StatementPdfDialog
            open={statementOpen}
            cariId={cari.id}
            cariTitle={cari.title}
            onClose={() => setStatementOpen(false)}
          />
          <SendMailDialog
            open={mailOpen}
            target={{ kind: 'statement', cariId: cari.id, title: cari.title }}
            onClose={() => setMailOpen(false)}
          />
        </>
      )}

      <Snackbar
        open={message !== null}
        autoHideDuration={3000}
        onClose={() => setMessage(null)}
        message={message ?? ''}
      />
    </>
  )
}
