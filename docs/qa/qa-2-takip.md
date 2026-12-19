# QA-2 Takip Listesi

Kaynak: AI QA raporu (19.12.2026): [qa-2-rapor-2026-12-19.md](qa-2-rapor-2026-12-19.md)

Durum: `[ ]` yapılmadı · `[~]` devam ediyor · `[x]` bitti · `[-]` yapılmayacak / ertelendi

## Kritik

- [x] **B1** Kesilen belgeler stok hareketi oluşturmuyor — kod hatası değil, gecikmeli teslim: olaylar 17:02:42 (TR) itibarıyla topluca gönderilmiş, hareketlerin tamamı beklenen miktar ve belge tarihiyle oluşmuş (demo ekranından doğrulandı). Neden: demoda test sırasında süren bağlantı sorunu; kullanıcı çözdü, bekleyen olaylar kayıpsız gönderildi
- [x] **B1-ek** Olay işlenemezse uygulama içinden kurtarma yolu yok: `Stok hareketini tamamla` kayıt yokken 200 dönüp hiçbir şey yapmıyor, ekran "birazdan oluşacak" demeye devam ediyor — kodlandı, commit edildi (dca8b4f)

## Küçük

- [x] **S1** `/settings/users`: kendi hesabında `Askıya al` — başka yönetici varsa ayrılabilmek bilinçli davranış (test var), engellenmedi; kendine özel güçlü onay uyarısı eklendi, commit edildi (dca8b4f)
- [x] **S2** Kesilmiş faturada "Fatura yönü değişti" uyarısı kalıyor — kodlandı, commit edildi (dca8b4f)
- [x] **S3** Stok hareketi Referans Belge ipucu: "siparis" → "sipariş" — kodlandı, commit edildi (dca8b4f)
- [x] **S4** Alıcı seçilince kayıtlı olmayan mükellef sorgusu konsola 404 yazıyor (D6'daki gibi 204 olabilir) — kodlandı, commit edildi (dca8b4f)

## İzlenecek

- [ ] **I1** `EAR2026000000001/2` gönderiminde "numara daha önce kullanılmış" — entegratör test ortamında numara çakışması olabilir, doğrulanmadı
  - `Ayarlar > Belge Serileri`'ne `Sıradaki numarayı ayarla` eklendi; numarası dolu seride ileri alınarak denenebilir (demoda doğrulanmadı).

## Denenemeyenler

- İade ve iptal stok yönleri, ters hareket, eksi stok gösterimi (B1 sırasında denenemedi, artık denenebilir)
- Gelen kutusu satır işlemleri, toplu PDF (entegratör yok), gerçek yazıcı ve okuyucu
