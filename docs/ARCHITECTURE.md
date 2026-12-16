# WearDiary — Sistem Mimarisi (Architecture)

**Sürüm:** 1.0 (Phase 0 Baseline)  
**Tarih:** 2026-12-14

---

## 1. Üst Düzey Sistem Mimarisi

WearDiary, mobil istemci ile tek bir dağıtım birimi olarak çalışan **Modular Monolith** backend servisi etrafında tasarlanmıştır. Başlangıç aşamasında gereksiz microservice dağıtık işlem karmaşıklığından kaçınılır; bunun yerine modüller kod seviyesinde net sınırlarla (`Auth`, `Users`, `Wardrobe`, `OutfitStudio`, `DiaryPlanner`, `Social`, `Moderation`, `Notifications`, `Analytics`, `AiAbstractions`) ayrıştırılır.

```mermaid
flowchart LR
    Mobile["Mobile App (iOS & Android)\nExpo SDK 58 / RN 0.88 / TS Strict"]
    Gateway["ASP.NET Core 10 LTS API\n(Modular Monolith)"]
    PG[("PostgreSQL 18\n(EF Core 10 + Npgsql 10)")]
    Blob["Object Storage\n(Azure Blob / Azurite Local)"]
    Push["Expo Push Service"]
    OAuth["Google / Apple OAuth"]
    Sentry["Sentry (Mobile & API)"]
    FutureRedis["Redis (İhtiyaçta:\nICacheService)"]
    FutureAI["AI Providers\n(IAiStylistService)"]

    Mobile -->|"HTTPS REST JSON + JWT"| Gateway
    Mobile -->|"Presigned / Authorized Media"| Blob
    Mobile -->|"Crash & Perf"| Sentry
    Gateway -->|"EF Core / SQL"| PG
    Gateway -->|"Upload / Delete / Sign"| Blob
    Gateway -->|"Token Verify"| OAuth
    Gateway -->|"Push Notifications"| Push
    Gateway -->|"Structured Logs & Traces"| Sentry
    Gateway -.->|"Post-MVP / Scale"| FutureRedis
    Gateway -.->|"Post-MVP Abstraction"| FutureAI
```

---

## 2. Teknoloji Yığını ve Sürüm Sabitleme Politikası

Tüm bağımlılıklar birbiriyle uyumlu, güncel ve kararlı sürümlere sabitlenir (`.NET` için `Directory.Packages.props` + `global.json`; `Mobile` için `package.json` exact pin + `package-lock.json`).

### 2.1 Mobil Yığın (Expo SDK 58 Uyumluluk Tablosu Esaslı)

| Paket / Araç | Sabitlenen Hedef Sürüm | Gerekçe |
| --- | --- | --- |
| **Expo SDK** | `58.1.3` | iOS/Android modern native API desteği, Expo Router ve prebuilt modül hızı |
| **React Native / React** | `0.88.2` / `19.3.0` | Expo SDK 58 `bundledNativeModules.json` ile eşleşen resmi kararlı çekirdek ve Strict TypeScript API |
| **TypeScript** | `5.x` (`strict: true`) | Katı tip güvenliği, derleme zamanı hata yakalama |
| **Expo Router** | `~58.1.0` | Dosya tabanlı tip-güvenli navigasyon, deep link (şifre sıfırlama/paylaşım) uyumu |
| **TanStack Query** | `5.108.7` | Sunucu durumu önbellekleme, optimistic update, offline/retry yönetimi |
| **Zustand** | `5.1.0` | Hafif istemci/UI state yönetimi (yalnızca global client state) |
| **React Hook Form + Zod** | `7.93.0` + `4.6.7` | Yüksek performanslı form yönetimi ve şema bazlı tip-güvenli doğrulama |
| **Reanimated + Gesture Handler** | `4.7.1` + `~3.3.0` | Expo SDK 58 uyumluluk tablosuna göre doğrulanmış UI thread animasyonları |
| **Expo SecureStore** | `~58.0.4` | Access/refresh token gibi hassas verilerin Keychain/Keystore şifreli saklanması |
| **i18next + react-i18next** | `27.2.12` + `18.0.3` | İlk günden TR/EN tam çoklu dil ve çoğul/yerel biçimlendirme desteği |

### 2.2 Backend & Altyapı Yığını

