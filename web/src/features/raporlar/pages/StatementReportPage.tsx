import MenuItem from '@mui/material/MenuItem'
import Paper from '@mui/material/Paper'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { CarryOverReminder } from '@/features/devir'
import { formatBalance } from '@/features/hareketler'
import { formatDate, formatMoney, todayIstanbul } from '@/shared/utils'
import { useGetCariStatementQuery } from '../api'
import { CariFilter } from '../components/CariFilter'
import { ExcelButton } from '../components/ExcelButton'
import { ReportShell } from '../components/ReportShell'
import { ReportTable, type ReportColumn } from '../components/ReportTable'
import { SummaryCards } from '../components/SummaryCards'
import { useFilters } from '../components/useFilters'
import { readYear } from '../filters'
import { reportYears } from '../format'
import type { StatementRow } from '../statement'

const OPENING_ID = 'devir'

const columns: ReportColumn<StatementRow>[] = [
  { key: 'date', header: 'Tarih', render: (r) => formatDate(r.date), hideOnCard: true },
  { key: 'doc', header: 'Belge no', render: (r) => r.documentNo ?? '—' },
  { key: 'type', header: 'Tür', render: (r) => r.typeLabel, hideOnCard: true },
  { key: 'desc', header: 'Açıklama', render: (r) => r.description ?? '', hideOnCard: true },
  { key: 'due', header: 'Vade', render: (r) => (r.dueDate ? formatDate(r.dueDate) : '—') },
  {
    key: 'debit',
    header: 'Borç',
    align: 'right',
    render: (r) => (r.debit ? formatMoney(r.debit) : ''),
  },
  {
    key: 'credit',
    header: 'Alacak',
    align: 'right',
    render: (r) => (r.credit ? formatMoney(r.credit) : ''),
  },
  { key: 'balance', header: 'Bakiye', align: 'right', render: (r) => formatBalance(r.balance) },
]

/**
 * Cari ekstre (ekranda, K-070): devir satırı + yıl hareketleri + yürüyen bakiye. Devir yapılmamış veya güncel değilse
 * uyarı gösterilir (K-037, K-065); ekstredeki devir satırı her durumda hareketlerden hesaplanır.
 */
export default function StatementReportPage() {
  const today = todayIstanbul()
  const { params, update } = useFilters()
  const cariId = params.get('cari') ?? undefined
  const year = readYear(params, today)
  const { data, isFetching, error } = useGetCariStatementQuery(
    { cariId: cariId ?? '', year },
    { skip: !cariId },
  )

  const rows: StatementRow[] | undefined = data && [
    {
      id: OPENING_ID,
      date: data.periodStart,
      documentNo: null,
      type: 'CarryOver',
      typeLabel: 'Devir',
      description: 'Önceki dönemden devir',
      dueDate: null,
      debit: data.openingBalance > 0 ? data.openingBalance : 0,
      credit: data.openingBalance < 0 ? -data.openingBalance : 0,
      balance: data.openingBalance,
    },
    ...data.rows,
  ]
  const request = (fallbackName: string) => ({
    url: `/cariler/${cariId ?? ''}/statement`,
    params: { year },
    fallbackName,
  })

  return (
    <ReportShell
      title="Cari ekstre"
      subtitle="B: cari bize borçlu · A: cari bizden alacaklı."
      error={cariId ? error : undefined}
      actions={
        <>
          <ExcelButton format="pdf" disabled={!data} request={request(`Ekstre-${year}.pdf`)} />
          <ExcelButton disabled={!data} request={request(`Ekstre-${year}.xlsx`)} />
        </>
      }
    >
      <Stack
        direction={{ xs: 'column', md: 'row' }}
        spacing={2}
        sx={{ mb: 2, alignItems: { md: 'center' } }}
      >
        <CariFilter cariId={cariId} onChange={(id) => update({ cari: id })} />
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

      <CarryOverReminder year={year} />

      {!cariId ? (
        <Paper variant="outlined" sx={{ p: 4, textAlign: 'center' }}>
          <Typography color="text.secondary">
            Ekstresini görmek istediğiniz cariyi seçin.
          </Typography>
        </Paper>
      ) : (
        <>
          {data && (
            <SummaryCards
              label="Ekstre özeti"
              items={[
                { label: 'Devir', value: formatBalance(data.openingBalance) },
                { label: 'Toplam borç', value: formatMoney(data.totalDebit) },
                { label: 'Toplam alacak', value: formatMoney(data.totalCredit) },
                { label: 'Kapanış bakiyesi', value: formatBalance(data.closingBalance) },
              ]}
            />
          )}
          <ReportTable
            label="Cari ekstre"
            columns={columns}
            rows={rows}
            getKey={(r) => r.id}
            loading={isFetching}
            empty="Hareket yok."
            totals={
              data && {
                debit: formatMoney(data.totalDebit),
                credit: formatMoney(data.totalCredit),
                balance: formatBalance(data.closingBalance),
              }
            }
            cardTitle={(r) => `${formatDate(r.date)} · ${r.typeLabel}`}
            cardSubtitle={(r) => r.description ?? undefined}
          />
        </>
      )}
    </ReportShell>
  )
}
