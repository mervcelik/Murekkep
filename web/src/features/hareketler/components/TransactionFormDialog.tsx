import { useState } from 'react'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Dialog from '@mui/material/Dialog'
import DialogContent from '@mui/material/DialogContent'
import DialogTitle from '@mui/material/DialogTitle'
import Skeleton from '@mui/material/Skeleton'
import useMediaQuery from '@mui/material/useMediaQuery'
import { useTheme } from '@mui/material/styles'
import DeleteOutlined from '@mui/icons-material/DeleteOutlined'
import type { CariOption } from '@/features/cariler'
import { getErrorMessage } from '@/shared/api/errors'
import { ConfirmDialog } from '@/shared/components/ConfirmDialog'
import {
  useCreateCariTransactionMutation,
  useDeleteCariTransactionMutation,
  useGetCariTransactionQuery,
  useUpdateCariTransactionMutation,
} from '../api'
import { TRANSACTION_TYPE_LABELS } from '../constants'
import { emptyTransaction, toFormValues } from '../schema'
import type { ManualTransactionType } from '../types'
import { TransactionForm } from './TransactionForm'

export type TransactionDialogState =
  | { mode: 'create'; type: ManualTransactionType; cari?: CariOption | null }
  | { mode: 'edit'; id: string; cari?: CariOption | null }

interface TransactionFormDialogProps {
  state: TransactionDialogState | null
  onClose: () => void
  /** Kayıt/silme sonrası gösterilecek bilgi mesajı için. */
  onDone?: (message: string) => void
}

const CREATE_TITLES: Partial<Record<ManualTransactionType, string>> = {
  Collection: 'Tahsilat al',
  Payment: 'Ödeme yap',
}

/** Hareket ekle/düzenle penceresi; küçük ekranda tam ekran. Düzenlemede silme de buradan yapılır. */
export function TransactionFormDialog({ state, onClose, onDone }: TransactionFormDialogProps) {
  const theme = useTheme()
  const fullScreen = useMediaQuery(theme.breakpoints.down('sm'))
  const [create, createState] = useCreateCariTransactionMutation()
  const [update, updateState] = useUpdateCariTransactionMutation()
  const [remove, removeState] = useDeleteCariTransactionMutation()
  const [confirmDelete, setConfirmDelete] = useState(false)
  const editId = state?.mode === 'edit' ? state.id : null
  const {
    data: existing,
    isFetching,
    error: loadError,
  } = useGetCariTransactionQuery(editId ?? '', {
    skip: !editId,
    refetchOnMountOrArgChange: true,
  })

  const busy = createState.isLoading || updateState.isLoading || removeState.isLoading
  const close = () => {
    createState.reset()
    updateState.reset()
    removeState.reset()
    setConfirmDelete(false)
    onClose()
  }

  const title =
    state?.mode === 'create'
      ? (CREATE_TITLES[state.type] ?? 'Hareket ekle')
      : existing
        ? `${TRANSACTION_TYPE_LABELS[existing.type]} — düzenle`
        : 'Hareketi düzenle'

  const fixedCari = state?.cari ?? null
  const ready = state?.mode === 'create' || (existing && !isFetching && existing.id === editId)

  return (
    <>
      <Dialog
        open={state !== null}
        onClose={busy ? undefined : close}
        fullWidth
        maxWidth="sm"
        fullScreen={fullScreen}
        aria-labelledby="hareket-dialog-title"
      >
        <DialogTitle id="hareket-dialog-title">{title}</DialogTitle>
        <DialogContent>
          {loadError && <Alert severity="error">{getErrorMessage(loadError)}</Alert>}
          {state && !ready && !loadError && <Skeleton variant="rounded" height={320} />}
          {state && ready && (
            <TransactionForm
              key={state.mode === 'edit' ? state.id : `new-${state.type}`}
              defaultValues={
                state.mode === 'edit' && existing
                  ? toFormValues(existing)
                  : emptyTransaction(
                      state.mode === 'create' ? state.type : 'Collection',
                      fixedCari?.id ?? '',
                    )
              }
              fixedCari={fixedCari}
              initialCari={existing ? { id: existing.cariId, title: existing.cariTitle } : null}
              submitLabel="Kaydet"
              busy={busy}
              error={createState.error ?? updateState.error ?? removeState.error}
              onCancel={close}
              extraActions={
                state.mode === 'edit' && (
                  <Button
                    color="error"
                    startIcon={<DeleteOutlined />}
                    onClick={() => setConfirmDelete(true)}
                    disabled={busy}
                  >
                    Sil
                  </Button>
                )
              }
              onSubmit={async (input) => {
                const result =
                  state.mode === 'edit'
                    ? await update({ id: state.id, body: input })
                    : await create(input)
                if (!('error' in result)) {
                  onDone?.(state.mode === 'edit' ? 'Hareket güncellendi.' : 'Hareket kaydedildi.')
                  close()
                }
              }}
            />
          )}
        </DialogContent>
      </Dialog>
      <ConfirmDialog
        open={confirmDelete}
        title="Hareket silinsin mi?"
        message="Hareket cari bakiyeden çıkarılır."
        confirmLabel="Sil"
        color="error"
        busy={removeState.isLoading}
        onClose={() => setConfirmDelete(false)}
        onConfirm={async () => {
          if (!editId) return
          const result = await remove(editId)
          setConfirmDelete(false)
          if (!('error' in result)) {
            onDone?.('Hareket silindi.')
            close()
          }
        }}
      />
    </>
  )
}
