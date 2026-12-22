import { useEffect } from 'react'
import Alert from '@mui/material/Alert'
import Link from '@mui/material/Link'
import Skeleton from '@mui/material/Skeleton'
import ArrowBackOutlined from '@mui/icons-material/ArrowBackOutlined'
import { Link as RouterLink, useNavigate, useParams, useSearchParams } from 'react-router'
import { useGetCariQuery } from '@/features/cariler'
import { getErrorMessage } from '@/shared/api/errors'
import { PageHeader } from '@/shared/components/PageHeader'
import { useCreateInvoiceMutation, useGetInvoiceQuery, useUpdateInvoiceMutation } from '../api'
import { InvoiceForm } from '../components/InvoiceForm'
import { FATURALAR_PATH, faturaPath } from '../constants'
import { emptyInvoice, invoiceToForm } from '../schema'

/** Yeni fatura (/panel/faturalar/yeni?yon=satis|alis&cari=…) ve düzenleme (/panel/faturalar/:id/duzenle). */
export default function InvoiceEditorPage() {
  const { id } = useParams()
  const editing = id !== undefined
  const navigate = useNavigate()
  const [params] = useSearchParams()
  const {
    data: invoice,
    isLoading,
    error: loadError,
  } = useGetInvoiceQuery(id ?? '', { skip: !editing })
  const [create, createState] = useCreateInvoiceMutation()
  const [update, updateState] = useUpdateInvoiceMutation()
  // Cari detayından "Fatura ekle" ile gelindiyse cari önceden seçili gelir.
  const presetCariId = editing ? null : params.get('cari')
  const presetCari = useGetCariQuery(presetCariId ?? '', { skip: !presetCariId })
  const direction = params.get('yon') === 'alis' ? 'Purchase' : 'Sales'
  const title = editing
    ? 'Faturayı düzenle'
    : direction === 'Sales'
      ? 'Yeni satış faturası'
      : 'Yeni alış faturası'

  useEffect(() => {
    document.title = `${title} — Mürekkep`
  }, [title])

  const back = editing && id ? faturaPath(id) : FATURALAR_PATH

  return (
    <>
      <Link
        component={RouterLink}
        to={back}
        variant="body2"
        sx={{ display: 'inline-flex', alignItems: 'center', gap: 0.5, mb: 2 }}
      >
        <ArrowBackOutlined fontSize="small" /> {editing ? 'Fatura' : 'Faturalar'}
      </Link>
      <PageHeader
        title={title}
        subtitle="Tutarları girin; KDV ve toplamlar anında hesaplanır. Resmi faturayı kaydettikten sonra PDF olarak ekleyebilirsiniz."
      />

      {editing && isLoading && <Skeleton variant="rounded" height={400} />}
      {loadError && <Alert severity="error">{getErrorMessage(loadError)}</Alert>}

      {!editing && presetCari.isFetching && <Skeleton variant="rounded" height={400} />}
      {!editing && !presetCari.isFetching && (
        <InvoiceForm
          key={presetCari.data?.id ?? 'yeni'}
          initial={emptyInvoice(direction, presetCari.data?.id ?? '')}
          initialCari={
            presetCari.data ? { id: presetCari.data.id, title: presetCari.data.title } : null
          }
          submitLabel="Kaydet"
          busy={createState.isLoading}
          error={createState.error}
          onCancel={() => void navigate(FATURALAR_PATH)}
          onSubmit={async (input) => {
            const r = await create(input)
            if ('data' in r && r.data)
              void navigate(faturaPath(r.data.id), { replace: true, state: { saved: true } })
          }}
        />
      )}
      {editing && invoice && (
        <InvoiceForm
          key={invoice.id}
          initial={invoiceToForm(invoice)}
          initialCari={{ id: invoice.cariId, title: invoice.cariTitle }}
          submitLabel="Kaydet"
          busy={updateState.isLoading}
          error={updateState.error}
          onCancel={() => void navigate(back)}
          onSubmit={async (input) => {
            const r = await update({ id: invoice.id, ...input })
            if ('data' in r && r.data)
              void navigate(back, { replace: true, state: { saved: true } })
          }}
        />
      )}
    </>
  )
}