| Paket / Araç | Sabitlenen Hedef Sürüm | Gerekçe |
| --- | --- | --- |
| **.NET / ASP.NET Core** | `.NET 10.0` (SDK `10.0.405` LTS) | 2028 sonuna kadar resmi LTS desteği; high-throughput API ve yerleşik OpenAPI |
| **Entity Framework Core & Npgsql** | `10.0.16` / `10.0.4` | .NET 10 LTS ile tam uyum, JSONB (`ToJson`) ve PostgreSQL native array desteği |
| **PostgreSQL** | `18.x` (Docker & Azure Flexible) | Azure'da tam standart destekli, olgunlaşmış performans ve JSONB/index gücü |
| **FluentValidation** | `12.2.0` | Application katmanında deklaratif, test edilebilir DTO doğrulama |
| **OpenAPI & Scalar** | `Microsoft.AspNetCore.OpenApi 10.0.16` + `Scalar.AspNetCore 3.5.0` | Yerleşik OpenAPI 3.1 şema üretimi ve ortam kısıtlı interaktif API arayüzü |
| **Serilog** | `Serilog.AspNetCore 11.0.1` | Yapılandırılmış JSON loglama, CorrelationId ve PII maskeleme |
| **Object Storage SDK** | `Azure.Storage.Blobs 12.30.2` | Azure Blob Storage ve yerel Azurite emülatörü ile tam uyumlu port implementasyonu |
| **Container & Cloud** | Docker 29.2+, Docker Compose v5, Azure Container Apps | Ortam tutarlılığı ve yatay ölçeklenebilir cloud dağıtımı |

> **Yerel Geliştirme Ortamı Notu (Phase 1A Denetimi):** Mevcut makinede `.NET SDK 6.0/7.0/8.0/9.0.203`, `Node v24.14.1` (`.nvmrc` ile sabitlendi), `npm 11.11.0`, `Docker 29.2.1`, `Xcode 26.1.1` kurulu olup `.NET 10 SDK` henüz kurulu değildir. Kök dizindeki `global.json` (`10.0.405`) ile sabitlenmiştir ve mevcut `.NET 9` kaldırılmadan yan yana kurulacaktır (bkz. [ADR-001](decisions/ADR-001-tech-stack-and-version-pinning.md)).

---

## 3. Backend Mimarisi — Clean Architecture & Modular Monolith

### 3.1 Katman Sorumlulukları

```text
WearDiary.Api (Presentation & Composition Root)
  └── WearDiary.Application (Use Cases, Ports, Validators, Authorization Handlers)
        └── WearDiary.Domain (Entities, Value Objects, Domain Rules, Enums)
WearDiary.Infrastructure (EF Core, PostgreSQL, Storage, Auth/OAuth, Push)
  └── Application & Domain referansları
```

- **Domain Katmanı:**
  - Saf C# sınıfları (`User`, `ClothingItem`, `Outfit`, `StyleDiaryEntry`, `OutfitPlan`, `Friendship`, `UserFollow`, `SocialPost`, `FavoriteCollection`, `UserBlock`, `ModerationReport`).
  - İş kuralları burada kapsüllenir (ör. `OutfitPlan.MarkAsWorn()`, `Friendship.Accept()`, para birimi uyuşmazlığı koruması, görünürlük geçişleri).
- **Application Katmanı:**
  - Modül klasörleri: `Auth/`, `Users/`, `Wardrobe/`, `Outfits/`, `Diary/`, `Planner/`, `Social/`, `Collections/`, `Analytics/`, `Moderation/`, `Notifications/`, `AiAbstractions/`.
  - `IResourceAuthorizationService`: Her okuma/yazma use-case'inde sahiplik, arkadaşlık, takip, engel ve görünürlük kuralını sunucu tarafında doğrular.
  - Gelecek modüller için port arayüzleri: `IAiStylistService`, `IClothingVisionAnalyzer`, `ICacheService`, `IEntitlementService`, `IFeedRankingStrategy`.
- **Infrastructure Katmanı:**
  - PostgreSQL `AppDbContext` ve modül bazlı `IEntityTypeConfiguration<T>`.
  - `JwtTokenService` + `RefreshTokenHasher`, `GoogleOAuthVerifier`, `AppleOAuthVerifier`.
  - `AzureBlobMediaStorage` (localde Azurite uyumlu) + `ImageSanitizerService` (EXIF/GPS strip + thumbnail).
  - `InMemoryCacheService` (MVP) → ileride aynı `ICacheService` kontratıyla `RedisCacheService` ile değiştirilebilir.
- **API Katmanı:**
  - İnce endpoint/controller yapısı, global `ExceptionHandlingMiddleware` (RFC 7807 `ProblemDetails`), `RateLimitingMiddleware`, `CorrelationIdMiddleware`, sürümleme (`/api/v1/...`).

---

## 4. Mobil Uygulama Mimarisi — Feature-Based Architecture

