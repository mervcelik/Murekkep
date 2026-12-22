import { useEffect, useState } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Breadcrumbs from '@mui/material/Breadcrumbs'
import Button from '@mui/material/Button'
import Card from '@mui/material/Card'
import CardContent from '@mui/material/CardContent'
import Chip from '@mui/material/Chip'
import Grid from '@mui/material/Grid'
import Link from '@mui/material/Link'
import Paper from '@mui/material/Paper'
import Skeleton from '@mui/material/Skeleton'
import Snackbar from '@mui/material/Snackbar'
import Stack from '@mui/material/Stack'
import Table from '@mui/material/Table'
import TableBody from '@mui/material/TableBody'
import TableCell from '@mui/material/TableCell'
import TableHead from '@mui/material/TableHead'
import TablePagination from '@mui/material/TablePagination'
import TableRow from '@mui/material/TableRow'
import Typography from '@mui/material/Typography'
import useMediaQuery from '@mui/material/useMediaQuery'
import { useTheme } from '@mui/material/styles'
import EditOutlined from '@mui/icons-material/EditOutlined'
import PersonAddAlt1Outlined from '@mui/icons-material/PersonAddAlt1Outlined'
import { Link as RouterLink, useParams } from 'react-router'
import { getErrorMessage } from '@/shared/api/errors'
import { ConfirmDialog } from '@/shared/components/ConfirmDialog'
import { formatDate, formatDateTime } from '@/shared/utils'
import {
  useCreateCompanyUserMutation,
  useGetCompanyQuery,
  useGetCompanyUsersQuery,
  useResetUserPasswordMutation,
  useSetCompanyActiveMutation,
  useSetUserActiveMutation,
  useUpdateCompanyMutation,
} from '../api'
import { CompanyFormDialog } from '../components/CompanyFormDialog'
import { StatusChip } from '@/shared/components/StatusChip'
import { CreateUserDialog, ResetUserPasswordDialog } from '../components/UserDialogs'
import type { AdminUser } from '../types'

const infoRows = [
  ['taxNumber', 'Vergi No / TCKN'],
  ['taxOffice', 'Vergi dairesi'],
  ['address', 'Adres'],
  ['city', 'İl'],
  ['district', 'İlçe'],
  ['phone', 'Telefon'],
  ['email', 'E-posta'],
] as const

