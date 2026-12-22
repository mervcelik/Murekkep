// k6: 20 eşzamanlı kullanıcı, fatura listesi + ekstre ağırlıklı (Faz 10). Çalıştırma: tests/load/run.sh
import http from 'k6/http'
import { check, sleep } from 'k6'

const base = __ENV.BASE_URL
const params = (name) => ({
  headers: { Authorization: `Bearer ${__ENV.TOKEN}`, 'X-Client-Type': 'mobile' },
  tags: { name },
})
const year = new Date().getFullYear()
const today = new Date().toISOString().slice(0, 10)
const names = ['faturalar', 'ekstre', 'ekstre-pdf', 'panel', 'cari-bakiye', 'vade', 'birim-fiyat', 'aylik']

export const options = {
  scenarios: {
    kullanicilar: { executor: 'constant-vus', vus: 20, duration: __ENV.DURATION || '40s' },
  },
  thresholds: {
    http_req_failed: ['rate<0.01'],
    checks: ['rate>0.99'],
    // Her uç ayrı raporlansın ve 1 sn'nin altında kalsın.
    ...Object.fromEntries(names.map((n) => [`http_req_duration{name:${n}}`, ['p(95)<1000']])),
  },
  summaryTrendStats: ['med', 'p(95)', 'max', 'count'],
}

export function setup() {
  const r = http.get(`${base}/api/v1/cariler?page=1&pageSize=100`, params('hazirlik'))
  return r.json('items').map((c) => c.id)
}

const get = (name, path) =>
  check(http.get(`${base}/api/v1/${path}`, params(name)), { [`${name} 200`]: (r) => r.status === 200 })

export default function (ids) {
  const cari = ids[Math.floor(Math.random() * ids.length)]
  get('panel', 'dashboard/summary')
  for (let i = 0; i < 4; i++) get('faturalar', `invoices?page=${1 + Math.floor(Math.random() * 50)}&pageSize=20`)
  for (let i = 0; i < 3; i++) get('ekstre', `cariler/${cari}/statement?year=${year}`)
  get('ekstre-pdf', `cariler/${cari}/statement?year=${year}&format=pdf`)
  get('cari-bakiye', 'reports/cari-balances')
  get('vade', `reports/due?from=${year}-01-01&to=${today}`)
  get('birim-fiyat', 'reports/unit-prices?q=peynir')
  get('aylik', `reports/monthly?year=${year}`)
  sleep(0.5 + Math.random())
}
