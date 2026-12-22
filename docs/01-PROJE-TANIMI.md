# 01 — Proje Tanımı ve İş Kuralları

> Bu dosya "ne yapılacak" sorusunun cevabıdır. "Nasıl" için `02-MIMARI.md`, "hangi sırayla" için `03-FAZLAR.md`.
> ❓ işaretli maddeler henüz netleşmemiştir; ilgili fazın "Başlamadan sorulacaklar" listesinde kullanıcıya sorulur. Verilmiş kararlar `04-KARARLAR.md`'dedir.

## 1. Kapsam

Küçük ve orta ölçekli şirketler için web tabanlı ön muhasebe uygulaması. Program **resmi e-Fatura/e-Arşiv düzenlemez** ve GİB entegrasyonu yoktur; şirketin kestiği ve aldığı faturaları, ödemeleri ve cari hesapları **kayıt altında tutar** ve raporlar.

Kapsam dışı (v1): resmi fatura kesme, GİB entegrasyonu, stok/depo takibi, ürün kataloğu, genel muhasebe (yevmiye/mizan), **üyelik planları ve kendi kendine kayıt** (K-031), döviz ve kur dönüşümü (K-033).

## 2. Şirketler ve kullanıcılar (K-031, K-032)

- **Üyelik sistemi yoktur.** Kayıt ol sayfası, plan, plan kısıtı, kampanya, fiyat ve tek oturum kuralı yoktur. Tüm şirketler tüm özellikleri kullanır.
- Şirketleri ve kullanıcılarını **sadece SystemAdmin** (uygulamanın sahibi) admin panelinden oluşturur.
- Çok şirketli yapı korunur: her kullanıcı tek bir şirkete bağlıdır ve sadece o şirketin verisini görür.
- Şirket bilgileri: Ünvan*, Vergi No/TCKN*, Vergi Dairesi, Adres, İl, İlçe, Telefon, E-posta. (Logo ❓ — PDF başlığı için Faz 6'da sorulacak.)

### 2.1 Roller

| Rol | Kim | Yetkiler |
|---|---|---|
| **CompanyUser** (Şirket kullanıcısı) | Admin'in bir şirkete eklediği kullanıcılar | Şirketin tüm işlemleri: cari, fatura, hareket, devir, rapor, PDF, aktarım, mail, şirket bilgileri ve mail (SMTP) ayarları. **Şirket içinde herkes eşit yetkilidir** |
| **SystemAdmin** | Uygulamanın sahibi | Sadece admin paneli: şirket oluşturma/düzenleme/pasifleştirme, kullanıcı ekleme/pasifleştirme, kullanıcı şifresi sıfırlama. Hiçbir şirketin üyesi değildir, şirket verilerini görmez |

- Şirket kullanıcıları başka kullanıcı ekleyemez; kullanıcı eklemek için admin'e başvurulur.
- Kullanıcılar silinmez, **pasifleştirilir**; pasif kullanıcının tüm oturumları anında geçersiz olur. Şirket pasifleştirilirse o şirketin tüm kullanıcıları giriş yapamaz.
- Admin yeni kullanıcı oluştururken geçici şifre belirler; kullanıcı **ilk girişte şifresini değiştirmek zorundadır** (admin şifre sıfırladığında da) (K-051).
- Hatalı giriş denemelerine karşı sadece hız sınırı (rate limit) uygulanır, hesap kilitlenmez (K-052). Admin şirket adına giriş yapamaz (K-053).
- **Şifremi unuttum:** şifre sıfırlama bağlantısı uygulamanın kendi sistem SMTP hesabından gönderilir (K-025). Admin de panelden şifre sıfırlayabilir.
- Aynı kullanıcı birden fazla cihazdan aynı anda giriş yapabilir.

## 3. Ekranlar ve akış (K-038, K-039, K-040)

| Adres | Ekran | Kim görür |
|---|---|---|
| `/` | **Tanıtım sayfası** | Herkes (giriş gerekmez) |
| `/giris` | Giriş ekranı (+ şifremi unuttum, "Beni hatırla" — K-063) | Herkes |
| `/panel` | **Muhasebe ana ekranı** ve altındaki tüm muhasebe sayfaları | Şirket kullanıcıları |
| `/admin` | Admin paneli | SystemAdmin |

Akış: Ziyaretçi siteye girer → tanıtım sayfasını görür → **"Giriş yap"** butonuyla `/giris`'e geçer → giriş yapınca şirket kullanıcısı `/panel`'e, SystemAdmin `/admin`'e yönlenir. Giriş yapmış bir kullanıcı `/`'e gelirse tanıtım sayfasında "Giriş yap" yerine **"Panele git"** butonu görünür.

### 3.1 Tanıtım sayfası
- **Ürün adı: Mürekkep.** Slogan: **"İşinizin hesabı her zaman elinizde"**. Logo `docs/assets/murekkep-logo.png` (şeffaf arka planlı PNG) üst bantta ve ana mesaj bölümünde kullanılır (K-042).
- Aynı React uygulamasının içinde, herkese açık bir sayfa; ayrı (lazy) yüklenir, muhasebe ekranlarının kodunu indirmez.
- Bölümler: üst bant (logo/ad + "Giriş yap"), ana mesaj ve kısa açıklama, özellikler (cari takibi, alış/satış faturası ve e-Arşiv XML ile hızlı giriş, cari ekstre PDF, raporlar ve birim fiyat arama, mail ile gönderim, yıl sonu devir), nasıl çalışır (3 adım), **iletişim bilgileri** (e-posta, telefon, `mailto:` bağlantısı) ve alt bilgi.
- **Form yoktur**, backend çağrısı yapmaz (K-039). Kayıt ol butonu yoktur; kullanıcı hesabı isteyenler iletişim bilgilerinden ulaşır.
- İletişim bilgileri ve tanıtım metinleri tek bir yapılandırma dosyasında tutulur (`features/tanitim/content.ts`), kod değiştirmeden güncellenebilir.
- Resmi ve sade görünüm, uygulamayla aynı MUI teması; mobilde tek sütun.
- Sayfa başlığı ve açıklaması (`<title>`, meta description) doldurulur. Not: Sayfa JavaScript ile oluştuğu için Google'da bulunabilirlik sınırlıdır (bilinçli tercih).

### 3.2 Muhasebe ana ekranı (panel)
- **Özet kartları:** Toplam alacak (borçlu carilerin bakiyeleri toplamı), Toplam borç (alacaklı carilerin bakiyeleri toplamı), Bu ay satış, Bu ay alış (iadeler düşülmüş). Satış ve alış kartlarında **iki tutar birlikte** gösterilir (K-041): büyük rakam **KDV hariç** (matrah), altında küçük satırda **KDV dahil** toplam ve KDV tutarı.
- **Hızlı işlemler:** Fatura ekle, XML yükle, Tahsilat, Ödeme, Cari ekle.
- **Vadesi yaklaşanlar:** önümüzdeki 7 gün içinde vadesi gelen fatura, çek ve senetler (geçmiş vadeliler ayrı vurgulanır).
- **Son 5 fatura.**
- **Devir hatırlatması** (K-037) gerekiyorsa en üstte.
- Kartlardaki rakamlara tıklanınca ilgili rapora gidilir (ör. Toplam alacak → Cari Bakiye Listesi).

## 4. Cari kartlar (ticaret yapılan kişi/kurumlar)

- Her şirket kendi carilerini ekler; şirketler birbirinin carisini göremez.
- **Zorunlu alanlar sadece:** Ünvan (ad) ve Vergi No/TCKN. Diğerleri opsiyonel: Vergi Dairesi, E-posta, Telefon, Adres, İl, İlçe, Yetkili kişi, Not.
- Vergi No 10 hane (VKN algoritmasıyla), TCKN 11 hane (TCKN algoritmasıyla) doğrulanır.
- Aynı şirkette aynı Vergi No ile ikinci cari açılamaz (K-055); XML eşleştirmesi vergi numarasına dayanır.
- Cari türü (müşteri/tedarikçi) alanı yoktur (K-056). Carinin tek e-posta adresi olur (K-057).
- Bir cari hem müşteri hem tedarikçi olabilir (alış ve satış faturası aynı cariye girilebilir).
- Cari silinmez, hareketi varsa pasifleştirilir.

## 5. Cari hareket türleri

Bakiye her zaman **şirketin bakış açısıyla** hesaplanır: `Bakiye = Σ Borç − Σ Alacak`.
Pozitif bakiye (B) → cari şirkete borçlu. Negatif bakiye (A) → şirket cariye borçlu.

| Grup | Tür | Cari hesaba etkisi | Açıklama |
|---|---|---|---|
| Fatura | Satış Faturası | **Borç** | Şirketin cariye kestiği fatura |
| Fatura | Alış Faturası | **Alacak** | Carinin şirkete kestiği fatura |
| Fatura | Satış İade Faturası | **Alacak** | Carinin iade ettiği mal/hizmet |
| Fatura | Alış İade Faturası | **Borç** | Şirketin tedarikçiye iadesi |
| Tahsilat | Tahsilat (Nakit / Banka dekontu – Havale/EFT / Kredi kartı) | **Alacak** | Cariden para alındı |
| Ödeme | Ödeme (Nakit / Banka dekontu – Havale/EFT / Kredi kartı) | **Borç** | Cariye para ödendi |
| Çek | Alınan Çek (Müşteri çeki) | **Alacak** | Çek no, banka, şube, vade, keşideci |
| Çek | Verilen Çek (Firma çeki) | **Borç** | Çek no, banka, vade |
| Senet | Alınan Senet | **Alacak** | Senet no, vade, borçlu |
| Senet | Verilen Senet | **Borç** | Senet no, vade |
| Dekont | Borç Dekontu | **Borç** | Düzeltme: vade farkı, kur farkı, masraf yansıtma vb. |
| Dekont | Alacak Dekontu | **Alacak** | Düzeltme: iskonto, fiyat farkı vb. |
| Devir | Devir (Açılış) | Borç veya Alacak | Önceki yıldan gelen bakiye (bkz. §7) |

- "Dekont" iki anlamda kullanılır: **banka dekontu** (havale/EFT ile tahsilat/ödemenin belgesi — tahsilat/ödemenin bir ödeme şeklidir) ve **borç/alacak dekontu** (cari hesapta düzeltme belgesi).
- Çek ve senet **sade** tutulur (K-035): sadece hareket olarak girilir (no, banka, vade); portföy/durum takibi (tahsil edildi, ciro, karşılıksız) yoktur. Vadesi yaklaşanlar Vade Raporu'nda görünür.
- Her harekette: Tarih*, Belge No, Açıklama, Tutar* (TL), Vade tarihi (ops.). Para birimi ve kur alanları veritabanında durur ama kullanılmaz (her zaman TRY ve 1; K-033).

## 6. Faturalar

- **Alış ve satış faturaları** tutulur (kullanıcı onaylı), iade faturaları dahil.
- Faturalar iki yolla girilir (K-034): **e-Arşiv/e-Fatura XML'i yüklenerek** (bkz. §10.1) veya **elle**. İki yol da aynı fatura formunu kullanır.
- **Tüm faturalar TL'dir; kur dönüşümü yoktur** (K-033).
- Başlık: Yön (Satış/Alış), Tip (Normal/İade), Fatura No*, ETTN (ops., XML'den gelir), Fatura tarihi*, Vade tarihi, Cari*, Kaynak (Manuel/XML).
- Kalem (detay) alanları: Sıra, Açıklama (ürün veya hizmet adı)*, Miktar*, Birim (Adet, Kg, Saat…), Birim fiyat*, İskonto (oran veya tutar), KDV oranı (%0, %1, %10, %20), KDV tutarı, Satır toplamı.
- Toplamlar: Ara toplam, Toplam iskonto, KDV oranına göre KDV dökümü, Genel toplam. Toplamlar sunucuda hesaplanır; istemciden gelen toplam kullanılmaz, sadece karşılaştırılır.
- Tevkifat desteklenir, ÖTV yoktur (K-058): faturada tevkifat oranı ve tutarı tutulur; cari hareketi = genel toplam − tevkifat.
- İskonto satırda oran (%) veya tutar (₺) olarak seçilir (K-060). Birim sabit listeden (UBL kodları) seçilir, listede yoksa "Diğer" ile yazılır (K-062).
- Fatura numarası her zaman elle girilir (XML'de XML'den gelir) (K-061). Silme yumuşak silmedir (K-059).
- **Notlar:** Faturaya birden fazla not eklenebilir (not metni, ekleyen kullanıcı, tarih). Not ekleme/silme fatura tutarını etkilemez.
- Fatura kaydı cari hesaba otomatik hareket olarak yansır (§5 tablosundaki yönle). Fatura düzenlenir/silinirse hareket de güncellenir.
- Aynı şirkette aynı yön + aynı fatura no ile ikinci kayıt engellenir; ETTN varsa ETTN tekrarı da engellenir.
- **Resmi PDF:** Faturaya e-Arşiv/e-Fatura portalından alınan resmi PDF yüklenebilir (tek dosya, sadece PDF, en fazla 10 MB; değiştirilebilir/kaldırılabilir). Mail ile fatura göndermek için **zorunludur** (K-024).

## 7. Dönem sonu devir

- Mali yıl = takvim yılı.
- Her cari için yıl sonu bakiyesi bir sonraki yıla **Devir** kaydı olarak aktarılır.
- Devir **sadece manuel** yapılır: kullanıcı istediği zaman "Devir yap" ile tetikler. Otomatik (1 Ocak) devir yoktur (K-036).
- **Devir hatırlatması (K-037):** Önceki yılda hareketi olan bir şirkette yeni yılın devri henüz yapılmamışsa, yeni yıldaki ilk girişte ve ekstre ekranında "2027 devri henüz yapılmadı" uyarısı ve "Devir yap" düğmesi gösterilir. Devir yapılınca uyarı kaybolur.
- **Önceki yıl verisi yoksa** kullanıcı cari bazında devir tutarını elle girebilir (ör. programa yeni geçen şirket).
- **Yeniden hesaplanabilir:** Devir yapıldıktan sonra önceki yıla hareket eklenir/değişir/silinirse ilgili devir kaydı "güncel değil" olarak işaretlenir; kullanıcı uyarılır ve "Yeniden hesapla" ile güncelleyebilir. Yeniden hesaplama sonraki yıllara zincirleme uygulanır.
- Elle girilmiş devir, yeniden hesaplamada kullanıcı onayı olmadan ezilmez.
- Devir işlemi idempotenttir: aynı yıl için iki kez çalışması çift kayıt üretmez.

## 8. Cari ekstre ve PDF

- Her cari için seçilen yılın **cari ekstresi PDF** olarak indirilebilir: şirket başlığı, cari bilgileri, dönem, devir satırı, hareketler (tarih, belge no, tür, açıklama, vade, borç, alacak, yürüyen bakiye B/A), toplamlar, kapanış bakiyesi.
- **Toplu indirme:** seçilen yıl için tüm carilerin ekstreleri tek **.zip** dosyasında. Büyük şirketlerde arka planda hazırlanır, hazır olunca indirilir.
- Sistem **fatura PDF'i üretmez**. Mail ekinde kullanıcının faturaya yüklediği resmi PDF kullanılır (bkz. §6, K-024).

## 9. Raporlar

Metinde "birkaç çeşit rapor" denmiştir. Aşağıdaki liste onaylandı (K-070); raporlar Excel'e aktarılabilir (K-071):
1. Cari Ekstre (ekranda; PDF için §8)
2. Cari Bakiye Listesi (belirli tarih itibarıyla borçlu/alacaklı cariler)
3. Fatura Listesi (yön, tarih aralığı, cari filtresi; toplamlarla)
4. Aylık Alış/Satış Özeti
5. KDV Özeti (orana göre matrah ve KDV, alış/satış ayrı)
6. Vade Raporu (vadesi yaklaşan/geçen fatura, çek, senet)
7. **Birim Fiyat Arama** (zorunlu, aşağıda)

### Birim fiyat arama (zorunlu)
- Kullanıcı fatura kalemlerinde ürün **veya** hizmet adıyla arama yapar (Türkçe karakter ve büyük/küçük harf duyarsız).
- Sonuç satırları: Tarih, Fatura no, Yön (alış/satış), Cari (kime kesildiği/kimden alındığı), Miktar, Birim, Birim fiyat, İskonto, KDV oranı.
- Özet: en düşük / en yüksek / ortalama / son birim fiyat, toplam miktar. Tarih, cari ve yön filtresi.

## 10. Hızlı ekleme

### 10.1 e-Arşiv XML ile fatura girişi
- Kullanıcı e-Arşiv/e-Fatura **UBL-TR XML** dosyasını yükler.
- Sistem XML'i okur, **kaydetmeden** fatura formunu başlık ve kalemleriyle doldurur.
- Yön otomatik bulunur: satıcı VKN = şirketin VKN'si → Satış; alıcı VKN = şirketin VKN'si → Alış.
  - **İade faturası** (`IADE`, `TEVKIFATIADE`) ters yönde düzenlenir: müşterinin bize kestiği iade faturası **satış iadesi**, bizim tedarikçiye kestiğimiz iade faturası **alış iadesidir**. Cari her zaman karşı taraftır.
  - Şirketin vergi numarası ne satıcıda ne alıcıda varsa yükleme reddedilir ("Bu fatura şirketinize ait değil").
- XML'in para birimi TRY değilse yükleme "Sadece TL faturalar desteklenir" mesajıyla reddedilir (K-033).
- Cari vergi numarasıyla eşleştirilir; yoksa formda "yeni cari" bilgileri XML'den dolu gelir ve fatura kaydedilirken cari de açılır (K-075).
- Kullanıcı isterse düzenler, sonra kaydeder. Aynı ETTN veya fatura numarası daha önce kaydedildiyse, XML toplamı hesaplanan toplamdan farklıysa ya da desteklenmeyen birim/KDV oranı varsa uyarı verilir.
- Bir seferde tek XML yüklenir (K-074). Yüklenen dosya 30 gün saklanır (K-021).

### 10.2 Excel ile cari listesi aktarımı
- Kullanıcı **bizim verdiğimiz Excel şablonunu** indirir, doldurur, yükler.
- Sistem satırları okur ve hataları işaretler (zorunlu alan, geçersiz vergi no, dosya içinde/veritabanında tekrar).
- **Düzenlenebilir ekran** açılır; kullanıcı satırları düzeltir/siler, **onaylar**; kayıt API'ye gider. Sunucu tekrar doğrular; ya hepsi kaydedilir ya hiçbiri (K-076). En fazla 2.000 satır (K-077).

## 11. Mail

- Mailler **şirketin kendi SMTP hesabından** gönderilir (kullanıcı onaylı). Şirket kullanıcısı SMTP ayarlarını girer ve "Test maili gönder" ile dener. Şifre şifrelenmiş saklanır.
- Şirket kullanıcısı bir **imza** ve mail şablonları oluşturur (şirket başına bir set; zengin metin düzenleyici, K-078). Şablonlarda yer tutucular bulunur: `{{CariUnvan}}`, `{{FaturaNo}}`, `{{FaturaTarihi}}`, `{{VadeTarihi}}`, `{{GenelToplam}}`, `{{Yil}}`, `{{Bakiye}}`, `{{SirketUnvan}}`, `{{SirketLogo}}`. Şablon girilmemişse hazır varsayılan metin kullanılır.
- **Fatura maili:** kullanıcı tetikler; şablon fatura bilgileriyle doldurulur, imza eklenir, **faturaya yüklenmiş resmi PDF** ekte gider. Resmi PDF yüklenmemişse "Mail gönder" pasiftir ve kullanıcıya "Önce resmi PDF'i yükleyin" denir.
- **Ekstre maili:** kullanıcı isterse carinin ekstresini PDF ekiyle mail atar.
- Göndermeden önce alıcı, konu ve metin önizlenip düzenlenebilir. "Bana da gizli kopya gönder" kutucuğu isteğe bağlıdır; varsayılanı mail ayarlarından gelir, kopya gönderen adrese gider (K-080). Her gönderim kaydedilir (alıcı, tarih, durum, hata).
- Şirket başına günde en fazla 200 mail gönderilir (test mailleri dahil); sınır koddadır (K-079).

## 12. Admin paneli (SystemAdmin)

- Şirket listesi (ünvan, vergi no, kullanıcı sayısı, oluşturma tarihi, aktif/pasif) ve arama.
- Şirket oluşturma, düzenleme, pasifleştirme/aktifleştirme.
- Şirkete kullanıcı ekleme (ad, e-posta, geçici şifre), pasifleştirme, şifre sıfırlama.
- Admin şirketlerin muhasebe verilerini (cari, fatura, hareket) **görmez**.
- Plan, fiyat, kampanya ve ödeme yönetimi **yoktur** (K-031).

## 13. Teknik zorunluluklar (metinden)

- Backend: C#, Clean Architecture, MediatR, FluentValidation, AutoMapper, JWT, MSSQL. **Token kontrolleri önemli.**
- API ileride **mobil uygulama** tarafından da kullanılacak şekilde tasarlanır.
- Frontend: React, React Router, Redux Toolkit, feature bazlı yapı, temiz ve resmi görünüm, responsive. **API çağrıları component içinde doğrudan fetch ile yapılmaz.**
- Oluşturulan dosyalar klasörlenir: `/{sirketId}/{yil}/{tur}/` ve **düzenli olarak temizlenir ve yedeklenir**: üretilen PDF/ZIP 7 gün, yüklenen XML/Excel 30 gün sonra silinir; faturaya yüklenen resmi PDF'ler kalıcıdır; günlük yedek alınır (K-021).
- Yayın ortamı Faz 10'da seçilecek; adaylar Linux VPS + Docker, Windows sunucu + IIS ve Azure (K-028, `02-MIMARI.md` §13).