/** Admin: şirket detayı (bilgiler, aktif/pasif) ve şirketin kullanıcıları. */
export default function CompanyDetailPage() {
  const { id = '' } = useParams()
  const theme = useTheme()
  const isDesktop = useMediaQuery(theme.breakpoints.up('md'))
  const [usersPage, setUsersPage] = useState(0)
  const { data: company, isLoading, error } = useGetCompanyQuery(id)
  const users = useGetCompanyUsersQuery({ companyId: id, page: usersPage + 1, pageSize: 20 })

  const [updateCompany, updateState] = useUpdateCompanyMutation()
  const [setCompanyActive, companyActiveState] = useSetCompanyActiveMutation()
  const [createUser, createUserState] = useCreateCompanyUserMutation()
  const [setUserActive, userActiveState] = useSetUserActiveMutation()
  const [resetPassword, resetState] = useResetUserPasswordMutation()

  const [editOpen, setEditOpen] = useState(false)
  const [confirmCompany, setConfirmCompany] = useState(false)
  const [createOpen, setCreateOpen] = useState(false)
  const [userToToggle, setUserToToggle] = useState<AdminUser | null>(null)
  const [userToReset, setUserToReset] = useState<AdminUser | null>(null)
  const [message, setMessage] = useState<string | null>(null)

  useEffect(() => {
    document.title = `${company?.title ?? 'Şirket'} — Mürekkep Yönetim`
  }, [company?.title])

  if (isLoading) return <Skeleton variant="rounded" height={320} />
  if (error || !company) {
    return (
      <Alert
        severity="error"
        action={
          <Button component={RouterLink} to="/admin">
            Listeye dön
          </Button>
        }
      >
        {getErrorMessage(error, 'Şirket bulunamadı.')}
      </Alert>
    )
  }

  const userActions = (u: AdminUser) => (
    <Stack
      direction="row"
      spacing={1}
      sx={{ justifyContent: { md: 'flex-end' }, flexWrap: 'wrap' }}
    >
      <Button size="small" onClick={() => setUserToReset(u)}>
        Şifre sıfırla
      </Button>
      <Button
        size="small"
        color={u.isActive ? 'error' : 'primary'}
        onClick={() => setUserToToggle(u)}
      >
        {u.isActive ? 'Pasifleştir' : 'Aktifleştir'}
      </Button>
    </Stack>
  )

  return (
    <>
      <Breadcrumbs sx={{ mb: 2 }}>
        <Link component={RouterLink} to="/admin" underline="hover" color="inherit">
          Şirketler
        </Link>
        <Typography color="text.primary">{company.title}</Typography>
      </Breadcrumbs>

      <Stack
        direction={{ xs: 'column', sm: 'row' }}
        spacing={2}
        sx={{ justifyContent: 'space-between', alignItems: { sm: 'center' }, mb: 3 }}
      >
        <Box>
          <Stack direction="row" spacing={1} sx={{ alignItems: 'center' }}>
            <Typography variant="h5" component="h1">
              {company.title}
            </Typography>
            <StatusChip active={company.isActive} />
          </Stack>
          <Typography color="text.secondary" variant="body2">
            {company.userCount} kullanıcı · Oluşturma: {formatDate(company.createdAt)}
          </Typography>
        </Box>
        <Stack direction="row" spacing={1}>
          <Button variant="outlined" startIcon={<EditOutlined />} onClick={() => setEditOpen(true)}>
            Düzenle
          </Button>
          <Button
            variant="outlined"
            color={company.isActive ? 'error' : 'primary'}
            onClick={() => setConfirmCompany(true)}
          >
            {company.isActive ? 'Pasifleştir' : 'Aktifleştir'}
          </Button>
        </Stack>
      </Stack>

      <Grid container spacing={3}>
        <Grid size={{ xs: 12, lg: 4 }}>
          <Paper variant="outlined" sx={{ p: 2 }}>
            <Typography variant="subtitle1" component="h2" gutterBottom>
              Şirket bilgileri
            </Typography>
            <Table size="small" aria-label="Şirket bilgileri">
              <TableBody>
                {infoRows.map(([key, label]) => (
                  <TableRow key={key}>
                    <TableCell
                      component="th"
                      scope="row"
                      sx={{ color: 'text.secondary', width: '45%', pl: 0 }}
                    >
                      {label}
                    </TableCell>
                    <TableCell sx={{ wordBreak: 'break-word', pr: 0 }}>
                      {company[key] || '—'}
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </Paper>
        </Grid>

        <Grid size={{ xs: 12, lg: 8 }}>
          <Paper variant="outlined" sx={{ p: 2 }}>
            <Stack
              direction="row"
              sx={{ justifyContent: 'space-between', alignItems: 'center', mb: 1 }}
            >
              <Typography variant="subtitle1" component="h2">
                Kullanıcılar
              </Typography>
              <Button
                variant="contained"
                size="small"
                startIcon={<PersonAddAlt1Outlined />}
                onClick={() => setCreateOpen(true)}
                disabled={!company.isActive}
              >
                Kullanıcı ekle
              </Button>
            </Stack>
            {!company.isActive && (
              <Alert severity="info" sx={{ mb: 1 }}>
                Şirket pasif: kullanıcıları giriş yapamaz ve yeni kullanıcı eklenemez.
              </Alert>
            )}
            {users.error && <Alert severity="error">{getErrorMessage(users.error)}</Alert>}
            {users.data?.items.length === 0 && (
              <Typography color="text.secondary" sx={{ py: 2 }}>
                Bu şirkette henüz kullanıcı yok.
              </Typography>
            )}
            {users.data && users.data.items.length > 0 && isDesktop && (
              <Table aria-label="Kullanıcılar">
                <TableHead>
                  <TableRow>
                    <TableCell>Ad soyad</TableCell>
                    <TableCell>E-posta</TableCell>
                    <TableCell>Son giriş</TableCell>
                    <TableCell>Durum</TableCell>
                    <TableCell align="right">İşlemler</TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {users.data.items.map((u) => (
                    <TableRow key={u.id}>
                      <TableCell>{u.fullName}</TableCell>
                      <TableCell>{u.email}</TableCell>
                      <TableCell>{u.lastLoginAt ? formatDateTime(u.lastLoginAt) : '—'}</TableCell>
                      <TableCell>
                        <Stack direction="row" spacing={0.5} sx={{ flexWrap: 'wrap' }}>
                          <StatusChip active={u.isActive} />
                          {u.mustChangePassword && (
                            <Chip
                              size="small"
                              variant="outlined"
                              color="warning"
                              label="Geçici şifre"
                            />
                          )}
                        </Stack>
                      </TableCell>
                      <TableCell align="right">{userActions(u)}</TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            )}
            {users.data && users.data.items.length > 0 && !isDesktop && (
              <Stack
                spacing={1}
                component="ul"
                aria-label="Kullanıcılar"
                style={{ listStyle: 'none', margin: 0, padding: 0 }}
              >
                {users.data.items.map((u) => (
                  <Card key={u.id} variant="outlined" component="li">
                    <CardContent>
                      <Stack direction="row" spacing={1} sx={{ justifyContent: 'space-between' }}>
                        <Typography sx={{ fontWeight: 500 }}>{u.fullName}</Typography>
                        <StatusChip active={u.isActive} />
                      </Stack>
                      <Typography
                        variant="body2"
                        color="text.secondary"
                        sx={{ wordBreak: 'break-all' }}
                      >
                        {u.email}
                      </Typography>
                      {u.mustChangePassword && (
                        <Chip
                          size="small"
                          variant="outlined"
                          color="warning"
                          label="Geçici şifre"
                          sx={{ mt: 1 }}
                        />
                      )}
                      <Box sx={{ mt: 1 }}>{userActions(u)}</Box>
                    </CardContent>
                  </Card>
                ))}
              </Stack>
            )}
            {users.data && users.data.totalCount > 20 && (
              <TablePagination
                component="div"
                count={users.data.totalCount}
                page={usersPage}
                rowsPerPage={20}
                rowsPerPageOptions={[20]}
                onPageChange={(_, p) => setUsersPage(p)}
                labelDisplayedRows={({ from, to, count }) => `${from}–${to} / ${count}`}
              />
            )}
          </Paper>
        </Grid>
      </Grid>

      <CompanyFormDialog
        open={editOpen}
        title="Şirketi düzenle"
        initial={company}
        submitLabel="Kaydet"
        busy={updateState.isLoading}
        error={updateState.error}
        onClose={() => {
          setEditOpen(false)
          updateState.reset()
        }}
        onSubmit={async (info) => {
          const result = await updateCompany({ id, ...info })
          if ('data' in result) {
            setEditOpen(false)
            setMessage('Şirket bilgileri kaydedildi.')
          }
        }}
      />

      <ConfirmDialog
        open={confirmCompany}
        title={company.isActive ? 'Şirketi pasifleştir' : 'Şirketi aktifleştir'}
        message={
          company.isActive
            ? `${company.title} pasifleştirilirse kullanıcıları giriş yapamaz ve açık oturumları hemen kapanır.`
            : `${company.title} aktifleştirilirse kullanıcıları yeniden giriş yapabilir.`
        }
        confirmLabel={company.isActive ? 'Pasifleştir' : 'Aktifleştir'}
        color={company.isActive ? 'error' : 'primary'}
        busy={companyActiveState.isLoading}
        onClose={() => setConfirmCompany(false)}
        onConfirm={async () => {
          await setCompanyActive({ id, active: !company.isActive })
          setConfirmCompany(false)
        }}
      />

      <CreateUserDialog
        open={createOpen}
        busy={createUserState.isLoading}
        error={createUserState.error}
        onClose={() => {
          setCreateOpen(false)
          createUserState.reset()
        }}
        onSubmit={async (values) => {
          const result = await createUser({ companyId: id, ...values })
          if ('data' in result) {
            setCreateOpen(false)
            setMessage('Kullanıcı eklendi. Geçici şifreyi kullanıcıya iletin.')
          }
        }}
      />

      <ConfirmDialog
        open={!!userToToggle}
        title={userToToggle?.isActive ? 'Kullanıcıyı pasifleştir' : 'Kullanıcıyı aktifleştir'}
        message={
          userToToggle?.isActive
            ? `${userToToggle.fullName} pasifleştirilirse açık oturumları hemen kapanır ve giriş yapamaz.`
            : `${userToToggle?.fullName ?? ''} yeniden giriş yapabilecek.`
        }
        confirmLabel={userToToggle?.isActive ? 'Pasifleştir' : 'Aktifleştir'}
        color={userToToggle?.isActive ? 'error' : 'primary'}
        busy={userActiveState.isLoading}
        onClose={() => setUserToToggle(null)}
        onConfirm={async () => {
          if (userToToggle)
            await setUserActive({
              id: userToToggle.id,
              companyId: id,
              active: !userToToggle.isActive,
            })
          setUserToToggle(null)
        }}
      />

      <ResetUserPasswordDialog
        open={!!userToReset}
        userName={userToReset?.fullName ?? ''}
        busy={resetState.isLoading}
        error={resetState.error}
        onClose={() => {
          setUserToReset(null)
          resetState.reset()
        }}
        onSubmit={async (temporaryPassword) => {
          if (!userToReset) return
          const result = await resetPassword({
            id: userToReset.id,
            companyId: id,
            temporaryPassword,
          })
          if ('data' in result) {
            setUserToReset(null)
            setMessage('Şifre sıfırlandı. Yeni geçici şifreyi kullanıcıya iletin.')
          }
        }}
      />

      <Snackbar
        open={!!message}
        autoHideDuration={4000}
        onClose={() => setMessage(null)}
        message={message}
      />
    </>
  )
}
