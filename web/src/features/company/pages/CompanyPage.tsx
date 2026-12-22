import { useEffect, useState } from 'react'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Paper from '@mui/material/Paper'
import Skeleton from '@mui/material/Skeleton'
import Snackbar from '@mui/material/Snackbar'
import Table from '@mui/material/Table'
import TableBody from '@mui/material/TableBody'
import TableCell from '@mui/material/TableCell'
import TableRow from '@mui/material/TableRow'
import EditOutlined from '@mui/icons-material/EditOutlined'
import { getErrorMessage } from '@/shared/api/errors'
import { PageHeader } from '@/shared/components/PageHeader'
import { useGetMyCompanyQuery, useUpdateMyCompanyMutation } from '../api'
import { CompanyInfoForm } from '../components/CompanyInfoForm'
import { CompanyLogoCard } from '../components/CompanyLogoCard'
import type { Company } from '../types'

const rows: { key: keyof Company; label: string }[] = [
  { key: 'title', label: 'Ünvan' },
  { key: 'taxNumber', label: 'Vergi No / TCKN' },
  { key: 'taxOffice', label: 'Vergi dairesi' },
  { key: 'address', label: 'Adres' },
  { key: 'city', label: 'İl' },
  { key: 'district', label: 'İlçe' },
  { key: 'phone', label: 'Telefon' },
  { key: 'email', label: 'E-posta' },
]

/** Şirket kullanıcısının kendi şirket bilgileri: görüntüle / düzenle. */
export default function CompanyPage() {
  const { data, isLoading, error } = useGetMyCompanyQuery()
  const [update, updateState] = useUpdateMyCompanyMutation()
  const [editing, setEditing] = useState(false)
  const [message, setMessage] = useState<string | null>(null)

  useEffect(() => {
    document.title = 'Şirket bilgileri — Mürekkep'
  }, [])

  return (
    <>
      <PageHeader
        title="Şirket bilgileri"
        subtitle="Bu bilgiler ekstre ve maillerde şirketinizi tanıtmak için kullanılır."
        actions={
          !editing &&
          data && (
            <Button
              variant="outlined"
              startIcon={<EditOutlined />}
              onClick={() => setEditing(true)}
            >
              Düzenle
            </Button>
          )
        }
      />
      <Paper variant="outlined" sx={{ p: { xs: 2, md: 3 }, maxWidth: 800 }}>
        {isLoading && <Skeleton variant="rounded" height={240} />}
        {error && <Alert severity="error">{getErrorMessage(error)}</Alert>}
        {data && !editing && (
          <Table size="small" aria-label="Şirket bilgileri">
            <TableBody>
              {rows.map(({ key, label }) => (
                <TableRow key={key}>
                  <TableCell
                    component="th"
                    scope="row"
                    sx={{ width: { xs: '40%', sm: 200 }, color: 'text.secondary' }}
                  >
                    {label}
                  </TableCell>
                  <TableCell sx={{ wordBreak: 'break-word' }}>
                    {(data[key] as string | null) || '—'}
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        )}
        {data && editing && (
          <CompanyInfoForm
            initial={data}
            submitLabel="Kaydet"
            busy={updateState.isLoading}
            error={updateState.error}
            onCancel={() => setEditing(false)}
            onSubmit={async (info) => {
              const result = await update(info)
              if ('data' in result) {
                setEditing(false)
                setMessage('Şirket bilgileri kaydedildi.')
              }
            }}
          />
        )}
      </Paper>
      {data && <CompanyLogoCard hasLogo={data.hasLogo} onMessage={setMessage} />}
      <Snackbar
        open={message !== null}
        autoHideDuration={3000}
        onClose={() => setMessage(null)}
        message={message ?? ''}
      />
    </>
  )
}
