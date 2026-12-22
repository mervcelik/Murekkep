import { http, HttpResponse } from 'msw'

/** Varsayılan handler'lar. Feature testleri kendi handler'larını `server.use` ile ekler. */
/** Varsayılan: devir hatırlatması/uyarısı yok (ana ekran her açılışta durumu sorar). Testler gerekirse ezer. */
export const neutralCarryOverStatus = {
  year: 2027,
  isDone: false,
  isStale: false,
  lastRunAt: null,
  needsReminder: false,
  carryOverCount: 0,
  manualCount: 0,
  staleCount: 0,
  staleYears: [],
}

/** Varsayılan: boş şirketin ana ekran özeti. */
export const emptyDashboardSummary = {
  today: '2027-01-15',
  totalReceivable: 0,
  totalPayable: 0,
  monthStart: '2027-01-01',
  monthEnd: '2027-01-31',
  monthSales: { net: 0, vat: 0, gross: 0 },
  monthPurchases: { net: 0, vat: 0, gross: 0 },
  upcoming: {
    from: '2027-01-15',
    to: '2027-01-22',
    count: 0,
    receivableTotal: 0,
    payableTotal: 0,
    items: [],
  },
  overdue: {
    from: '2026-12-16',
    to: '2027-01-14',
    count: 0,
    receivableTotal: 0,
    payableTotal: 0,
    items: [],
  },
  lastInvoices: [],
  carryOver: neutralCarryOverStatus,
}

export const handlers = [
  http.get('/api/v1/health', () => HttpResponse.json({ status: 'Healthy' })),
  http.get('/api/v1/carry-overs/status', () => HttpResponse.json(neutralCarryOverStatus)),
  http.get('/api/v1/dashboard/summary', () => HttpResponse.json(emptyDashboardSummary)),
]
