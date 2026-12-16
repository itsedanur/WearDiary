# ADR-006: Finansal Hassasiyet (Decimal + Para Birimi İzolasyonu) ve UTC / Yerel Tarih Yönetimi

**Durum:** Kabul Edildi  
**Tarih:** 2026-12-14  

## Bağlam
Wardrobe Analytics toplam gardırop değeri, aylık harcama ve *cost per wear* hesaplar; Style Diary ve Outfit Planner ise global seyahat eden kullanıcıların yerel günlerine göre çalışır.

## Karar
1. **Finans:** Tüm fiyatlar veritabanında `numeric(12,2)`, C# tarafında `decimal` olarak saklanır; her fiyat yanında 3 harfli ISO 4217 `Currency` alanı zorunludur. Farklı para birimleri kur dönüşümü yapılmadan asla toplanmaz; analitik çıktısı para birimi başına ayrı kırılım (`totalsByCurrency`) döner.
2. **Tarih/Saat:** Veritabanında tüm zaman damgaları UTC (`timestamptz`) tutulur. `StyleDiaryEntry` ve `OutfitPlan` kayıtları ayrıca kullanıcının o anki yerel takvim gününü temsil eden `local_date` (`date`) ve `timezone_id` (`IANA`) saklar. Takvim ve günlük aramaları `local_date` üzerinden yapılır.
