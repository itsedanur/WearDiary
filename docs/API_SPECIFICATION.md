# WearDiary — API Spesifikasyonu (v1 Taslağı)

**Temel URL:** `/api/v1`  
**Kimlik Doğrulama:** `Authorization: Bearer <jwt_access_token>`  
**Hata Formatı:** `application/problem+json` (RFC 7807 `ProblemDetails`, `traceId` dahil)  
**Dokümantasyon:** OpenAPI 3.1 (`/openapi/v1.json`) + Scalar / Swagger UI (yalnızca Dev/Staging)

---

## 1. Genel Konvansiyonlar

- **Sayfalama:** Liste endpoint'leri `?cursor=<token>&limit=20` (feed/sosyal akış) veya `?page=1&pageSize=20` (gardırop/analitik tabloları) kullanır; maksimum sayfa boyutu `50` ile sınırlıdır.
- **Zaman & Yerelleştirme:** Tüm istek/yanıt timestamp'leri ISO-8601 UTC (`2026-12-14T19:48:00Z`) formatındadır. Mobil istemci `Accept-Language: tr|en` ve `X-Timezone: Europe/Istanbul` header'larını gönderir.
- **Idempotency:** Kritik mutasyonlarda (ör. `POST /planner/{id}/mark-worn`) isteğe bağlı `Idempotency-Key` ve sunucu tarafında durum kilidi uygulanır.

---

## 2. Endpoint Kataloğu

### 2.1 Auth (`/api/v1/auth`)
| Method | Path | Açıklama | Auth |
| --- | --- | --- | --- |
| `POST` | `/auth/register` | E-posta, şifre, ad/soyad, kullanıcı adı ve onaylarla kayıt | Public (Rate-limited) |
| `POST` | `/auth/login` | E-posta/kullanıcı adı + şifre ile giriş | Public (Rate-limited) |
| `POST` | `/auth/refresh` | Refresh token rotation (reuse detection ile) | Public (Refresh Token) |
| `POST` | `/auth/logout` | Mevcut refresh token ailesini iptal eder | Bearer |
| `POST` | `/auth/logout-all` | Kullanıcının tüm cihaz oturumlarını iptal eder | Bearer |
| `POST` | `/auth/verify-email` | Tek kullanımlık e-posta doğrulama token'ı onayı | Public |
| `POST` | `/auth/resend-verification` | Cooldown + enumeration korumalı doğrulama e-postası | Public (Rate-limited) |
| `POST` | `/auth/forgot-password` | Şifre sıfırlama e-postası tetikler (enumeration korumalı) | Public (Rate-limited) |
| `POST` | `/auth/reset-password` | Tek kullanımlık token ile yeni şifre ve tüm oturum iptali | Public |
| `POST` | `/auth/google` | Google ID token doğrulama ve giriş/kayıt | Public |
| `POST` | `/auth/apple` | Apple identity token doğrulama ve giriş/kayıt | Public |