```text
apps/mobile/
  app/                          # Expo Router ince route tanımları
    _layout.tsx
    (tabs)/                     # index (Home), wardrobe, create, social, profile
    settings/
  src/
    features/                   # auth, onboarding, wardrobe, outfit-studio, diary, planner, social, collections, analytics, notifications, profile, settings
    components/ui/              # Yeniden kullanılabilir Design System bileşenleri
    theme/                      # Renk, tipografi, spacing, radius, shadow, animation token'ları
    hooks/
    services/                   # Typed API client, ProblemDetails parser
    store/                      # Yalnızca global client state (Zustand)
    lib/                        # TanStack Query client & provider
    i18n/                       # i18next + en/common.json, tr/common.json
    config/                     # Env & platform-aware base URL yapılandırması
    types/
    utils/
  assets/
  tests/
```

---

## 5. Planlanan Repository Yapısı

```text
weardiary/
├── apps/
│   └── mobile/
├── backend/
│   ├── WearDiary.sln
│   ├── Directory.Packages.props
│   ├── src/
│   │   ├── WearDiary.Domain/
│   │   ├── WearDiary.Application/
│   │   ├── WearDiary.Infrastructure/
│   │   └── WearDiary.Api/
│   └── tests/
│       ├── WearDiary.Domain.Tests/
│       ├── WearDiary.Application.Tests/
│       ├── WearDiary.Infrastructure.Tests/
│       └── WearDiary.Api.IntegrationTests/
├── infrastructure/
│   ├── docker/
│   └── scripts/
├── docs/
│   └── decisions/
├── .github/
│   └── workflows/
├── docker-compose.yml
├── .env.example
├── .gitignore
├── .gitattributes
├── .editorconfig
├── .nvmrc
├── global.json
├── README.md
└── AGENTS.md
```

---

## 6. Teknik Riskler ve Azaltma Stratejileri (Risk Register)

| # | Risk | Olasılık / Etki | Azaltma Stratejisi |
| --- | --- | --- | --- |
| **R1** | **Gizlilik Sızıntısı / Medya URL Cache Kalıntısı:** Kullanıcı görünürlüğü `Public` → `Private` yaptığında veya birini engellediğinde eski imzalı görsel URL'lerinin erişilebilir kalması. | Orta / Kritik | Kısa ömürlü imzalı URL (5-15 dk TTL) veya authorization kontrollü media proxy + gizlilik değişiminde medya access key/version rotasyonu ve client cache invalidation. |
| **R2** | **Outfit Studio Canvas Performansı:** Düşük/orta segment Android cihazlarda 15+ yüksek çözünürlüklü PNG/JPEG katmanını aynı anda sürükleyip ölçeklendirirken FPS düşüşü. | Orta / Yüksek | Canvas içinde `ThumbnailUrl` (optimize edilmiş WebP/PNG) kullanma, dışa aktarmada yüksek çözünürlük çekme, Reanimated UI thread worklet'leri ve katman sınırı (örn. 30 katman). |
| **R3** | **Saat Dilimi & Günlük Tutarsızlığı:** Kullanıcının gece yarısı veya seyahat sırasında gün değiştirmesinde `StyleDiary` / `OutfitPlan` tarihinin yanlış güne yazılması. | Yüksek / Yüksek | DB'de UTC `timestamptz` yanında açık `LocalDate` (`date`) + `TimeZoneId` saklama; takvim sorgularını `LocalDate` üzerinden yapma. |
| **R4** | **Finansal Hesaplamalarda Yuvarlama / Kur Karışması:** Gardırop toplam değeri ve cost per wear hesabında farklı para birimlerinin toplanması veya float kayması. | Orta / Yüksek | DB'de `numeric(12,2)`, backend'de `decimal`; toplam ve ortalama metriklerinin `Currency` bazında gruplanması (dönüşüm yapılmadan). |
| **R5** | **Mükerrer Kayıt & Race Condition:** Çift dokunuşta mükerrer beğeni, arkadaşlık isteği veya planın iki kez "giyildi" olarak günlüğe yazılması. | Yüksek / Orta | DB seviyesinde composite unique index'ler (`UserBlock`, `Friendship`, `Like`, `FavoriteItem`) ve `OutfitPlan.WornDiaryEntryId` idempotent dönüşüm kilidi. |
| **R6** | **Expo SDK 58 / RN 0.88 Ekosistem Uyumu:** Çok yeni RN sürümünde bazı 3. parti native paketlerin New Architecture veya SwiftPM uyumsuzluğu. | Orta / Orta | `npx expo install` ile SDK uyumlu paket sürümleri kilitleme ve Phase 1'de boş iskelet üzerinde iOS/Android prebuild doğrulaması. |
| **R7** | **Yerel .NET 9 vs Hedef .NET 10 SDK Farkı:** Mevcut makinede `.NET 9.0.203` bulunması. | Kesin / Düşük | Phase 1 başında `.NET 10 SDK` kurulumu veya Docker SDK konteyneri kullanımı ile CI/yerel eşitliği sağlama. |
