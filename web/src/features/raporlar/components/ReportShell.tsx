import type { ReactNode } from 'react'
import { useEffect } from 'react'
import Alert from '@mui/material/Alert'
import Breadcrumbs from '@mui/material/Breadcrumbs'
import Link from '@mui/material/Link'
import Typography from '@mui/material/Typography'
import { Link as RouterLink } from 'react-router'
import { getErrorMessage, type ApiError } from '@/shared/api/errors'
import { PageHeader } from '@/shared/components/PageHeader'
import { RAPORLAR_PATH } from '../filters'

interface ReportShellProps {
  title: string
  subtitle?: ReactNode
  actions?: ReactNode
  error?: unknown
  children: ReactNode
}

/** Rapor sayfası iskeleti: "Raporlar" yolu, başlık, işlemler (Excel), hata. */
export function ReportShell({ title, subtitle, actions, error, children }: ReportShellProps) {
  useEffect(() => {
    document.title = `${title} — Mürekkep`
  }, [title])

  return (
    <>
      <Breadcrumbs sx={{ mb: 1 }} aria-label="Konum">
        <Link component={RouterLink} to={RAPORLAR_PATH} underline="hover" color="inherit">
          Raporlar
        </Link>
        <Typography color="text.primary">{title}</Typography>
      </Breadcrumbs>
      <PageHeader title={title} subtitle={subtitle} actions={actions} />
      {error !== undefined && error !== null && (
        <Alert severity="error" sx={{ mb: 2 }}>
          {getErrorMessage(error as ApiError)}
        </Alert>
      )}
      {children}
    </>
  )
}
