# ADR-005: Outfit Studio Canvas Şeması ve Görsel Dışa Aktarma

**Durum:** Kabul Edildi  
**Tarih:** 2026-12-14  

## Bağlam
Kullanıcılar gardırop parçalarını canvas üzerinde sürükleyip boyutlandırarak, döndürerek, katman sırası ve arka plan seçerek kombin oluşturacak ve daha sonra aynı kombini açıp düzenleyebilecek.

## Karar
1. Kombin düzeni PostgreSQL `outfits.layout_data` (`jsonb`) alanında normalize edilmiş koordinatlarla (`0..1` göreceli x/y, `scale`, `rotationDeg`, `zIndex`, `flipX`, `clothingItemId`, `canvasAspectRatio`) saklanır; böylece farklı ekran boyutlu cihazlarda düzen bozulmaz.
2. İlişkisel sorgular ("bu kıyafet hangi kombinlerde kullanılıyor") için `outfit_items` köprü tablosu eşzamanlı güncellenir.
3. Canvas içinde 60fps akıcılık için `ThumbnailUrl`, dışa aktarma (`Export`) sırasında ise yüksek çözünürlüklü render/görüntü kullanılır.
4. Dışa aktarma görseli kullanıcı seçerse cihaz galerisine/paylaşım menüsüne kaydedilir ve varsa önizleme (`preview_image_url`) güncellenir.
