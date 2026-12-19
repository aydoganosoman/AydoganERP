# AydoganERP — İkinci tur test notları (19.12.2026)

Ortam: `demo-erp.aydogan-yazilim.com`

Bu belge, ilk QA raporundan sonra yapılan değişiklikleri, verilen kararları ve bilinen sınırları anlatır. "Karar" satırları bilinçli tercihlerdir; hata olarak raporlanmasın.

## Teste başlamadan

- Demonun güncel sürümü çalıştırdığını doğrulayın.
- **Firma ayarlarında `Belgeler stoğu etkilesin` seçeneğini açın.** Daha önce açılmış firmalarda kapalı, yeni firmalarda açıktır. Kapalıyken belgeler stok hareketi oluşturmaz.
- Stok hareketi belge kesildikten sonra arka planda oluşur; ekranda birkaç saniye gecikmeli görünebilir.

## 1. Belge serisi ve faturalar

| Değişiklik | Beklenen |
|---|---|
| Bir belge türünde açılan ilk seri | Kendiliğinden `Varsayılan` olur; eksik seri mesajları ayrı ayrı gösterilir |
| Alış faturasında ürün arama, seçme, barkod okutma | Alış fiyatı ve alış KDV'si gelir |
| Alış sekmesinden `Yeni Fatura` | Yön "Alış" gelir; kesme düğmesi `Faturayı İşle` |
| Fatura/müşteri notu tarih ve saati | Türkiye saatine göre |
| Birim seçimi | Yalnızca ürünün kendi birimleri; birim değişince o birimin fiyatı gelir |
| İstisna ve tevkifat kodları | Sunucu yalnızca GİB listesindeki kodu kabul eder |

Kararlar:
- Yeni kiracıya otomatik belge serisi açılmaz; kiracı kendisi ekler.
- İrsaliye formunda seri seçici yok (ertelendi).
- Fatura yönü sonradan değiştirilirse satırlar değişmez, yalnızca uyarı çıkar.
- Elle yazılmış fiyat birim değişince korunur ve not düşülür.
- Tevkifat oranı elle değiştirilebilir.

## 2. Stok

| Değişiklik | Beklenen |
|---|---|
| Satış faturası, giden irsaliye | Stok düşer |
| Alış faturası | Stok artar |
| İade faturaları | Giden iade stoğu artırır, gelen iade azaltır |
| İptal (e-arşiv GİB iptali dahil) | Ters hareket oluşur |
| Kesilmiş belgede `Stok hareketini tamamla` | Eksik kalan hareket oluşturulur |
| Ürün açarken başlangıç stoğu | Açılış hareketi oluşur |
| Manuel stok hareketi | Yönü hareket türü belirler; yalnızca Düzeltme ve Transfer'de işaret yazılır |
| Hareket tarihi | Elle girilebilir; belgelerde belge tarihi kullanılır |
| Hizmet kartı | Başlangıç stoğu ve GTİP gizli; stok hareketi girilemez |
| Seri takipli ürün açma | Stok kadar seri numarası zorunlu; mükerrer seri reddedilir; takipsiz ürüne seri girilemez |
| Ürün listesi | `Mevcut Stok` sütunu var; eksi stok kırmızı, hizmette `—` |

Kararlar:
- Stok yetmese de belge kesilir, stok eksiye düşer ve uyarı gösterilir.
- Belgelerde seri numarası seçimi henüz yok.
- Lot takibi yalnızca karttaki bir işaret; lot numarası ve son kullanma tarihi yok.

## 3. Barkod ve etiket

| Değişiklik | Beklenen |
|---|---|
| EAN-13 üretimi | Firma ayarındaki GS1 öneki kullanılır, boşsa `20`; silinen numara yeniden üretilmez |
| Barkod okutma (fatura ve irsaliye) | Kutu odağı kaybetmez; aynı barkod art arda okutulunca miktar artar; bilinmeyen kodda "bulunamadı" mesajı |
| Etiket yazdırma | Listeden toplu veya ürün kartından; barkod etiketi ya da KDV dahil raf etiketi; termal 40×25, 50×30, 60×40 ve A4 3×8 |
| "Diğer" türünde 8/12/13/14 haneli değer | Tür önerisi ya da "kontrol hanesi tutmuyor" uyarısı |
| Birden çok barkodlu ürün | Listede `+N`; üzerine gelince tüm barkodlar |
| Yeni ek birim | Fiyat çarpandan dolar; barkodlu birim silinirken onay sorulur |

Kararlar:
- 40×25 raf etiketine barkod sığmadığı için yalnızca ad ve fiyat basılır.
- "Diğer" türü engellemez, yalnızca uyarır; eski kayıtlar dönüştürülmedi.

## 4. Müşteri, giriş, genel

- Müşteri formunda hata mesajı alanın altında çıkar ve ilk hatalı alana gider. VKN/TCKN 10 ya da 11 hane olmalı; boş bırakılabilir.
- Gerçek kişide Ad/Unvan, ad ve soyaddan dolar; elle yazılan unvan korunur.
- Giriş ekranında boş alan uyarıları var.
- Türkçe karakter ve çeviri hataları düzeltildi.
- Boş tablolarda bilgi metni gösterilir.
- Henüz kaydı olmayan e-belge sorguları konsolda artık 404 vermez.
- Panel toplamları ve irsaliye sevk tarihi kontrolü Türkiye gününe göre.
- İstisna/tevkifat listesi ekrandan taşmaz; dar ekranda kalem tablosunun kutuları okunur.

## 5. Özellikle denenmesi istenenler

Bunlar geliştirme sırasında gerçek koşullarda denenemedi:

1. İrsaliye ekranında gerçek okuyucuyla art arda barkod okutma.
2. Etiketleri gerçek yazıcıda basıp okutma (termal ve A4).
3. Toplu e-fatura gönderimi ve toplu PDF (entegratör bağlantısı gerekir).
4. Gelen fatura, gelen irsaliye ve gönderim listelerindeki satır işlemleri.
5. Kiracıyı askıya alma, plan değiştirme, yönetici ekleme.
6. `Belgeler stoğu etkilesin` açıkken fatura/irsaliye kes ve iptal et akışının uçtan uca kontrolü.

## 6. Bilinen sınırlar (yeniden raporlanmasın)

- Vergi dairesi listesinde Eskişehir ve malmüdürlükleri yok; ad elle yazılabilir, GİB kodu boş kalır.
- Birim listesi 55 kodla sınırlı.
- İstisna kodu grubunun fatura türüyle uyumu denetlenmiyor.
- E-fatura içe aktarımıyla gelen alış faturalarında ürün bağlantısı olmadığı için stok hareketi oluşmaz.
- Stok altyapısı değişmeden önce kesilmiş belgelerde `Stok hareketini tamamla` çalışmaz.
- Ülke, banka ve Incoterms listeleri kapsam dışı.

## Hata bildirirken

Ekran adresi, yapılan adımlar, beklenen ve görülen sonuç, varsa ekran görüntüsü ve belge numarası.
