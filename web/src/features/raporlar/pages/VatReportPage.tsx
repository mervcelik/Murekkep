import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import type { InvoiceDirection } from '@/features/faturalar'
import { formatDate, formatMoney, todayIstanbul } from '@/shared/utils'
import { useGetVatReportQuery } from '../api'
import { DateRange } from '../components/DateRange'
import { ExcelButton } from '../components/ExcelButton'
import { ReportShell } from '../components/ReportShell'
import { ReportTable, type ReportColumn } from '../components/ReportTable'
import { SummaryCards } from '../components/SummaryCards'
import { useFilters } from '../components/useFilters'
import { readRange } from '../filters'
import type { VatReport } from '../types'

type VatRow = VatReport['rows'][number]

const columns: ReportColumn<VatRow>[] = [
  { key: 'rate', header: 'KDV oranı', render: (r) => `%${r.vatRate}`, hideOnCard: true },
  { key: 'net', header: 'Matrah', align: 'right', render: (r) => formatMoney(r.net) },
  { key: 'vat', header: 'KDV', align: 'right', render: (r) => formatMoney(r.vat) },
]

const label = (d: InvoiceDirection) => (d === 'Sales' ? 'Satış' : 'Alış')

/** KDV Özeti: orana göre matrah ve KDV, alış/satış ayrı; tevkifat yön toplamında. */
export default function VatReportPage() {
  const { params, update } = useFilters()
  const range = readRange(params, todayIstanbul())
  const { data, isFetching, error } = useGetVatReportQuery(range)
  const total = (d: InvoiceDirection) => data?.totals.find((t) => t.direction === d)

  return (
    <ReportShell
      title="KDV özeti"
      subtitle={`${formatDate(range.from)} – ${formatDate(range.to)}. İade faturaları düşülmüş; tevkifat fatura bazındadır.`}
      error={error}
      actions={
        <ExcelButton
          request={{
            url: '/reports/vat',
            params: range,
            fallbackName: `KDV-Ozeti-${range.from}_${range.to}.xlsx`,
          }}
        />
      }
    >
      <Stack direction="row" sx={{ mb: 2 }}>
        <DateRange
          from={range.from}
          to={range.to}
          onChange={({ from, to }) => update({ bas: from, bit: to })}
        />
      </Stack>

      {data && (
        <SummaryCards
          label="Özet"
          items={(['Sales', 'Purchase'] as const).flatMap((d) => [
            { label: `${label(d)} matrahı`, value: formatMoney(total(d)?.net ?? 0) },
            {
              label: `${label(d)} KDV`,
              value: formatMoney(total(d)?.vat ?? 0),
              hint: total(d)?.withholding
                ? `Tevkifat ${formatMoney(total(d)?.withholding ?? 0)}`
                : undefined,
            },
          ])}
        />
      )}

      <Stack spacing={3}>
        {(['Sales', 'Purchase'] as const).map((d) => {
          const t = total(d)
          return (
            <section key={d} aria-labelledby={`kdv-${d}`}>
              <Typography id={`kdv-${d}`} variant="subtitle1" component="h2" sx={{ mb: 1 }}>
                {label(d)}
              </Typography>
              <ReportTable
                label={`${label(d)} KDV özeti`}
                columns={columns}
                rows={data?.rows.filter((r) => r.direction === d)}
                getKey={(r) => `${r.direction}-${r.vatRate}`}
                loading={isFetching}
                empty={`Bu aralıkta ${label(d).toLocaleLowerCase('tr-TR')} faturası yok.`}
                totals={t && { net: formatMoney(t.net), vat: formatMoney(t.vat) }}
                cardTitle={(r) => `KDV %${r.vatRate}`}
              />
            </section>
          )
        })}
      </Stack>
    </ReportShell>
  )
}
