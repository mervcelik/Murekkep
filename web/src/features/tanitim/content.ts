/**
 * Tanıtım sayfasının tüm metinleri ve iletişim bilgileri (01-PROJE-TANIMI.md §3.1).
 * Kod değiştirmeden buradan güncellenir.
 *
 * ⚠ YER TUTUCU (K-054): `contact` altındaki e-posta ve telefon gerçek değildir.
 * Yayına çıkmadan (Faz 10) gerçek bilgilerle değiştirilmelidir.
 */
export const tanitimContent = {
  meta: {
    title: 'Mürekkep — Ön Muhasebe',
    description:
      'Mürekkep ile cari hesaplarınızı, alış ve satış faturalarınızı, tahsilat ve ödemelerinizi tek yerden takip edin; ekstreleri PDF olarak paylaşın.',
  },
  hero: {
    slogan: 'İşinizin hesabı her zaman elinizde',
    description:
      'Cari hesaplarınızı, alış ve satış faturalarınızı, tahsilat, ödeme, çek ve senetlerinizi tek yerden takip edin. Kim size ne kadar borçlu, siz kime ne kadar borçlusunuz — her an görün.',
  },
  features: [
    {
      icon: 'cari',
      title: 'Cari takibi',
      text: 'Müşteri ve tedarikçilerinizin bakiyelerini, borç ve alacak hareketlerini anlık izleyin.',
    },
    {
      icon: 'fatura',
      title: 'Alış ve satış faturaları',
      text: 'Faturalarınızı elle girin ya da e-Arşiv XML dosyasını yükleyerek saniyeler içinde ekleyin.',
    },
    {
      icon: 'ekstre',
      title: 'Cari ekstre PDF',
      text: 'Tek bir carinin ya da tüm carilerin ekstresini PDF olarak alın, toplu olarak indirin.',
    },
    {
      icon: 'rapor',
      title: 'Raporlar ve birim fiyat arama',
      text: 'Bakiye listeleri, vadesi yaklaşanlar ve geçmiş faturalardaki birim fiyatları kolayca bulun.',
    },
    {
      icon: 'mail',
      title: 'Mail ile gönderim',
      text: 'Faturaları ve ekstreleri kendi şirket mail adresinizden, hazır şablonlarla gönderin.',
    },
    {
      icon: 'devir',
      title: 'Yıl sonu devir',
      text: 'Yıl kapandığında cari bakiyelerinizi yeni yıla tek adımda aktarın.',
    },
  ],
  steps: [
    {
      title: 'Hesabınız açılır',
      text: 'Bizimle iletişime geçin; şirketiniz ve kullanıcılarınız tanımlansın.',
    },
    {
      title: 'Carilerinizi ekleyin',
      text: 'Carilerinizi tek tek ya da Excel listesiyle topluca aktarın.',
    },
    {
      title: 'Kayıtlarınızı tutun',
      text: 'Faturalarınızı ve ödemelerinizi girin; bakiyeler ve raporlar kendiliğinden güncellensin.',
    },
  ],
  contact: {
    title: 'Hesap açtırmak ister misiniz?',
    text: 'Mürekkep hesapları yönetici tarafından açılır. Bilgi almak ve hesap talep etmek için bize ulaşın.',
    // YER TUTUCU — gerçek bilgilerle değiştirilecek (K-054)
    email: 'iletisim@ornek-murekkep.com',
    // YER TUTUCU — gerçek bilgilerle değiştirilecek (K-054)
    phone: '+90 212 000 00 00',
    phoneDisplay: '0 (212) 000 00 00',
  },
  footer: {
    text: 'Mürekkep · Ön muhasebe uygulaması',
  },
} as const

export type TanitimContent = typeof tanitimContent

/** `tel:` bağlantısı için boşlukları atar. */
export const telHref = (phone: string) => `tel:${phone.replace(/[^\d+]/g, '')}`
