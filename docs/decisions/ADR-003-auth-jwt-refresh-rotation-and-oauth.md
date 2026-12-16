# ADR-003: JWT Access Token + Refresh Token Rotation ve OAuth Doğrulaması

**Durum:** Kabul Edildi  
**Tarih:** 2026-12-14  

## Bağlam
Mobil uygulamada kullanıcı oturumlarının hem uzun süre kesintisiz kalması hem de token çalınmasına karşı korunması gerekmektedir.

## Karar
1. Access token süresi **15 dakika**, refresh token süresi **30 gün** olarak belirlenir.
2. Refresh token veritabanında ham haliyle değil **SHA-256 hash** olarak, `family_id` ve `replaced_by_token_id` ile saklanır.
3. Her yenilemede eski refresh token iptal edilip yenisi verilir (Rotation). İptal edilmiş bir refresh token tekrar sunulursa tüm `family_id` token'ları iptal edilir (Reuse Detection).
4. Google ve Apple OAuth girişlerinde istemci tarafından gelen `id_token`/`identityToken` sunucu tarafında sağlayıcının public JWKS anahtarlarıyla doğrulanır.
5. Mobil tarafta tüm token'lar yalnızca `expo-secure-store` içinde saklanır.