### 2.2 Users, Profile, Onboarding, Settings, Privacy, Blocking & Account (`/api/v1/users`)
| Method | Path | Açıklama | Auth |
| --- | --- | --- | --- |
| `GET` | `/users/me` | Kendi profil, ayarlar, gizlilik, onboarding ve durum bilgisi | Bearer |
| `PATCH` | `/users/me` | Profil alanlarını (displayName, bio, city, username vb.) güncelleme | Bearer |
| `GET` | `/users/{username}` | Kullanıcı profili (central authorization + engel kontrolü) | Bearer |
| `POST` | `/users/me/avatar` | Avatar yükleme (boyut, magic byte, EXIF/GPS temizliği, thumbnail) | Bearer |
| `DELETE` | `/users/me/avatar` | Avatar ve storage medyalarını silme | Bearer |
| `GET` | `/users/username-availability?username=` | Kullanıcı adı uygunluk kontrolü | Bearer |
| `GET` | `/users/me/onboarding` | Mevcut onboarding adım ve seçimlerini okuma | Bearer |
| `PATCH` | `/users/me/onboarding` | Onboarding adım verilerini kısmi kaydetme | Bearer |
| `POST` | `/users/me/onboarding/complete` | Onboarding tamamlama | Bearer |
| `GET` / `PATCH` | `/users/me/settings` | Dil (`tr`/`en`) ve timezone tercihleri | Bearer |
| `GET` / `PATCH` | `/users/me/privacy` | 4 seviyeli görünürlük tercihleri (default-deny) | Bearer |
| `GET` | `/users/me/blocked-users` | Engellenen kullanıcıları listeleme | Bearer |
| `POST` | `/users/{id}/block` | Kullanıcı engelleme (self-block & duplicate korumalı) | Bearer |
| `DELETE` | `/users/{id}/block` | Engeli kaldırma | Bearer |
| `POST` | `/users/me/change-password` | Mevcut şifre doğrulaması ile şifre değiştirme | Bearer |
| `DELETE` | `/users/me` | Re-authentication + açık onay ile kalıcı hesap/veri silme | Bearer |
| `GET` | `/users/{id}/avatar/media` | Yetki ve `MediaAccessVersion` kontrollü private avatar erişimi | Bearer |
| `GET` | `/account/export` | Kendi profil, tercih, engel ve izinlerinin JSON çıktısı | Bearer |

#### Phase 2 sözleşme notları

