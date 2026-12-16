# WearDiary — Güvenlik Mimarisi (Security)

**Sürüm:** 1.0 (Phase 0 Baseline)  
**Tarih:** 2026-12-14

---

## 1. Kimlik Doğrulama ve Oturum Güvenliği

### 1.1 JWT Access Token + Refresh Token Rotation
- **Access Token:** Kısa ömürlü (`15 dakika`), imzalı JWT (`HS256` veya production'da asymmetric `RS256/ES256`), yalnızca `sub` (UserId), `jti`, `role` ve `token_version` claim'lerini içerir. Hassas PII (e-posta, doğum tarihi, adres) token gövdesinde taşınmaz.
- **Refresh Token Rotation:**
  - Uzun ömürlü (`30 gün`), kriptografik rastgele (`256-bit`), veritabanında **yalnızca SHA-256 hash** olarak saklanır.
  - Her `/auth/refresh` çağrısında eski token `revoked_at` ile işaretlenir ve aynı `family_id` altında yeni bir refresh token üretilir.
  - **Reuse Detection (Tekrar Kullanım Tespiti):** İptal edilmiş bir refresh token tekrar sunulursa (çalınma şüphesi), o `family_id` altındaki tüm aktif token'lar anında iptal edilir ve güvenlik uyarısı loglanır.
- **Mobil Depolama:** Access ve refresh token'lar yalnızca `expo-secure-store` (iOS Keychain / Android EncryptedSharedPreferences + Keystore) içinde saklanır; `AsyncStorage` kesinlikle kullanılmaz.

### 1.2 OAuth (Google & Apple Sign-In)
- Mobil istemci platforma özgü güvenli akışı kullanır (`expo-apple-authentication` iOS için native ASAuthorizationController; Google Sign-In PKCE / native ID token).
- Backend sunucusu, gelen `id_token` / `identityToken` imzasını Google/Apple public JWKS anahtarları, `iss`, `aud` (uygulama client ID'si) ve `exp` alanlarıyla doğrular. E-posta doğrulaması sağlayıcı tarafından onaylıysa hesap bağlanır veya oluşturulur.

---

## 2. Sunucu Tarafı Yetkilendirme (Authorization)

- **Zero Trust İstemci Prensibi:** Mobil UI butonları gizlese dahi tüm okuma/yazma endpoint'leri `IResourceAuthorizationService` üzerinden doğrulanır.
- **Doğrulama Sırası (Her Kaynak İsteğinde):**
  1. Kullanıcı kimliği (`Active` ve `Deleted` değil)
  2. İki kullanıcı arasında `UserBlock` var mı? (Varsa `404 Not Found` veya `403 Forbidden` — varlık sızıntısı önlenir)
  3. Kaynak sahibi mi? (Düzenleme/silme sadece sahip)
  4. Görünürlük seviyesi (`Private`, `FriendsOnly`, `FollowersOnly`, `Public`) izleyici ilişkisiyle uyuşuyor mu?
  5. Alan bazlı filtreleme (ör. başkasının `ClothingItem` yanıtından `PurchasePrice`, `PurchaseDate` ve `Currency` otomatik maskelenir/çıkarılır).

---

## 3. Medya Güvenliği ve EXIF Temizliği

- **Dosya Doğrulama:** Yalnızca izin verilen MIME/magic-byte formatları (`image/jpeg`, `image/png`, `image/webp`, `image/heic`), maksimum dosya boyutu (örn. `10 MB`) ve boyut sınırları kontrol edilir.
- **EXIF / GPS Konum Temizliği:** Yüklenen tüm fotoğraflar sunucu tarafında `ImageSharp` ile yeniden encode edilerek tüm EXIF, IPTC, XMP ve GPS koordinat meta verileri **kalıcı olarak silinir**; yalnızca piksel yönü (`AutoOrient`) uygulanır.
- **Depolama Erişim Kontrolü:** Object storage bucket'ı `Public Read` olarak açılmaz. Görsellere erişim:
  - Yetki kontrollü media proxy veya kısa ömürlü imzalı SAS URL (5–15 dk) + `UserPrivacySettings.MediaAccessVersion` doğrulaması ile yapılır.
  - Gizlilik kısıtlandığında eski URL'ler geçerliliğini yitirir.

---

## 4. API Koruması, Rate Limiting ve Spam Önleme

- ASP.NET Core yerleşik `RateLimiter` middleware'i (partition key: IP + authenticated `UserId`):
  - `/auth/login`, `/auth/register`, `/auth/forgot-password`: sıkı sabit/sliding window (örn. dakikada 5-10 istek/IP)
  - `/posts`, `/comments`, `/friends/requests`, `/reports`: kullanıcı başına anti-spam limitleri
  - `/media/upload`: kullanıcı başına saatlik yükleme kotası
- **Input Sanitization & Validation:** Tüm DTO'lar `FluentValidation` ile sınırlandırılır (max uzunluk, enum beyaz listesi, URL şema kontrolü).
- **Güvenlik Başlıkları & Transport:** Production'da zorunlu HTTPS/TLS 1.2+, HSTS, `X-Content-Type-Options: nosniff`.

---

## 5. Gizli Bilgiler (Secrets) ve Ortam Ayrımı

- **Hiçbir secret** (JWT signing key, DB password, OAuth client secret, Azure Storage connection string, Sentry DSN) kaynak kodda veya git geçmişinde bulunamaz.
- **Development:** Yerel `.env` (gitignored) + `.NET User Secrets`.
- **Staging & Production:** Azure Key Vault + GitHub Actions Encrypted Secrets.
- **Structured Logging (Serilog):** Parolalar, token'lar, e-posta/IP ham değerleri ve kişisel günlük notları loglara yazılmaz; yalnızca `UserId` hash/GUID ve `TraceId` kaydedilir.

## Phase 2 işletim notları

Kimlik çağrıları IP ve işlem başına dakikada 10, diğer üye işlemleri kullanıcı başına dakikada 100 istek ile sınırlanır. Sayaçlar süreç içindedir. Ters proxy veya ağ geçidi arkasında güvenilir istemci IP çözümlemeyi ve çoklu instance sınırlarını ayrıca doğrula. Kimlik, depolama ve e-posta sırlarını yalnızca güvenli ortam yapılandırmasıyla sağla. Geliştirme anahtarı, CORS, Mailpit ve silme kuyruğunun sınırları [Phase 2 raporunda](PHASE2.md) yer alır.
