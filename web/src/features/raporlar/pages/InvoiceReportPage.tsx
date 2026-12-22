import Chip from '@mui/material/Chip'
import MenuItem from '@mui/material/MenuItem'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import ToggleButton from '@mui/material/ToggleButton'
import ToggleButtonGroup from '@mui/material/ToggleButtonGroup'
import { useNavigate } from 'react-router'
import { faturaPath, type InvoiceDirection } from '@/features/faturalar'
import { formatDate, formatMoney, todayIstanbul } from '@/shared/utils'
import { useGetInvoiceReportQuery } from '../api'
import { CariFilter } from '../components/CariFilter'
import { DateRange } from '../components/DateRange'
import { ExcelButton } from '../components/ExcelButton'
import { ReportShell } from '../components/ReportShell'
import { ReportTable, type ReportColumn } from '../components/ReportTable'
import { SummaryCards } from '../components/SummaryCards'
import { useFilters } from '../components/useFilters'
import { usePaging } from '../components/usePaging'
import { readInvoiceReport } from '../filters'
import type { InvoiceReportRow } from '../types'

const money = (v: number) => formatMoney(v)

const columns: ReportColumn<InvoiceReportRow>[] = [
  { key: 'date', header: 'Tarih', render: (r) => formatDate(r.invoiceDate), hideOnCard: true },
  { key: 'no', header: 'Fatura no', render: (r) => r.invoiceNo, hideOnCard: true },
  {
    key: 'kind',
    header: 'Tür',
    hideOnCard: true,
    render: (r) =>
      r.kind === 'Return' ? <Chip label="İade" size="small" color="warning" /> : 'Normal',
  },
  { key: 'cari', header: 'Cari', render: (r) => r.cariTitle, hideOnCard: true },
  { key: 'due', header: 'Vade', render: (r) => (r.dueDate ? formatDate(r.dueDate) : '—') },
  { key: 'net', header: 'KDV hariç', align: 'right', render: (r) => money(r.netTotal) },
  { key: 'vat', header: 'KDV', align: 'right', render: (r) => money(r.vatTotal) },
  { key: 'gross', header: 'KDV dahil', align: 'right', render: (r) => money(r.grandTotal) },
  {
    key: 'withholding',
    header: 'Tevkifat',
    align: 'right',
    render: (r) => money(r.withholdingAmount),
  },
  { key: 'payable', header: 'Cari tutarı', align: 'right', render: (r) => money(r.payableTotal) },
]

/** Fatura Listesi: yön, tarih aralığı, tür ve cari; iade tutarları eksi, toplamlar iadeler düşülmüş. */
export default function InvoiceReportPage() {
  const navigate = useNavigate()
  const { params, update } = useFilters()
  const filters = readInvoiceReport(params, todayIstanbul())
  const { api, paging } = usePaging()
  const { data, isFetching, error } = useGetInvoiceReportQuery({ ...filters, ...api })
  const s = data?.summary
  const directionLabel = filters.direction === 'Sales' ? 'Satış' : 'Alış'

  return (
    <ReportShell
      title="Fatura listesi"
      subtitle={`${directionLabel} faturaları, ${formatDate(filters.from)} – ${formatDate(filters.to)}. İade faturaları eksi yazılır.`}
      error={error}
      actions={
        <ExcelButton
          request={{
            url: '/reports/invoices',
            params: filters,
            fallbackName: `Fatura-Listesi-${filters.from}_${filters.to}.xlsx`,
          }}
        />
      }
    >
      <Stack
        direction={{ xs: 'column', md: 'row' }}
        spacing={2}
        sx={{ mb: 2, alignItems: { md: 'center' } }}
      >
        <ToggleButtonGroup
          exclusive
          size="small"
          value={filters.direction}
          onChange={(_, v: InvoiceDirection | null) =>
            v && update({ yon: v === 'Purchase' ? 'alis' : 'satis' })
          }
          aria-label="Fatura yönü"
        >
          <ToggleButton value="Sales">Satış</ToggleButton>
          <ToggleButton value="Purchase">Alış</ToggleButton>
        </ToggleButtonGroup>
        <DateRange
          from={filters.from}
          to={filters.to}
          onChange={({ from, to }) => update({ bas: from, bit: to })}
        />
        <TextField
          select
          label="Tür"
          size="small"
          value={filters.kind ?? 'all'}
          onChange={(e) =>
            update({
              tur:
                e.target.value === 'all'
                  ? undefined
                  : e.target.value === 'Return'
                    ? 'iade'
                    : 'normal',
            })
          }
          sx={{ minWidth: 130 }}
        >
          <MenuItem value="all">Tümü</MenuItem>
          <MenuItem value="Normal">Normal</MenuItem>
          <MenuItem value="Return">İade</MenuItem>
        </TextField>
        <CariFilter cariId={filters.cariId} onChange={(id) => update({ cari: id })} />
      </Stack>

      {s && (
        <SummaryCards
          label="Özet"
          items={[
            {
              label: 'Fatura sayısı',
              value: s.count,
              hint: s.returnCount > 0 ? `${s.returnCount} iade dahil` : undefined,
            },
            { label: 'KDV hariç', value: money(s.netTotal) },
            { label: 'KDV', value: money(s.vatTotal) },
            {
              label: 'KDV dahil',
              value: money(s.grandTotal),
              hint: s.withholdingTotal
                ? `Tevkifat ${money(s.withholdingTotal)} · Cari ${money(s.payableTotal)}`
                : undefined,
            },
          ]}
        />
      )}

      <ReportTable
        label="Fatura listesi"
        columns={columns}
        rows={data?.items}
        getKey={(r) => r.id}
        loading={isFetching}
        empty="Bu filtrelerle fatura yok."
        totals={
          s && {
            net: money(s.netTotal),
            vat: money(s.vatTotal),
            gross: money(s.grandTotal),
            withholding: money(s.withholdingTotal),
            payable: money(s.payableTotal),
          }
        }
        cardTitle={(r) => r.cariTitle}
        cardSubtitle={(r) =>
          `${r.invoiceNo} · ${formatDate(r.invoiceDate)}${r.kind === 'Return' ? ' · İade' : ''}`
        }
        onRowClick={(r) => void navigate(faturaPath(r.id))}
        paging={data && paging(data.totalCount)}
      />
    </ReportShell>
  )
}
