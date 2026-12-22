import Button from '@mui/material/Button'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogTitle from '@mui/material/DialogTitle'
import Table from '@mui/material/Table'
import TableBody from '@mui/material/TableBody'
import TableCell from '@mui/material/TableCell'
import TableHead from '@mui/material/TableHead'
import TableRow from '@mui/material/TableRow'
import Typography from '@mui/material/Typography'
import { formatCarryOver } from '../constants'
import type { ManualCarryOverConflict } from '../types'

interface ManualConflictsDialogProps {
  conflicts: ManualCarryOverConflict[]
  busy?: boolean
  onKeep: () => void
  onOverwrite: () => void
}

/** Elle girilen devir hesaplanandan farklı: kullanıcı onayı olmadan ezilmez (01-PROJE-TANIMI.md §7). */
export function ManualConflictsDialog({
  conflicts,
  busy,
  onKeep,
  onOverwrite,
}: ManualConflictsDialogProps) {
  return (
    <Dialog
      open={conflicts.length > 0}
      onClose={busy ? undefined : onKeep}
      maxWidth="sm"
      fullWidth
      aria-labelledby="cakisma-title"
    >
      <DialogTitle id="cakisma-title">Elle girilen devirler farklı çıktı</DialogTitle>
      <DialogContent>
        <Typography variant="body2" sx={{ mb: 2 }}>
          Bu carilere elle devir girilmişti; sonradan önceki yıla kayıt girildiği için hesaplanan
          tutar farklı. Hesaplananla değiştirirseniz elle girilen devir ve hareketi silinir.
        </Typography>
        <Table size="small" aria-label="Farklı çıkan elle devirler">
          <TableHead>
            <TableRow>
              <TableCell>Cari</TableCell>
              <TableCell>Yıl</TableCell>
              <TableCell align="right">Elle girilen</TableCell>
              <TableCell align="right">Hesaplanan</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {conflicts.map((c) => (
              <TableRow key={c.carryOverId}>
                <TableCell>{c.cariTitle}</TableCell>
                <TableCell>{c.year}</TableCell>
                <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                  {formatCarryOver(c.manualAmount, c.manualDebitCredit)}
                </TableCell>
                <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                  {formatCarryOver(c.calculatedAmount, c.calculatedDebitCredit)}
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </DialogContent>
      <DialogActions>
        <Button onClick={onKeep} disabled={busy}>
          Elle girilenleri koru
        </Button>
        <Button variant="contained" color="warning" onClick={onOverwrite} disabled={busy}>
          Hesaplananla değiştir
        </Button>
      </DialogActions>
    </Dialog>
  )
}
