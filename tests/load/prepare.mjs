// API üzerinden iki şirket + birer örnek cari, satış/alış faturası ve tahsilat açar; seed.sql bunları çoğaltır.
// Çıktı: ölçülen şirketin access token'ı.
const base = process.env.BASE_URL
const admin = { email: process.env.SystemAdmin__Email, password: process.env.SystemAdmin__Password }

async function call(method, path, body, token) {
  const r = await fetch(`${base}/api/v1/${path}`, {
    method,
    headers: {
      'Content-Type': 'application/json',
      'X-Client-Type': 'mobile',
      ...(token && { Authorization: `Bearer ${token}` }),
    },
    body: body && JSON.stringify(body),
  })
  if (!r.ok) throw new Error(`${method} ${path}: ${r.status} ${await r.text()}`)
  return r.json()
}

const adminToken = (await call('POST', 'auth/login', admin)).accessToken
let token
for (const [email, taxNumber] of [
  ['gurultu@yuk.test', '10000000146'],
  ['olcum@yuk.test', '1234567890'],
]) {
  const company = await call('POST', 'admin/companies', { title: `Yük ${email}`, taxNumber }, adminToken)
  await call('POST', `admin/companies/${company.id}/users`, { fullName: 'Yük', email, temporaryPassword: 'Gecici123' }, adminToken)
  const first = await call('POST', 'auth/login', { email, password: 'Gecici123' })
  token = (await call('POST', 'auth/change-password', { currentPassword: 'Gecici123', newPassword: 'YeniSifre456' }, first.accessToken)).accessToken
  const cari = await call('POST', 'cariler', { title: 'Örnek', taxNumber: '1111111114' }, token)
  const line = (description, unitPrice, vatRate) => ({
    description, quantity: 2, unitCode: 'C62', unitPrice, discountType: 'None', discountValue: 0, vatRate,
  })
  for (const direction of ['Sales', 'Purchase'])
    await call('POST', 'invoices', {
      cariId: cari.id, direction, kind: 'Normal', invoiceNo: `ORNEK-${direction}`, invoiceDate: '2026-01-10', dueDate: '2026-02-10',
      lines: [line('Danışmanlık hizmeti', 100, 20), line('Kaşar peyniri', 33.335, 1), line('Nakliye', 50, 10)],
    }, token)
  await call('POST', 'transactions', { cariId: cari.id, type: 'Collection', date: '2026-01-15', amount: 40, paymentMethod: 'Cash' }, token)
}
console.log(token)
