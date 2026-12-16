# WearDiary — Test Stratejisi (Testing Strategy)

**Sürüm:** 1.0 (Phase 0 Baseline)  
**Tarih:** 2026-12-14

---

## 1. Backend Test Piramidi (.NET 10)

| Test Projesi | Araçlar | Kapsam |
| --- | --- | --- |
| `WearDiary.Domain.Tests` | `xUnit` | Domain value object'leri (`CurrencyCode`), entity domain event yaşam döngüsü, `DomainException` |
| `WearDiary.Application.Tests` | `xUnit`, `NetArchTest.Rules` | Handler/Validator unit testleri ve Clean Architecture bağımlılık sınırı testleri |
| `WearDiary.Infrastructure.Tests` | `xUnit`, `Testcontainers.PostgreSQL` (`postgres:18-alpine`) | Gerçek PostgreSQL 18 bağlantısı ve EF Core Npgsql doğrulaması (SQLite kullanılmaz) |
| `WearDiary.Api.IntegrationTests` | `WebApplicationFactory<Program>`, `Testcontainers.PostgreSQL` | `/health/live`, `/health/ready`, `/api/v1/system/version`, OpenAPI ortam kilidi ve RFC 7807 `ProblemDetails` gizlilik maskelemesi |

---

## 2. Mobil Test Piramidi (Expo / React Native)

| Test Dosyası | Araçlar | Kapsam |
| --- | --- | --- |
| `tests/components.test.tsx` | `Jest`, `React Native Testing Library` | `AppButton`, `AppInput`, tüm 6 ekran durumu (`Loading/Empty/Error/Offline/PermissionDenied/Success`) |
| `tests/i18n.test.ts` | `Jest`, `i18next` | TR/EN sözlük anahtar eşitliği, desteklenmeyen dilde `en` fallback, runtime dil değişimi, locale tarih/para formatlama |
| `tests/navigation.test.tsx` | `Jest`, `RNTL`, `TanStack Query` | Home/Wardrobe/Social/Profile ekran smoke testleri ve `CreateHubSheet` aksiyonları |
| `tests/apiClient.test.ts` | `Jest` | RFC 7807 `ProblemDetails` ayrıştırma, HTTP hata kodları ve `AbortSignal` iptal davranışı |

---

## 3. Zorunlu Güvenlik ve Tutarlılık Test Matrisi (Bölüm 20)

Her PR ve faz çıkışında aşağıdaki kritik senaryoların **otomatik testlerle** doğrulandığı kanıtlanmadan faz kapatılamaz:

1. **Gizli Gardırop İzolasyonu:** Başka bir kullanıcının `Private` gardırobuna, `StyleDiary` kaydına veya kıyafet `PurchasePrice` alanına erişim denemesinin `403/404` veya alan maskelemesiyle reddedilmesi.
2. **Mükerrer Arkadaşlık İsteği Engeli:** Aynı iki kullanıcı arasında bekleyen veya kabul edilmiş arkadaşlık varken ters/aynı yönde ikinci isteğin veritabanı kısıtı + iş kuralıyla engellenmesi.
3. **Engellenen Kullanıcı İzolasyonu:** `UserBlock` sonrası profil, arama, feed, yorum, arkadaş gardırobu ve medya erişiminin çift taraflı engellenmesi.
4. **Beğeni & Favori Tekilliği:** Paralel/tekrarlı beğeni ve koleksiyon ekleme isteklerinde mükerrer satır oluşmaması ve sayaçların tutarlı kalması.
5. **Silinen / Gizlenen İçerik Erişimsizliği:** Silinen veya `Private`'a çekilen kıyafet/kombin/gönderinin feed'den, koleksiyon görünümünden ve yetkili medya erişiminden anında düşmesi.
6. **Günlük Kaydı & Kıyafet İlişkisi:** `StyleDiaryEntry` oluşturma/güncelleme/silme sonrası `ClothingItem.WearCount` ve `LastWornAtUtc` değerlerinin doğru güncellenmesi; `OutfitPlan.MarkAsWorn` tekrarında mükerrer günlük oluşmaması.
7. **Token Expiration & Refresh Rotation:** Süresi dolmuş access token'ın 401 dönmesi, refresh token'ın tek seferlik çalışması ve iptal edilen refresh token tekrar kullanıldığında tüm token ailesinin iptal edilmesi (reuse detection).
8. **Fotoğraf Yükleme Hataları & EXIF Temizliği:** Desteklenmeyen MIME tipi, bozuk dosya, boyut aşımı (`>10MB`) senaryolarında anlamlı 400/413 dönülmesi; geçerli JPEG'deki GPS EXIF verisinin yükleme sonrası tamamen silinmiş olması.

---

## 4. Kalite Kapıları (CI Gate)

- **Backend:** `dotnet build --warnaserror` + `dotnet test` (%100 geçiş)
- **Mobile:** `tsc --noEmit` (strict mode, 0 hata) + `eslint` + `jest` (%100 geçiş)
- Hiçbir test atlanarak (`Skip` / gevşetilmiş assertion) başarılı raporlanamaz.

## Phase 2 kontrolleri

- Backend dizininde `dotnet build -c Release` ardından `dotnet test -c Release --no-build`. Testcontainers için Docker erişimi gerekir. AccountTests ilk açılışta migration’ı izole PostgreSQL 18 konteynerine uygular. Ortak geliştirme veritabanını testler için kullanma.
- Mobil dizininde `npm run typecheck`, `npm run lint`, `npm test -- --runInBand`, `npm run doctor`. Session ve account testleri dönen token çiftinin saklanması, paralel yenileme, ağ kaybı, çıkış, izinler ve onboarding kaydını kontrol eder.
- E-posta teslimini yerel Mailpit, görsel işlemlerini Azurite ve yalnızca sentetik hesap verileriyle dene. Kodları ve oturum bilgilerini ekran görüntülerinden çıkar. Gerçek OAuth için uygun geliştirici yapılandırmasıyla ayrı bir Development Build gerekir.
- [Sonuçlar ve eksik testler](PHASE2.md)
