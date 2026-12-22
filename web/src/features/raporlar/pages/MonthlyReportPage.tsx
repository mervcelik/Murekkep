import MenuItem from '@mui/material/MenuItem'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import { formatMoney, todayIstanbul } from '@/shared/utils'
import { useGetMonthlyReportQuery } from '../api'
import { ExcelButton } from '../components/ExcelButton'
import { ReportShell } from '../components/ReportShell'
import { ReportTable, type ReportColumn } from '../components/ReportTable'
import { SummaryCards } from '../components/SummaryCards'
import { useFilters } from '../components/useFilters'
import { readYear } from '../filters'
import { MONTHS, reportYears } from '../format'
import type { MonthlyReport } from '../types'

type MonthRow = MonthlyReport['months'][number]

const columns: ReportColumn<MonthRow>[] = [
  { key: 'month', header: 'Ay', render: (r) => MONTHS[r.month - 1], hideOnCard: true },
  {
    key: 'sNet',
    header: 'Satış KDV hariç',
    align: 'right',
    render: (r) => formatMoney(r.sales.net),
  },
  { key: 'sVat', header: 'Satış KDV', align: 'right', render: (r) => formatMoney(r.sales.vat) },
  {
    key: 'sGross',
    header: 'Satış KDV dahil',
    align: 'right',
    render: (r) => formatMoney(r.sales.gross),
  },
  {
    key: 'pNet',
    header: 'Alış KDV hariç',
    align: 'right',
    render: (r) => formatMoney(r.purchases.net),
  },
  { key: 'pVat', header: 'Alış KDV', align: 'right', render: (r) => formatMoney(r.purchases.vat) },
  {
    key: 'pGross',
    header: 'Alış KDV dahil',
    align: 'right',
    render: (r) => formatMoney(r.purchases.gross),
  },
]

/** Aylık Alış/Satış Özeti: 12 ay, KDV hariç/KDV/KDV dahil, iadeler düşülmüş. */
export default function MonthlyReportPage() {
  const today = todayIstanbul()
  const { params, update } = useFilters()
  const year = readYear(params, today)
  const { data, isFetching, error } = useGetMonthlyReportQuery(year)

  return (
    <ReportShell
      title="Aylık alış/satış özeti"
      subtitle={`${year} yılı, iade faturaları düşülmüş.`}
      error={error}
      actions={
        <ExcelButton
          request={{
            url: '/reports/monthly',
            params: { year },
            fallbackName: `Aylik-Alis-Satis-Ozeti-${year}.xlsx`,
          }}
        />
      }
    >
      <Stack direction="row" spacing={2} sx={{ mb: 2 }}>
        <TextField
          select
          label="Yıl"
          size="small"
          value={year}
          onChange={(e) => update({ yil: e.target.value })}
          sx={{ minWidth: 120 }}
        >
          {reportYears(Number(today.slice(0, 4))).map((y) => (
            <MenuItem key={y} value={y}>
              {y}
            </MenuItem>
          ))}
        </TextField>
      </Stack>

      {data && (
        <SummaryCards
          label="Yıl toplamı"
          items={[
            { label: 'Satış KDV hariç', value: formatMoney(data.salesTotal.net) },
            {
              label: 'Satış KDV dahil',
              value: formatMoney(data.salesTotal.gross),
              hint: `KDV ${formatMoney(data.salesTotal.vat)}`,
            },
            { label: 'Alış KDV hariç', value: formatMoney(data.purchasesTotal.net) },
            {
              label: 'Alış KDV dahil',
              value: formatMoney(data.purchasesTotal.gross),
              hint: `KDV ${formatMoney(data.purchasesTotal.vat)}`,
            },
          ]}
        />
      )}

      <ReportTable
        label="Aylık özet"
        columns={columns}
        rows={data?.months}
        getKey={(r) => String(r.month)}
        loading={isFetching}
        empty="Veri yok."
        totals={
          data && {
            sNet: formatMoney(data.salesTotal.net),
            sVat: formatMoney(data.salesTotal.vat),
            sGross: formatMoney(data.salesTotal.gross),
            pNet: formatMoney(data.purchasesTotal.net),
            pVat: formatMoney(data.purchasesTotal.vat),
            pGross: formatMoney(data.purchasesTotal.gross),
          }
        }
        cardTitle={(r) => MONTHS[r.month - 1]}
      />
    </ReportShell>
  )
}
