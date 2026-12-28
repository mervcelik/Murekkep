// Yerel geliştirme veritabanına demo firma, kullanıcı, cariler, faturalar ve hareketler ekler (API üzerinden).
// Çalıştırma (kök dizinde, API açıkken): node --env-file=.env tests/demo/demo-veri.mjs
// Bütün kişi ve firmalar uydurmadır. Sadece yerel API'ye karşı çalışır.
const base = process.env.BASE_URL ?? 'http://localhost:5080'
if (!['localhost', '127.0.0.1'].includes(new URL(base).hostname))
  throw new Error('Demo verisi sadece yerel API için.')

/** Demo kullanıcısının giriş bilgileri (sadece yerel geliştirme). */
const demoUser = { fullName: 'Demo Kullanıcı', email: 'demo@murekkep.test', password: 'Demo12345' }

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

/** 9 haneden, kontrol hanesi geçerli VKN üretir. */
function vkn(n) {
  const first9 = String(990000000 + n)
  let sum = 0
  for (let i = 0; i < 9; i++) {
    const tmp = (Number(first9[i]) + 9 - i) % 10
    if (tmp === 0) continue
    const weighted = (tmp * 2 ** (9 - i)) % 9
    sum += weighted === 0 ? 9 : weighted
  }
  return `${first9}${(10 - (sum % 10)) % 10}`
}

const day = (offset) => new Date(Date.now() + offset * 86_400_000).toISOString().slice(0, 10)
const cents = (x) => Math.round(x * 100) / 100

const customers = [
  ['Akasya Mobilya Ltd. Şti.', 'İstanbul', 'Kadıköy', 'Ayşe Demo'],
  ['Bereket Gıda Pazarlama A.Ş.', 'Bursa', 'Nilüfer', 'Mehmet Demo'],
  ['Çınar İnşaat Taahhüt Ltd. Şti.', 'Ankara', 'Çankaya', 'Zeynep Demo'],
  ['Deniz Turizm Otelcilik A.Ş.', 'Antalya', 'Muratpaşa', 'Can Demo'],
  ['Ege Zeytincilik Ltd. Şti.', 'İzmir', 'Bornova', 'Elif Demo'],
  ['Fidan Peyzaj ve Bahçe Ltd. Şti.', 'Sakarya', 'Adapazarı', 'Burak Demo'],
  ['Güneş Elektrik Malzemeleri A.Ş.', 'Kocaeli', 'Gebze', 'Selin Demo'],
  ['Huzur Eczane Deposu Ltd. Şti.', 'Konya', 'Selçuklu', 'Emre Demo'],
  ['Işık Kırtasiye Ltd. Şti.', 'Eskişehir', 'Tepebaşı', 'Derya Demo'],
  ['Kardelen Tekstil A.Ş.', 'Denizli', 'Merkezefendi', 'Onur Demo'],
  ['Lale Cafe Restoran Ltd. Şti.', 'Adana', 'Seyhan', 'Gizem Demo'],
  ['Meltem Oto Yedek Parça Ltd. Şti.', 'Gaziantep', 'Şahinbey', 'Kerem Demo'],
]
const suppliers = [
  ['Nehir Bilgisayar Toptan A.Ş.', 'İstanbul', 'Şişli', 'Pınar Demo'],
  ['Orkide Ofis Malzemeleri Ltd. Şti.', 'İstanbul', 'Ümraniye', 'Tolga Demo'],
  ['Poyraz Kargo Lojistik A.Ş.', 'Kocaeli', 'İzmit', 'Hakan Demo'],
]

// [açıklama, birim kodu, birim fiyat, KDV]
const products = [
  ['Dizüstü bilgisayar 15"', 'C62', 24500, 20],
  ['Lazer yazıcı', 'C62', 8750, 20],
  ['Yazıcı toneri', 'C62', 1250, 20],
  ['Ofis koltuğu', 'C62', 4350, 10],
  ['A4 fotokopi kâğıdı (koli)', 'BX', 780, 20],
  ['Teknik destek hizmeti', 'HUR', 950, 20],
  ['Ağ kurulumu', 'HUR', 1400, 20],
  ['Network kablosu Cat6', 'MTR', 18.75, 20],
  ['Aylık bakım sözleşmesi', 'MON', 6500, 20],
  ['Kullanım kılavuzu (basılı)', 'C62', 145.5, 0],
]

function lines(seed, priceFactor = 1) {
  return Array.from({ length: 1 + (seed % 3) }, (_, i) => {
    const [description, unitCode, price, vatRate] = products[(seed * 3 + i * 4) % products.length]
    const quantity =
      unitCode === 'MTR' ? 100 + (seed % 5) * 50 : unitCode === 'MON' ? 1 : 1 + ((seed + i) % 6)
    const discounted = (seed + i) % 4 === 0
    return {
      description,
      quantity,
      unitCode,
      // Zamanla hafif fiyat artışı: birim fiyat aramasında fark görünsün.
      unitPrice: cents(price * priceFactor),
      discountType: discounted ? 'Rate' : 'None',
      discountValue: discounted ? 10 : 0,
      vatRate,
    }
  })
}

const adminToken = (
  await call('POST', 'auth/login', {
    email: process.env.SystemAdmin__Email,
    password: process.env.SystemAdmin__Password,
  })
).accessToken

