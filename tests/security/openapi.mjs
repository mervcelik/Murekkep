// OpenAPI belgesini ZAP için hazırlar: yol parametrelerine gerçek kayıt kimlikleri, sorgu ve gövdelere geçerli örnekler.
// Silen/pasifleştiren uçlara ayrı "feda" kayıtları verilir ki tarama sürerken diğer uçların kaydı kaybolmasın.
// Kullanım: BASE_URL, USER_TOKEN, ADMIN_TOKEN ortam değişkenleriyle; node openapi.mjs <çıktı klasörü>
import { writeFileSync } from 'node:fs'

const base = process.env.BASE_URL
async function api(token, method, path, body) {
  const r = await fetch(`${base}/api/v1/${path}`, {
    method,
    headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${token}` },
    body: body && JSON.stringify(body),
  })
  const text = await r.text()
  if (!r.ok) throw new Error(`${method} ${path}: ${r.status} ${text}`)
  return text ? JSON.parse(text) : undefined
}
const user = (...a) => api(process.env.USER_TOKEN, ...a)
const admin = (...a) => api(process.env.ADMIN_TOKEN, ...a)

const cariId = (await user('GET', 'cariler?page=1&pageSize=1')).items[0].id
const invoiceBody = (invoiceNo) => ({
  cariId, direction: 'Sales', kind: 'Normal', invoiceNo, invoiceDate: '2026-05-01', dueDate: '2026-06-01',
  lines: [{ description: 'Kalem', quantity: 1, unitCode: 'C62', unitPrice: 10, discountType: 'None', discountValue: 0, vatRate: 20 }],
})
const transactionBody = { cariId, type: 'DebitNote', date: '2026-05-02', amount: 5, description: 'Kalem', documentNo: 'B1' }
const mailBody = { to: ['x@musteri.test'], subject: 'Konu', body: '<p>x</p>' }
const cariBody = (title, taxNumber) => ({ title, taxNumber, city: 'Ankara', email: 'x@musteri.test', note: 'not' })
const companyBody = (title, taxNumber) => ({ title, taxNumber, city: 'Ankara', email: 'x@musteri.test' })

await user('PUT', 'mail/settings', { host: 'localhost', port: 1025, security: 'None', fromAddress: 'zap@sirket.test' })
const keep = { invoice: (await user('POST', 'invoices', invoiceBody('ZAP-1'))).id }
keep.transaction = (await user('POST', 'transactions', transactionBody)).id
const victim = {
  cari: (await user('POST', 'cariler', cariBody('Feda', '2222222224'))).id,
  passive: (await user('POST', 'cariler', cariBody('Pasif', '1000000059'))).id,
  invoice: (await user('POST', 'invoices', invoiceBody('ZAP-2'))).id,
  transaction: (await user('POST', 'transactions', transactionBody)).id,
}
const note = await user('POST', `invoices/${keep.invoice}/notes`, { text: 'not' })
const noteId = note.id ?? note.notes?.at(-1)?.id
const pdf = new FormData()
pdf.set('file', new Blob(['%PDF-1.4\n1 0 obj << /Type /Catalog >> endobj\ntrailer << /Root 1 0 R >>\n%%EOF\n'], { type: 'application/pdf' }), 'a.pdf')
const uploaded = await fetch(`${base}/api/v1/invoices/${keep.invoice}/official-pdf`, {
  method: 'PUT', headers: { Authorization: `Bearer ${process.env.USER_TOKEN}` }, body: pdf,
})
if (!uploaded.ok) throw new Error(`official-pdf: ${uploaded.status} ${await uploaded.text()}`)

const companies = (await admin('GET', 'admin/companies?page=1&pageSize=10')).items
const victimCompany = companies.find((c) => c.title.includes('gurultu')).id
const victimUser = (await admin('GET', `admin/companies/${victimCompany}/users?page=1&pageSize=10`)).items.find((u) => u.email.includes('gurultu')).id

const query = {
  page: 1, pageSize: 20, year: 2026, from: '2026-01-01', to: '2026-12-31', asOf: '2026-12-31', search: 'Kalem', q: 'Kalem',
  cariId, isActive: true, includeZero: true, direction: 'Sales', kind: 'Statement',
}
const bodies = {
  'put /company': companyBody('Yük', '1234567890'),
  'post /exports/statements-zip': { year: 2026 },
  'put /mail/templates/{kind}': mailBody,
  'post /cariler': cariBody('ZAP', '3333333334'),
  'put /cariler/{id}': cariBody('Örnek', '1111111114'),
  'post /invoices': invoiceBody('ZAP-3'),
  'put /invoices/{id}': invoiceBody('ZAP-1'),
  'post /invoices/{id}/notes': { text: 'not' },
  'post /invoices/{id}/send-mail': mailBody,
  'post /cariler/{id}/statement/send-mail': { year: 2026, ...mailBody },
  'post /transactions': transactionBody,
  'put /transactions/{id}': transactionBody,
  'post /carry-overs': { year: 2026 },
  'put /carry-overs/manual': { cariId, year: 2026, amount: 1, debitCredit: 'Debit' },
  'post /admin/companies': companyBody('ZAP', '4444444446'),
  'put /admin/companies/{id}': companyBody('Gürültü', '10000000146'),
  'post /admin/companies/{id}/users': { fullName: 'Z', email: 'z@yuk.test', temporaryPassword: 'Gecici123' },
}
const idFor = (method, path) => {
  if (path.startsWith('/admin/companies')) return victimCompany
  if (path.startsWith('/admin/users')) return victimUser
  const root = path.split('/')[1]
  const kind = { cariler: 'cari', invoices: 'invoice', transactions: 'transaction' }[root]
  if (!kind) return undefined
  const destructive = (method === 'delete' && !path.includes('/notes/')) || path.endsWith('activate')
  if (kind === 'cari' && path.endsWith('activate')) return victim.passive
  return destructive ? victim[kind] : { cari: cariId, ...keep }[kind]
}

const spec = await (await fetch(`${base}/openapi/v1.json`)).json()
function build(include) {
  const paths = {}
  for (const [full, item] of Object.entries(spec.paths)) {
    const path = full.replace(/^\/api\/v1/, '').replace(/^\/[A-Z]/, (c) => c.toLowerCase())
    if (!include(path)) continue
    const shared = item.parameters ?? []
    for (const [method, source] of Object.entries(item)) {
      if (method === 'parameters') continue
      const op = structuredClone(source)
      const values = { id: idFor(method, path), noteId, year: 2026, kind: 'Statement' }
      let url = full
      op.parameters = [...shared, ...(op.parameters ?? [])].filter((p) => {
        if (p.in === 'path' && values[p.name]) {
          url = url.replace(`{${p.name}}`, values[p.name])
          return false
        }
        if (p.name === 'kind' && p.in !== 'path') return false // fatura türü süzgeci
        if (p.name in query) p.example = p.schema.example = p.schema.default = query[p.name]
        else if (p.in === 'query' && !p.required) return false // format, side vb.: varsayılan yanıt taransın
        return true
      })
      const body = bodies[`${method} ${path}`]
      const json = op.requestBody?.content?.['application/json']
      if (body && json) op.requestBody.content = { 'application/json': { schema: { type: 'object', example: body }, example: body } }
      op.operationId = `${method}_${url.replace(/\W+/g, '_')}`
      ;(paths[url] ??= {})[method] = op
    }
  }
  return JSON.stringify({ ...spec, paths })
}
const out = process.argv[2]
writeFileSync(`${out}/kullanici.openapi.json`, build((p) => !p.startsWith('/admin')))
writeFileSync(`${out}/admin.openapi.json`, build((p) => p.startsWith('/admin')))
// Kapsam raporu için uç kalıpları.
writeFileSync(`${out}/uclar.json`, JSON.stringify(
  Object.entries(spec.paths).flatMap(([p, item]) => Object.keys(item).filter((m) => m !== 'parameters').map((m) => `${m.toUpperCase()} ${p}`)),
))
