import Chip from '@mui/material/Chip'
import InputAdornment from '@mui/material/InputAdornment'
import Paper from '@mui/material/Paper'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import ToggleButton from '@mui/material/ToggleButton'
import ToggleButtonGroup from '@mui/material/ToggleButtonGroup'
import Typography from '@mui/material/Typography'
import SearchOutlined from '@mui/icons-material/SearchOutlined'
import { useNavigate } from 'react-router'
import { faturaPath, type InvoiceDirection } from '@/features/faturalar'
import { useDebounce } from '@/shared/hooks/useDebounce'
import { formatDate } from '@/shared/utils'
import { useSearchUnitPricesQuery } from '../api'
import { CariFilter } from '../components/CariFilter'
import { DateRange } from '../components/DateRange'
import { ExcelButton } from '../components/ExcelButton'
import { ReportShell } from '../components/ReportShell'
import { ReportTable, type ReportColumn } from '../components/ReportTable'
import { SummaryCards } from '../components/SummaryCards'
import { useFilters } from '../components/useFilters'
import { usePaging } from '../components/usePaging'
import { readUnitPrice } from '../filters'
import { MIN_SEARCH, formatPrice, formatQuantity } from '../format'
import type { UnitPriceRow } from '../types'

const discount = (r: UnitPriceRow) =>
  r.discountType === 'Rate'
    ? `%${r.discountValue.toLocaleString('tr-TR')}`
    : r.discountType === 'Amount'
      ? formatPrice(r.discountValue)
      : '—'

const columns: ReportColumn<UnitPriceRow>[] = [
  { key: 'date', header: 'Tarih', render: (r) => formatDate(r.invoiceDate), hideOnCard: true },
  { key: 'no', header: 'Fatura no', render: (r) => r.invoiceNo, hideOnCard: true },
  {
    key: 'direction',
    header: 'Yön',
    render: (r) => (
      <>
        {r.direction === 'Sales' ? 'Satış' : 'Alış'}
        {r.kind === 'Return' && <Chip label="İade" size="small" color="warning" sx={{ ml: 1 }} />}
      </>
    ),
  },
  { key: 'cari', header: 'Cari', render: (r) => r.cariTitle },
  { key: 'desc', header: 'Ürün / hizmet', render: (r) => r.description, hideOnCard: true },
  {
    key: 'qty',
    header: 'Miktar',
    align: 'right',
    render: (r) => `${formatQuantity(r.quantity)} ${r.unitName}`,
  },
  { key: 'price', header: 'Birim fiyat', align: 'right', render: (r) => formatPrice(r.unitPrice) },
  { key: 'discount', header: 'İskonto', align: 'right', render: discount },
  { key: 'vat', header: 'KDV', align: 'right', render: (r) => `%${r.vatRate}` },
]

/**
 * Birim fiyat arama (01-PROJE-TANIMI.md §9, K-072): fatura kalemlerinde ürün/hizmet adı içinde arar, Türkçe büyük/küçük
 * harf duyarsız. İstatistiklere iade kalemleri katılmaz.
 */
export default function UnitPricePage() {
  const navigate = useNavigate()
  const { params, update } = useFilters()
  const filters = readUnitPrice(params)
  const q = useDebounce(filters.q.trim(), 300)
  const ready = q.length >= MIN_SEARCH
  const { api, paging } = usePaging()
  const query = { ...filters, q }
  const { data, isFetching, error } = useSearchUnitPricesQuery(
    { ...query, ...api },
    { skip: !ready },
  )
  const s = ready ? data?.summary : undefined

  return (
    <ReportShell
      title="Birim fiyat arama"
      subtitle="Bir ürün veya hizmeti hangi fiyata aldınız ya da sattınız? Fiyatlar iskonto öncesidir."
      error={ready ? error : undefined}
      actions={
        <ExcelButton
          disabled={!ready || !data?.totalCount}
          request={{ url: '/reports/unit-prices', params: query, fallbackName: 'Birim-Fiyat.xlsx' }}
        />
      }
    >
      <TextField
        label="Ürün veya hizmet adı"
        placeholder="ör. çimento"
        value={filters.q}
        onChange={(e) => update({ ara: e.target.value })}
        fullWidth
        autoFocus
        sx={{ mb: 2 }}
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
      <Stack
        direction={{ xs: 'column', md: 'row' }}
        spacing={2}
        sx={{ mb: 2, alignItems: { md: 'center' } }}
      >
        <ToggleButtonGroup
          exclusive
          size="small"
          value={filters.direction ?? 'all'}
          onChange={(_, v: InvoiceDirection | 'all' | null) =>
            v && update({ yon: v === 'Sales' ? 'satis' : v === 'Purchase' ? 'alis' : undefined })
          }
          aria-label="Yön"
        >
          <ToggleButton value="all">Tümü</ToggleButton>
          <ToggleButton value="Sales">Satış</ToggleButton>
          <ToggleButton value="Purchase">Alış</ToggleButton>
        </ToggleButtonGroup>
        <DateRange
          optional
          from={filters.from ?? ''}
          to={filters.to ?? ''}
          onChange={({ from, to }) => update({ bas: from, bit: to })}
        />
        <CariFilter cariId={filters.cariId} onChange={(id) => update({ cari: id })} />
      </Stack>

      {!ready ? (
        <Paper variant="outlined" sx={{ p: 4, textAlign: 'center' }}>
          <Typography color="text.secondary">
            Aramak için en az {MIN_SEARCH} karakter yazın.
          </Typography>
        </Paper>
      ) : (
        <>
          {s && (
            <SummaryCards
              label="Fiyat özeti"
              items={[
                { label: 'En düşük', value: formatPrice(s.minPrice) },
                { label: 'En yüksek', value: formatPrice(s.maxPrice) },
                { label: 'Ortalama', value: formatPrice(s.averagePrice), hint: `${s.count} kalem` },
                {
                  label: 'Son fiyat',
                  value: formatPrice(s.lastPrice),
                  hint: s.lastDate ? formatDate(s.lastDate) : undefined,
                },
              ]}
            />
          )}
          <ReportTable
            label="Birim fiyat sonuçları"
            columns={columns}
            rows={data?.items}
            getKey={(r) => r.lineId}
            loading={isFetching}
            empty={`"${q}" geçen fatura kalemi yok.`}
            cardTitle={(r) => r.description}
            cardSubtitle={(r) => `${r.invoiceNo} · ${formatDate(r.invoiceDate)}`}
            onRowClick={(r) => void navigate(faturaPath(r.invoiceId))}
            paging={data && paging(data.totalCount)}
          />
        </>
      )}
    </ReportShell>
  )
}