const company = await call(
  'POST',
  'admin/companies',
  {
    title: 'Demo Bilişim ve Ofis Çözümleri Ltd. Şti.',
    taxNumber: vkn(1),
    taxOffice: 'Kadıköy',
    address: 'Örnek Mah. Deneme Sok. No: 1',
    city: 'İstanbul',
    district: 'Kadıköy',
    email: 'bilgi@demo-bilisim.test',
  },
  adminToken,
)
const temporaryPassword = 'Gecici123'
await call(
  'POST',
  `admin/companies/${company.id}/users`,
  { fullName: demoUser.fullName, email: demoUser.email, temporaryPassword },
  adminToken,
)
const first = await call('POST', 'auth/login', {
  email: demoUser.email,
  password: temporaryPassword,
})
// İlk girişte zorunlu şifre değişikliği (K-051) burada yapılır; kullanıcı doğrudan panele girer.
const { accessToken: token } = await call(
  'POST',
  'auth/change-password',
  { currentPassword: temporaryPassword, newPassword: demoUser.password },
  first.accessToken,
)

const count = { cari: 0, invoice: 0, transaction: 0 }
const transaction = (body) => (count.transaction++, call('POST', 'transactions', body, token))

async function createCari([title, city, district, contactPerson], n) {
  count.cari++
  return call(
    'POST',
    'cariler',
    {
      title,
      city,
      district,
      contactPerson,
      taxNumber: vkn(100 + n),
      taxOffice: district,
      email: `muhasebe${n}@ornek.test`,
      address: `Örnek Cad. No: ${n}`,
    },
    token,
  )
}

let serial = 0
async function createInvoice(cari, direction, date, dueDate, seed, factor, extra = {}) {
  count.invoice++
  serial++
  const invoice = await call(
    'POST',
    'invoices',
    {
      cariId: cari.id,
      direction,
      kind: 'Normal',
      invoiceNo: `${direction === 'Sales' ? 'DMO' : 'ALS'}2026${String(serial).padStart(9, '0')}`,
      invoiceDate: date,
      dueDate,
      lines: lines(seed, factor),
      ...extra,
    },
    token,
  )
  return invoice.payableTotal // tevkifat düşülmüş, cari hesaba yansıyan tutar
}

for (const [i, info] of customers.entries()) {
  const n = i + 1
  const cari = await createCari(info, n)
  // 1. fatura tamamen, 2. fatura kısmen ödenmiş; 3. (ve bazılarında 4.) açık.
  const a1 = await createInvoice(cari, 'Sales', day(-300 + i * 5), day(-270 + i * 5), n, 1)
  await transaction({
    cariId: cari.id,
    type: 'Collection',
    date: day(-272 + i * 5),
    amount: a1,
    paymentMethod: 'BankTransfer',
    description: 'Havale ile tahsilat',
  })

  const a2 = await createInvoice(
    cari,
    'Sales',
    day(-170 + i * 4),
    day(-140 + i * 4),
    n + 4,
    1.08,
    n === 3 ? { withholdingTenths: 5 } : {},
  )
  const part = cents(a2 * 0.6)
  if (n % 4 === 0)
    await transaction({
      cariId: cari.id,
      type: 'ReceivedCheque',
      date: day(-145 + i * 4),
      dueDate: day(n),
      amount: part,
      description: 'Müşteri çeki',
      instrument: {
        number: `CK-${1000 + n}`,
        bankName: 'Örnek Bank',
        branchName: 'Merkez',
        partyName: info[0],
      },
    })
  else
    await transaction({
      cariId: cari.id,
      type: 'Collection',
      date: day(-138 + i * 4),
      amount: part,
      paymentMethod: n % 2 ? 'Cash' : 'CreditCard',
      description: 'Kısmi tahsilat',
    })
  if (n % 2)
    await transaction({
      cariId: cari.id,
      type: 'Collection',
      date: day(-80 + i * 3),
      amount: cents(a2 - part),
      paymentMethod: 'BankTransfer',
      description: 'Kalan bakiye tahsilatı',
    })

  // Vadeler bugünün çevresine yayılır: bir kısmı geçmiş, bir kısmı yaklaşan.
  await createInvoice(cari, 'Sales', day(-45 + i * 2), day(-15 + i * 3), n + 7, 1.15)
  if (n % 3 === 0) await createInvoice(cari, 'Sales', day(-(n / 3)), day(30), n + 2, 1.2)
}

for (const [i, info] of suppliers.entries()) {
  const cari = await createCari(info, customers.length + i + 1)
  const b1 = await createInvoice(
    cari,
    'Purchase',
    day(-200 + i * 10),
    day(-170 + i * 10),
    i + 2,
    0.7,
  )
  await transaction({
    cariId: cari.id,
    type: 'Payment',
    date: day(-171 + i * 10),
    amount: b1,
    paymentMethod: 'BankTransfer',
    description: 'Fatura ödemesi',
  })
  const b2 = await createInvoice(cari, 'Purchase', day(-60 + i * 8), day(-30 + i * 8), i + 5, 0.75)
  await transaction({
    cariId: cari.id,
    type: 'Payment',
    date: day(-29 + i * 8),
    amount: cents(b2 / 2),
    paymentMethod: 'Cash',
    description: 'Kısmi ödeme',
  })
  await createInvoice(cari, 'Purchase', day(-10 + i * 2), day(3 + i * 4), i + 8, 0.8)
}

console.log(
  `Hazır: ${company.title} — ${count.cari} cari, ${count.invoice} fatura, ${count.transaction} tahsilat/ödeme/çek.`,
)
console.log(`Giriş e-postası: ${demoUser.email} (şifre bu dosyadaki demoUser içinde)`)
