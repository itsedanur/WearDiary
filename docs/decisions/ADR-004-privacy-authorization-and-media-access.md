# ADR-004: Çok Katmanlı Gizlilik Yetkilendirmesi, EXIF Temizliği ve Medya Erişimi

**Durum:** Kabul Edildi  
**Tarih:** 2026-12-14  

## Bağlam
Kullanıcıların özel gardıropları, satın alma fiyatları, kişisel stil günlükleri (konum ve etiketlenen kişiler dahil) hassas kişisel verilerdir. Object storage'a doğrudan public erişim açmak veya sadece frontend'de gizlemek ciddi gizlilik açığına yol açar.

## Karar
1. Tüm kaynaklar 4 seviyeli `Visibility` (`Private`, `FriendsOnly`, `FollowersOnly`, `Public`) taşır; `StyleDiaryEntry` ve `FavoriteCollection` varsayılan `Private` başlar.
2. Her okuma/yazma isteği `IResourceAuthorizationService` üzerinden sunucuda doğrulanır (Engel → Sahiplik → İlişki/Görünürlük → Alan Maskeleme).
3. Yüklenen tüm görseller sunucuda `ImageSharp` ile yeniden işlenerek EXIF/GPS konum verileri tamamen temizlenir.
4. Object storage container'ı `Private` tutulur; medya erişimi kısa ömürlü imzalı URL veya yetki kontrollü media proxy + `MediaAccessVersion` ile yönetilir. Gizlilik daraltıldığında versiyon artırılarak önceki erişimler geçersiz kılınır.
