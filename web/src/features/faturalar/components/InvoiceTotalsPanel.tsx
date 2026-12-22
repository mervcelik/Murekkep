import Box from '@mui/material/Box'
import Divider from '@mui/material/Divider'
import Typography from '@mui/material/Typography'
import { formatMoney } from '@/shared/utils'

export interface TotalsView {
  grossTotal: number
  discountTotal: number
  netTotal: number
  vatTotal: number
  grandTotal: number
  withholdingAmount: number
  payableTotal: number
  vatBreakdown: { vatRate: number; netAmount: number; vatAmount: number }[]
}

interface InvoiceTotalsPanelProps {
  totals: TotalsView
  withholdingTenths: number | null
}

function Row({ label, value, strong }: { label: string; value: number; strong?: boolean }) {
  return (
    <Box sx={{ display: 'flex', justifyContent: 'space-between', gap: 2, py: 0.5 }}>
      <Typography
        variant="body2"
        color={strong ? 'text.primary' : 'text.secondary'}
        sx={{ fontWeight: strong ? 600 : 400 }}
      >
        {label}
      </Typography>
      <Typography
        variant={strong ? 'subtitle1' : 'body2'}
        sx={{ fontWeight: strong ? 700 : 400, whiteSpace: 'nowrap' }}
        aria-label={label}
      >
        {formatMoney(value)}
      </Typography>
    </Box>
  )
}

/** Fatura toplamları ve KDV dökümü (oran bazında matrah ve KDV). */
export function InvoiceTotalsPanel({ totals, withholdingTenths }: InvoiceTotalsPanelProps) {
  return (
    <Box data-testid="invoice-totals">
      <Row label="Mal / hizmet toplamı" value={totals.grossTotal} />
      {totals.discountTotal !== 0 && <Row label="Toplam iskonto" value={-totals.discountTotal} />}
      <Row label="KDV matrahı" value={totals.netTotal} />
      {totals.vatBreakdown.map((v) => (
        <Row
          key={v.vatRate}
          label={`KDV %${v.vatRate} (matrah ${formatMoney(v.netAmount)})`}
          value={v.vatAmount}
        />
      ))}
      <Row label="Toplam KDV" value={totals.vatTotal} />
      <Divider sx={{ my: 1 }} />
      <Row label="Genel toplam" value={totals.grandTotal} strong={!withholdingTenths} />
      {withholdingTenths ? (
        <>
          <Row label={`Tevkifat (${withholdingTenths}/10)`} value={-totals.withholdingAmount} />
          <Row label="Ödenecek tutar" value={totals.payableTotal} strong />
        </>
      ) : null}
    </Box>
  )
}
