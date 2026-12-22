import Chip from '@mui/material/Chip'
import FormControlLabel from '@mui/material/FormControlLabel'
import InputAdornment from '@mui/material/InputAdornment'
import Stack from '@mui/material/Stack'
import Switch from '@mui/material/Switch'
import TextField from '@mui/material/TextField'
import ToggleButton from '@mui/material/ToggleButton'
import ToggleButtonGroup from '@mui/material/ToggleButtonGroup'
import SearchOutlined from '@mui/icons-material/SearchOutlined'
import { useNavigate } from 'react-router'
import { formatBalance } from '@/features/hareketler'
import { useDebounce } from '@/shared/hooks/useDebounce'
import { formatDate, formatMoney, todayIstanbul } from '@/shared/utils'
import { useGetCariBalanceReportQuery } from '../api'
import { ExcelButton } from '../components/ExcelButton'
import { ReportShell } from '../components/ReportShell'
import { ReportTable, type ReportColumn } from '../components/ReportTable'
import { SummaryCards } from '../components/SummaryCards'
import { useFilters } from '../components/useFilters'
import { usePaging } from '../components/usePaging'
import { readCariBalance, statementLink } from '../filters'
import type { BalanceSide, CariBalanceRow } from '../types'

const columns: ReportColumn<CariBalanceRow>[] = [
  {
    key: 'title',
    header: 'Ünvan',
    hideOnCard: true,
    render: (r) => (
      <>
        {r.title}
        {!r.isActive && <Chip label="Pasif" size="small" sx={{ ml: 1 }} />}
      </>
    ),
  },
  { key: 'taxNumber', header: 'Vergi No / TCKN', render: (r) => r.taxNumber, hideOnCard: true },
  { key: 'debit', header: 'Borç', align: 'right', render: (r) => formatMoney(r.totalDebit) },
  { key: 'credit', header: 'Alacak', align: 'right', render: (r) => formatMoney(r.totalCredit) },
  { key: 'balance', header: 'Bakiye', align: 'right', render: (r) => formatBalance(r.balance) },
]

const sideValues: Record<BalanceSide, string | undefined> = {
  All: undefined,
  Debit: 'borclu',
  Credit: 'alacakli',
}

/** Cari Bakiye Listesi: tarih itibarıyla borçlu (B) ve alacaklı (A) cariler. */
export default function CariBalanceReportPage() {
  const navigate = useNavigate()
  const { params, update } = useFilters()
  const filters = readCariBalance(params)
  const search = useDebounce(filters.search?.trim() ?? '', 300)
  const { api, paging } = usePaging()
  const query = { ...filters, search: search || undefined }
  const { data, isFetching, error } = useGetCariBalanceReportQuery({ ...query, ...api })
  const s = data?.summary

  return (
    <ReportShell
      title="Cari bakiye listesi"
      subtitle={
        filters.asOf
          ? `${formatDate(filters.asOf)} tarihi itibarıyla. B: cari bize borçlu, A: cari bizden alacaklı.`
          : 'Tüm hareketlere göre güncel bakiyeler. B: cari bize borçlu, A: cari bizden alacaklı.'
      }
      error={error}
      actions={
        <ExcelButton
          request={{
            url: '/reports/cari-balances',
            params: query,
            fallbackName: `Cari-Bakiye-Listesi-${filters.asOf ?? todayIstanbul()}.xlsx`,
          }}
        />
      }
    >
      <Stack
        direction={{ xs: 'column', md: 'row' }}
        spacing={2}
        sx={{ mb: 2, alignItems: { md: 'center' }, flexWrap: 'wrap' }}
      >
        <ToggleButtonGroup
          exclusive
          size="small"
          value={filters.side}
          onChange={(_, v: BalanceSide | null) => v && update({ bakiye: sideValues[v] })}
          aria-label="Bakiye yönü"
        >
          <ToggleButton value="All">Tümü</ToggleButton>
          <ToggleButton value="Debit">Borçlu (B)</ToggleButton>
          <ToggleButton value="Credit">Alacaklı (A)</ToggleButton>
        </ToggleButtonGroup>
        <TextField
          label="Tarih itibarıyla"
          type="date"
          size="small"
          value={filters.asOf ?? ''}
          onChange={(e) => update({ tarih: e.target.value })}
          slotProps={{ inputLabel: { shrink: true } }}
          helperText={filters.asOf ? undefined : 'Boşsa tüm hareketler'}
        />
        <TextField
          label="Ünvan veya vergi no"
          size="small"
          value={filters.search ?? ''}
          onChange={(e) => update({ ara: e.target.value })}
          slotProps={{
            input: {
              startAdornment: (
                <InputAdornment position="start">
                  <SearchOutlined />
                </InputAdornment>
              ),
            },
          }}
        />
        <FormControlLabel
          control={
            <Switch
              checked={filters.includeZero}
              disabled={filters.side !== 'All'}
              onChange={(e) => update({ sifir: e.target.checked ? '1' : undefined })}
            />
          }
          label="Sıfır bakiyeler"
        />
      </Stack>

      {s && (
        <SummaryCards
          label="Özet"
          items={[
            {
              label: 'Toplam alacak',
              value: formatMoney(s.totalReceivable),
              hint: 'Borçlu carilerin bakiyesi',
            },
            {
              label: 'Toplam borç',
              value: formatMoney(s.totalPayable),
              hint: 'Alacaklı carilerin bakiyesi',
            },
            { label: 'Net bakiye', value: formatBalance(s.netBalance) },
            { label: 'Cari sayısı', value: s.cariCount },
          ]}
        />
      )}

      <ReportTable
        label="Cari bakiye listesi"
        columns={columns}
        rows={data?.items}
        getKey={(r) => r.cariId}
        loading={isFetching}
        empty="Filtreye uyan bakiyeli cari yok."
        totals={s && { balance: formatBalance(s.netBalance) }}
        cardTitle={(r) => r.title}
        cardSubtitle={(r) => `${r.taxNumber}${r.isActive ? '' : ' · Pasif'}`}
        onRowClick={(r) => void navigate(statementLink(r.cariId))}
        paging={data && paging(data.totalCount)}
      />
    </ReportShell>
  )
}
