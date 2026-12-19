# QA-1 Takip Listesi

Kaynaklar:
- AI QA raporu (19.12.2026): [qa-1-rapor-2026-12-19.md](qa-1-rapor-2026-12-19.md) — madde kodları `BUG-xx`
- Önceki oturumun eksik listesi — madde kodları `L-xx` (listedeki numara)

Durum: `[ ]` yapılmadı · `[~]` devam ediyor · `[x]` bitti · `[-]` yapılmayacak / ertelendi

Her maddenin yanına commit hash'i ve kısa not yazılır.

## Kritik

- [x] **K1 — BUG-06** Belge serisi: ilk seri otomatik `Varsayılan` (sunucu + arayüz), mesajlar ayrıştırıldı — kodlandı ve commit edildi (fa3719a). Kararlar: irsaliye `Seri` seçicisi ertelendi (K1b), yeni kiracıya otomatik seri açılmayacak (kiracı kendi ekler)
- [ ] **K1b** İrsaliye formuna `Seri` seçici (ertelendi)
- [x] **K2 — BUG-02** Alış faturasında ürün araması, seçim ve barkod alış fiyatı/KDV'si ile doluyor (lookup ve scan alış alanlarını döndürüyor) — kodlandı ve commit edildi (1ecfede). Kararlar: yön sonradan değişirse satırlara dokunulmaz, uyarı gösterilir; alış KDV 0 ise istisna kodu dolar; tevkifat aynı
- [x] **K3 — BUG-03** Fatura ve müşteri notu "bugün"/saat Europe/Istanbul'a göre (`lib/turkeyTime.ts`); dashboard'da irsaliye saati 3 saat erken görünüyordu, düzeltildi — kodlandı ve commit edildi (65a4c30)
- [x] **K4 — BUG-01 + L-02** Fatura/irsaliye kesilince ve başlangıç stoğu girilince stok hareketi oluşsun. Kararlar: stok yetmezse belge yine kesilir, stok eksiye düşer (uyarı); şirket ayarı `Belgeler stoğu etkilesin` (mevcut firmalar kapalı, yeniler açık); mevcut ürünlere tek seferlik açılış hareketi; hareket tarihi elle girilebilir, belgelerde belge tarihi; iade yönü: giden iade +, gelen iade −
  - [x] K4-1 Altyapı: açılış hareketi, kaynak belge alanları, eksi stok, hareket tarihi, şirket ayarı, mevcut ürünlere açılış migration'ı — kodlandı, tam test paketi geçti, commit edildi (60b6498)
  - [x] K4-2 `IStockPosting` (Finance transaction'ında atomik), giden irsaliye, satış faturası, giden iade faturası, e-arşiv GİB iptalinde ters hareket, stok uyarıları arayüzde — kodlandı, 629 testin tamamı geçti, commit edildi (3021a67)
  - [x] K4-3 Alış faturası (giriş), gelen iade faturası (çıkış), iptalde ters hareket, kesilmiş belgede `Stok hareketini tamamla` düğmesi (fatura ve irsaliye) — kodlandı, 631 testin tamamı geçti, commit edildi (3af4e1b6)
  - Not: e-fatura içe aktarımıyla gelen alış faturalarının satırlarında ürün bağlantısı yok, hareket üretmez
- [x] **K5 — BUG-04** Hareket türü yönü belirler (Satış/Tedarikçiye İade çıkış, Satın Alma/Müşteriden İade giriş; yazılan işaret yok sayılır), yalnızca Düzeltme ve Transfer'de işaret yazılır; hizmet kartlarında hareket reddedilir ve ürün seçicide görünmez — kodlandı, 632 testin tamamı geçti, commit edildi (963bb11)

## Orta

- [x] **O1 — L-01** Fatura satırında birim seçilince fiyat gelsin; birim seçici ürünün kendi birimlerini göstersin — kodlandı: satır birim seçicisi yalnızca ürünün birimlerini sunar, birim değişince fiyat kartın birim fiyatına geçer (elle girilmişse korunur ve not düşer); 632 test geçti, commit edildi (b97d635)
- [x] **O2 — BUG-05 + L-03** Seri/lot takipli üründe başlangıç stoğu ve seri adedi mutabakatı — karar (b): seri takipli ürün açılırken stok kadar seri numarası zorunlu, takipsiz ürüne seri reddedilir, mükerrer seri reddedilir, stok/satılmamış seri farkı ürün kartında ve seri ekranında gösterilir — kodlandı, commit edildi (548a897)
  - [ ] O2-ayrı iş: Belgelerde seri seçimi (fatura/irsaliye satırında seri seçilir, kesimde Satıldı, iptalde Mevcut, alışta yeni seri girilir)
  - [ ] O2-ayrı iş: Gerçek lot yapısı (lot no, son kullanma tarihi, lot bazında stok); şu an lot takibi yalnızca kartta işaret
- [x] **O3 — BUG-07** Müşteri formu ve girişte alan bazlı validasyon mesajları — kodlandı: müşteri formunda alan altı mesajlar ve ilk hatalı alana gitme, VKN/TCKN 10/11 hane kuralı (form ve sunucu, boş serbest; caride ülke alanı olmadığından herkese), giriş ekranında boş alan uyarıları; 636 test geçti, commit edildi (7eabcf2)
- [x] **O4 — L-05** EAN-13 öneki şirket ayarı + kalıcı barkod sayacı — kodlandı: isteğe bağlı GS1 öneki (firma ayarı, boşsa 20), firma+tür+önek başına kalıcı sayaç (silinen numara yeniden üretilmez), üretim POST ve product.create/update ister — commit edildi (a24524a)
- [x] **O5 — L-13** İstisna/tevkifat kodları sunucuda da doğrulansın — kodlandı: fatura satırı ve ürün kartında kod GİB listesinde olmalı; tevkifat oranı bilerek serbest; içe aktarılan alış faturaları denetlenmez; 638 test geçti, commit edildi (885947b)
  - [ ] O5-ayrı iş: İstisna grubunun fatura türüyle uyumu (ör. ihraç kayıtlı kodlar yalnızca ihraç kayıtlı faturada); GİB kuralları araştırılacak
- [x] **O6 — BUG-08** Hizmet türünde Başlangıç stoğu ve GTİP alanları kapansın — kodlandı: hizmet kartında başlangıç stoğu ve GTİP gizli, sunucu stoğu reddeder ve GTİP'i boşaltır — commit edildi (5a75907)

## Düşük

- [x] **D1** Türkçe karakter ve çeviri düzeltmeleri (menü, giriş, stok/seri modalları, PrimeVue İngilizce metinleri) — kodlandı: menü, giriş/kayıt, seri takibi ve hata sayfaları, PrimeVue Türkçe dil ayarı, tema paneli, alışta `Faturayı İşle` — commit edildi (e5e6083)
- [x] **D2** Ürün listesine Mevcut Stok sütunu — kodlandı: `Mevcut Stok` sütunu, eksi stok kırmızı, hizmette `—` — commit edildi (8a39f15)
- [x] **D3** Alış sekmesinden `Yeni Fatura` yönü Alış gelsin — K2 ile birlikte kodlandı, commit edildi (1ecfede)
- [x] **D4** Gerçek kişide Ad+Soyad'dan Ad/Unvan otomatik dolsun — kodlandı: unvan ad+soyadla aynı kaldığı sürece onları izler, elle yazılan korunur — commit edildi (9d0cbe0)
- [x] **D5** Boş tablolara bilgi metni — kodlandı: stok hareketleri, seri takibi, firma ve kiracı firmaları tabloları — commit edildi (2a536e1)
- [x] **D6** Konsol 404'leri (einvoice invoices/despatches, einvoice hesabı) — kodlandı: üç uç "henüz yok" için 204 döner — commit edildi (988256c)
- [x] **D8** Yılbaşı kenar durumu: dashboard yıl toplamı sınırı UTC gece yarısı; 31 Aralık 21:00–1 Ocak 03:00 UTC arası kesilen irsaliye önceki yıla sayılabilir — kodlandı: panel irsaliyeleri yıl ve ay toplamlarına Türkiye gününe göre giriyor — commit edildi (0d68d43)
- [x] **D9** İrsaliye domain kontrolü `ShipmentDate < DespatchDate.Date` UTC gününe göre; Türkiye saatiyle 00:00–03:00 arasında sevk tarihi bir gün önce görünebilir — kodlandı: sevk tarihi kontrolü Türkiye gününe göre — commit edildi (0d68d43)
- [x] **D7 — L-11** Birim tablosu pürüzleri (fiyat alanı `0,00`, birim silince barkod uyarısı) — kodlandı: yeni birim fiyatı çarpandan dolar, barkodlu birim silinirken onay — commit edildi (0ab8635)

## Etiket / barkod doğrulama (basıma geçmeden)

- [x] **E1 — L-09** SVG çıktılarını gerçek okuyucuyla tara — ZXing ile yazılımda okutuldu, deneme sayfası kullanıcı tarafından okutuldu: `docs/qa/barkod-deneme-sayfasi.html` — commit edildi (58db773)
- [x] **E2 — L-08** Code 39 desen tablosunu doğrula — 43 karakterin tamamı ZXing ile geri okundu, tablo doğru — commit edildi (58db773)
- [x] **E3 — L-07** Etiket yazdırma (boyut, toplu, fiyat/raf etiketi) — kodlandı: listeden toplu ve karttan etiket, fiyatlı raf etiketi, termal/A4 boyutları; gerçek baskı denenmedi — commit edildi (62bb216)
- [x] **E4 — L-04** Barkod okutma: irsaliye formu ve "Bulunamadı" mesajı elle denensin — okutma kutusu odağı kaybetmiyor, art arda okutmalar sırayla işleniyor; irsaliye ekranı ve gerçek okuyucu demoda denenecek — commit edildi (85d1462)
- [x] **E5 — L-06** "Diğer" barkod türü ve eski kayıtların doğrulaması — "Diğer" türünde GS1 uzunluğundaki değer için tür önerisi / kontrol hanesi uyarısı; eski kayıtlar dönüştürülmedi — commit edildi (85d1462)
- [x] **E6 — L-10** Ürün listesinde tüm barkodların görünümü — listede `+N` işareti, üzerine gelince tüm barkodlar birimleriyle — commit edildi (85d1462)

## Veri ve referans listeleri

- [-] **V1 — L-14** GİB birim listesi (~2.153) (eklenmeyecek: 55 birim yeterli, gereken kod çıktıkça eklenir)
- [ ] **V2 — L-15** Vergi daireleri (Eskişehir, malmüdürlükleri) — ertelendi: güvenilir kaynak yok; listede olmayan daire cari kartında elle yazılabiliyor
- [ ] **V3 — L-16** Elle denenmemiş arayüz akışları (vergi/istisna/tevkifat seçicileri, toplu ekranlar, kiracı yönetimi) — yerelde gezildi (kayıt oluşturulmadı); açık bulgular aşağıda
  - [x] KDV istisna listesi açılınca ekrandan taşıyor (1440 px ekranda 2668 px); tevkifat listesi de pencereden geniş — düzeltildi, commit edildi (83c8328)
  - [x] 1024 px genişlikte fatura kalem tablosunda Birim Fiyat / İsk. / KDV kutuları okunmuyor — düzeltildi, commit edildi (83c8328)
  - Denenemeyenler: toplu gönderim/PDF (gönderilebilir fatura ve entegratör gerekiyor), e-belge listeleri boş olduğu için satır işlemleri, kiracı askıya alma / plan / yönetici ekleme
- [-] **V4 — L-17** Ülke/banka/Incoterms listeleri (kullanıcı istemedi)

## Temizlik ve çalışma ağacı

- [ ] **T1 — L-12** Dev DB test verisi (`ui-222614693@test.local`, "Su 0,5 L"); demo ortamındaki QA verisi de karar bekliyor
- [ ] **T2** `.dockerignore` değişikliği (kullanıcının, commit'lere katılmadı)
- [x] **T3** Commit'ler `origin/feature/modular-monolith`'a push edildi; `main`'e birleştirilmedi

## Notlar

- Önerilen ilk tur: K1, K2, K3 (küçük, bağımsız, belge kesmeyi etkiliyor). K4 ayrı bir iş.
- QA ortamı: `demo-erp.aydogan-yazilim.com`.
- Modüller arası stok akışı olaylara taşındı (QA maddesi değil): Finance outbox → RabbitMQ → Inventory tüketicisi, `inventory.stock_documents` tekrar teslimi ve erken gelen iptali karşılar. Açık: tüketici 5 denemede başaramazsa mesaj `_error` kuyruğunda kalır; bu değişiklikten önce kesilen belgelerde "Stok hareketini tamamla" çalışmaz.