- Kayıt isteği `email`, `password`, `firstName`, `username`, `acceptedTermsOfService` ve `acceptedPrivacyNotice` içerir. Soyad, dil, IANA bölgesi ve pazarlama izni isteğe bağlıdır. Yeni kayıt ve mevcut e-posta için 202, dolu kullanıcı adı için 409 döner. Girişte `emailOrUsername` kullanılır.
- Giriş ve yenileme yanıtları `accessToken`, `refreshToken`, `expiresInSeconds` ve `user` içerir. Çıkış isteğinde `refreshToken` gönderilir. Doğrulamada `token`, sıfırlamada ayrıca `newPassword` gerekir.
- Avatar gövdesi doğrudan JPEG veya PNG baytlarıdır. Content-Length gereklidir. Okumada dönen göreli adres, sürüm parametresi ve Bearer birlikte kullanılır. `kind=thumbnail` küçük görseli seçer.
- Görünürlük değerleri 0 Private, 1 FriendsOnly, 2 FollowersOnly, 3 Public. Onboarding değerleri 0–5. Son ekranı açmak tamamlanma sayılmaz. Tamamlama isteği ayrı gönderilir.
- Hesap silme gövdesinde `confirmationText` değeri `DELETE` ve `currentPassword` beklenir. Harici hesaplarda parola yerine `provider` (Google 1, Apple 2), `idToken` ve Apple için `rawNonce` gerekir. Başarılı yanıt silme isteğinin kimliğini içerir.
- Uygulama hataları ProblemDetails biçimindedir. İstemci `code` ve `errors` alanlarını, bunlar yoksa HTTP durumunu kullanır. Canlı işlem listesi geliştirmede [OpenAPI](http://localhost:5080/openapi/v1.json) üzerinden okunabilir.

### 2.3 Media Upload & Authorized Access (`/api/v1/media`)
| Method | Path | Açıklama | Auth |
| --- | --- | --- | --- |
| `POST` | `/media/upload` | Multipart görsel yükleme: sunucuda doğrulama, EXIF/GPS silme, thumbnail üretme | Bearer |
| `GET` | `/media/{mediaId}` | Yetki kontrollü medya erişimi (veya kısa ömürlü imzalı URL yönlendirmesi) | Bearer |

### 2.4 Digital Wardrobe (`/api/v1/wardrobe/items`)
| Method | Path | Açıklama | Auth |
| --- | --- | --- | --- |
| `GET` | `/wardrobe/items` | Kendi gardırobunu listeleme (`category`, `brand`, `color`, `season`, `style`, `status`, `q` filtreleri) | Bearer |
| `POST` | `/wardrobe/items` | Yeni kıyafet ekleme | Bearer |
| `GET` | `/wardrobe/items/{id}` | Kıyafet detayı (`wearCount`, `lastWornAtUtc`, ilişkili kombinler) | Bearer (Owner / Yetkili Arkadaş) |
| `PATCH` | `/wardrobe/items/{id}` | Kıyafet güncelleme (durum değişikliği dahil) | Bearer (Owner only) |
| `DELETE` | `/wardrobe/items/{id}` | Kıyafet silme | Bearer (Owner only) |
| `GET` | `/users/{username}/wardrobe/items` | Arkadaş gardırobunu kategorilere göre salt-okunur görüntüleme | Bearer (Friend + Visibility) |

### 2.5 Outfit Studio (`/api/v1/outfits`)
| Method | Path | Açıklama | Auth |
| --- | --- | --- | --- |
| `GET` | `/outfits` | Kendi kombinlerini listeleme (`season`, `category`, `eventType`, `tag`) | Bearer |
| `POST` | `/outfits` | Canvas `layoutData` ve meta verilerle kombin oluşturma | Bearer |
| `GET` | `/outfits/{id}` | Kombin detayı ve canvas `layoutData` | Bearer (Owner / Authorized Viewer) |
| `PUT` | `/outfits/{id}` | Kombini ve canvas düzenini güncelleme | Bearer (Owner only) |
| `POST` | `/outfits/{id}/duplicate` | Kombini yeni bağımsız taslak olarak kopyalama | Bearer (Owner only) |
| `POST` | `/outfits/{id}/export` | Dışa aktarma görsel kaydı/yüksek çözünürlüklü render üretimi | Bearer (Owner only) |
| `DELETE` | `/outfits/{id}` | Kombini silme | Bearer (Owner only) |
| `GET` | `/users/{username}/outfits` | Arkadaş/kullanıcı kombinlerini listeleme (izinli görünürlük) | Bearer |

### 2.6 Style Diary & Outfit Planner (`/api/v1/diary`, `/api/v1/planner`)
| Method | Path | Açıklama | Auth |
| --- | --- | --- | --- |
| `GET` | `/diary/entries` | Takvim/haftalık/liste görünümü (`fromDate`, `toDate`, `q`, `person`, `location`, `event`, `clothingItemId`) | Bearer (Owner only) |
| `POST` | `/diary/entries` | Günlük kaydı ekleme (aynı güne birden fazla kayıt destekli) | Bearer |
| `GET` | `/diary/entries/{id}` | Günlük kaydı detayı | Bearer (Owner only) |
| `PATCH` | `/diary/entries/{id}` | Günlük kaydını güncelleme | Bearer (Owner only) |
| `DELETE` | `/diary/entries/{id}` | Günlük kaydını silme (giyilme sayılarını yeniden hesaplar) | Bearer (Owner only) |
| `GET` | `/planner/plans` | Planlanan kombinler (`fromDate`, `toDate`, `status`) | Bearer |
| `POST` | `/planner/plans` | Gelecek gün/etkinlik için kombin planlama | Bearer |
| `PATCH` | `/planner/plans/{id}` | Planı/kombini/hatırlatıcıyı güncelleme | Bearer (Owner only) |
| `POST` | `/planner/plans/{id}/mark-worn` | Planı idempotent olarak "giyildi" işaretler ve `StyleDiaryEntry` üretir | Bearer (Owner only) |
| `DELETE` | `/planner/plans/{id}` | Planı silme/iptal etme | Bearer (Owner only) |

### 2.7 Social Wardrobe, Friends, Follows, Feed & Collections
| Method | Path | Açıklama | Auth |
| --- | --- | --- | --- |
| `POST` | `/friends/requests` | Arkadaşlık isteği gönderme | Bearer |
| `GET` | `/friends/requests?direction=incoming\|outgoing` | Gelen/giden arkadaşlık istekleri | Bearer |
| `POST` | `/friends/requests/{id}/accept` | İsteği kabul etme | Bearer |
| `POST` | `/friends/requests/{id}/decline` | İsteği reddetme | Bearer |
| `DELETE` | `/friends/requests/{id}` | Gönderilen isteği geri çekme | Bearer |
| `GET` | `/friends` | Arkadaş listesi | Bearer |
| `DELETE` | `/friends/{userId}` | Arkadaşlıktan çıkarma | Bearer |
| `POST` | `/users/{userId}/follow` | Tek yönlü takip etme | Bearer |
| `DELETE` | `/users/{userId}/follow` | Takibi bırakma | Bearer |
| `GET` | `/feed` | Kronolojik sosyal akış (arkadaşlar + takip edilenler + izinli public) | Bearer |
| `POST` | `/posts` | Sosyal gönderi paylaşımı | Bearer |
| `GET` | `/posts/{id}` | Gönderi detayı | Bearer (Visibility + Block) |
| `DELETE` | `/posts/{id}` | Kendi gönderisini silme | Bearer |
| `GET` | `/posts/{id}/comments` | Gönderi yorumları | Bearer |
| `POST` | `/posts/{id}/comments` | Yorum ekleme | Bearer (Rate-limited) |
| `DELETE` | `/comments/{id}` | Kendi yorumunu veya gönderi sahibinin moderasyon silmesi | Bearer |
| `PUT` | `/likes` | Beğeni ekleme (idempotent: `targetType`, `targetId`) | Bearer |
| `DELETE` | `/likes` | Beğeniyi kaldırma | Bearer |
| `GET` | `/collections` | Favori koleksiyonlarını listeleme | Bearer |
| `POST` | `/collections` | Yeni koleksiyon oluşturma (varsayılan `Private`) | Bearer |
| `PATCH` | `/collections/{id}` | Koleksiyon adı/görünürlük güncelleme | Bearer |
| `DELETE` | `/collections/{id}` | Koleksiyon silme | Bearer |
| `POST` | `/collections/{id}/items` | Koleksiyona gönderi/kombin/kıyafet kaydetme | Bearer |
| `DELETE` | `/collections/{id}/items/{itemId}` | Koleksiyondan çıkarma | Bearer |

### 2.8 Safety, Moderation, Notifications & Analytics
| Method | Path | Açıklama | Auth |
| --- | --- | --- | --- |
| `POST` | `/blocks/{userId}` | Kullanıcı engelleme | Bearer |
| `DELETE` | `/blocks/{userId}` | Engeli kaldırma | Bearer |
| `GET` | `/blocks` | Engellenen kullanıcılar listesi | Bearer |
| `POST` | `/reports` | Kullanıcı, gönderi veya yorum raporlama | Bearer |
| `GET` | `/admin/moderation/reports` | Admin moderasyon kuyruğu | Admin Role |
| `POST` | `/admin/moderation/reports/{id}/resolve` | Admin moderasyon kararı (gizle/sil/reddet/hesap askıya al) | Admin Role |
| `GET` | `/notifications` | Uygulama içi bildirim listesi | Bearer |
| `POST` | `/notifications/{id}/read` | Bildirimi okundu işaretleme | Bearer |
| `GET` / `PUT` | `/me/notification-preferences` | 8 bildirim türü tercihi | Bearer |
| `PUT` | `/me/push-devices` | Expo push token kaydı | Bearer |
| `GET` | `/analytics/wardrobe` | Gardırop analitik özeti (`decimal`, para birimi gruplu) | Bearer |
| `GET` | `/health/live` & `/health/ready` | Liveness ve PostgreSQL/Storage readiness kontrolü | Internal/Public |
