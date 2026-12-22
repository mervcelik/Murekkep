# e-Arşiv / e-Fatura test XML'leri (Faz 8)

| Dosya | İçerik |
|---|---|
| `earsiv-satis-gercek.xml` | Kullanıcının verdiği gerçek e-Arşiv satış faturası; **kişisel bilgiler test değerleriyle değiştirildi** (TCKN, ad, adres, telefon, e-posta, IBAN, alıcı VKN/ünvan, ETTN, gömülü XSLT). Satıcı şahıs (TCKN 10000000146), 5 kalem, %20 KDV |
| `efatura-alis-coklu-kdv-iskonto.xml` | e-Fatura, alış (alıcı 1111111114); %20/%1/%10 KDV, oran ve tutar iskontosu, listede olmayan birim (NIU), vade tarihi |
| `earsiv-satis-tevkifat.xml` | e-Arşiv satış (satıcı 1111111114), 5/10 tevkifat |
| `earsiv-iade-sahis.xml` | İade faturası; şahıs (TCKN) satıcı, şirket alıcı → satış iadesi |
| `efatura-dovizli-usd.xml` | USD faturası (reddedilmeli, K-033) |
| `bozuk.xml` | Yarıda kesilmiş XML |
| `xxe-dtd.xml` | DTD/dış varlık içeren XML (reddedilmeli) |

Sentetik dosyalardaki vergi numaraları algoritmaya uygun test numaralarıdır.
