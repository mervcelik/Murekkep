import Skeleton from '@mui/material/Skeleton'
import Typography from '@mui/material/Typography'
import { useGetCariBalanceQuery } from '../api'
import { BALANCE_SIDE_LABELS, balanceSide, formatBalance } from '../balance'

/** Carinin güncel bakiyesi: "Bakiye: 300,00 ₺ (B) · Cari borçlu". */
export function CariBalanceSummary({ cariId }: { cariId: string }) {
  const { data, isLoading } = useGetCariBalanceQuery({ cariId })
  if (isLoading) return <Skeleton width={180} />
  if (!data) return null
  const side = balanceSide(data.balance)
  return (
    <Typography component="span" variant="body2" aria-label="Cari bakiyesi">
      Bakiye:{' '}
      <Typography component="strong" variant="body2" sx={{ fontWeight: 700, whiteSpace: 'nowrap' }}>
        {formatBalance(data.balance)}
      </Typography>
      {side && (
        <Typography component="span" variant="body2" color="text.secondary">
          {' '}
          · {BALANCE_SIDE_LABELS[side]}
        </Typography>
      )}
    </Typography>
  )
}
