import MenuItem from '@mui/material/MenuItem'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import ToggleButton from '@mui/material/ToggleButton'
import ToggleButtonGroup from '@mui/material/ToggleButtonGroup'
import { useNavigate } from 'react-router'
import { cariPath } from '@/features/cariler'
import { faturaPath } from '@/features/faturalar'
import { TRANSACTION_TYPE_LABELS } from '@/features/hareketler'
import { formatDate, formatMoney, todayIstanbul } from '@/shared/utils'
import { useGetDueReportQuery } from '../api'
import { CariFilter } from '../components/CariFilter'
import { DueDaysChip } from '../components/DueDaysChip'
import { DateRange } from '../components/DateRange'
import { ExcelButton } from '../components/ExcelButton'
import { ReportShell } from '../components/ReportShell'
import { ReportTable, type ReportColumn } from '../components/ReportTable'
import { SummaryCards } from '../components/SummaryCards'
import { useFilters } from '../components/useFilters'
import { usePaging } from '../components/usePaging'
import { readDueReport } from '../filters'
import type { DueKind, DueReportRow, DueSide } from '../types'

const typeLabel = (type: string) =>
  TRANSACTION_TYPE_LABELS[type as keyof typeof TRANSACTION_TYPE_LABELS] ?? type

const columns: ReportColumn<DueReportRow>[] = [
  { key: 'due', header: 'Vade', render: (r) => formatDate(r.dueDate), hideOnCard: true },
  { key: 'days', header: 'Durum', render: (r) => <DueDaysChip days={r.daysLeft} /> },
  { key: 'type', header: 'Tür', render: (r) => typeLabel(r.type) },
  { key: 'doc', header: 'Belge no', render: (r) => r.documentNo ?? '—' },
  { key: 'cari', header: 'Cari', render: (r) => r.cariTitle, hideOnCard: true },
  {
    key: 'side',
    header: 'Alacak/Borç',
    render: (r) => (r.side === 'Receivable' ? 'Alacak' : 'Borç'),
  },
  { key: 'amount', header: 'Tutar', align: 'right', render: (r) => formatMoney(r.amount) },
]

const sideParam: Record<DueSide, string | undefined> = {
  All: undefined,
  Receivable: 'alacak',
  Payable: 'borc',
}
const kindParam: Record<DueKind, string | undefined> = {
  All: undefined,
  Invoice: 'fatura',
  Cheque: 'cek',
  Note: 'senet',
}

/**
 * Vade Raporu: vadesi aralıkta olan fatura, çek ve senetler. Ödeme eşleştirmesi tutulmadığından "ödendi" bilgisi
 * yoktur; rapor vade takvimidir.
 */
export default function DueReportPage() {
  const navigate = useNavigate()
  const { params, update } = useFilters()
  const filters = readDueReport(params, todayIstanbul())
  const { api, paging } = usePaging()
  const { data, isFetching, error } = useGetDueReportQuery({ ...filters, ...api })
  const s = data?.summary

  return (
    <ReportShell
      title="Vade raporu"
      subtitle={`Vadesi ${formatDate(filters.from)} – ${formatDate(filters.to)} arasında olan fatura, çek ve senetler. Ödeme eşleştirmesi tutulmaz.`}
      error={error}
      actions={
        <ExcelButton
          request={{
            url: '/reports/due',
            params: filters,
            fallbackName: `Vade-Raporu-${filters.from}_${filters.to}.xlsx`,
          }}
        />
      }
    >
      <Stack
        direction={{ xs: 'column', md: 'row' }}
        spacing={2}
        sx={{ mb: 2, alignItems: { md: 'center' } }}
      >
        <DateRange
          from={filters.from}
          to={filters.to}
          onChange={({ from, to }) => update({ bas: from, bit: to })}
        />
        <ToggleButtonGroup
          exclusive
          size="small"
          value={filters.side}
          onChange={(_, v: DueSide | null) => v && update({ kapsam: sideParam[v] })}
          aria-label="Kapsam"
        >
          <ToggleButton value="All">Tümü</ToggleButton>
          <ToggleButton value="Receivable">Alacaklar</ToggleButton>
          <ToggleButton value="Payable">Borçlar</ToggleButton>
        </ToggleButtonGroup>
        <TextField
          select
          label="Belge"
          size="small"
          value={filters.kind}
          onChange={(e) => update({ belge: kindParam[e.target.value as DueKind] })}
          sx={{ minWidth: 130 }}
        >
          <MenuItem value="All">Tümü</MenuItem>
          <MenuItem value="Invoice">Fatura</MenuItem>
          <MenuItem value="Cheque">Çek</MenuItem>
          <MenuItem value="Note">Senet</MenuItem>
        </TextField>
        <CariFilter cariId={filters.cariId} onChange={(id) => update({ cari: id })} />
      </Stack>

      {s && (
        <SummaryCards
          label="Özet"
          items={[
            {
              label: 'Alacaklar',
              value: formatMoney(s.receivableTotal),
              hint: 'Satış faturası, alınan çek/senet',
            },
            {
              label: 'Borçlar',
              value: formatMoney(s.payableTotal),
              hint: 'Alış faturası, verilen çek/senet',
            },
            {
              label: 'Vadesi geçmiş',
              value: formatMoney(s.overdueTotal),
              hint: `${s.overdueCount} kayıt`,
              tone: s.overdueCount > 0 ? 'error' : 'default',
            },
            { label: 'Kayıt sayısı', value: s.count },
          ]}
        />
      )}

      <ReportTable
        label="Vade raporu"
        columns={columns}
        rows={data?.items}
        getKey={(r) => r.transactionId}
        loading={isFetching}
        empty="Bu aralıkta vadesi gelen kayıt yok."
        cardTitle={(r) => r.cariTitle}
        cardSubtitle={(r) => `Vade ${formatDate(r.dueDate)}`}
        onRowClick={(r) =>
          void navigate(r.sourceType === 'Invoice' ? faturaPath(r.sourceId) : cariPath(r.cariId))
        }
        paging={data && paging(data.totalCount)}
      />
    </ReportShell>
  )
}
