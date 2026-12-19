# WearDiary — Değişiklik Geçmişi (Changelog)

Bu proje [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) standardını izler.

## [Unreleased]

### Phase 2 — Hesap yönetimi ve gizlilik (2026-12-16)

- Mevcut domain ve migration korundu. Eksik Azure Blob adaptörü ve servis kayıtları tamamlandı.
- Kimlik doğrulama, oturum iptali, Mailpit, profil ve avatar, ayarlar, engeller, onboarding, hesap dışa aktarma ve silme API’leri eklendi.
- Mobil korumalı rotalar, SecureStore, TR/EN formlar, altı adımlı onboarding ve hesap ekranları eklendi.
- [Test sonuçları, ekran kayıtları ve yayın öncesi açık işler](PHASE2.md). Phase 3 başlamadı.

### Phase 2 Final Quality Gate — 2026-12-19

- ProviderButtons regresyonu düzeltildi (thenable RNTL render + gerçek Platform/env koşulu); mobil 7 suite/27 test yeşil.
- Avatar upload belirsiz commit sonucunda yeni blob’lar korunur; concurrency conflict’te yeni blob cleanup + eski avatar korunur. Account deletion retry/idempotency/DB-save-failure senaryoları Application testleriyle kapsandı.
- Docker API image yeniden build/recreate edildi (DB/volume korunarak); `/health/*`, `/api/v1/auth/providers`, OpenAPI doğrulandı.
- Expo SDK 58 onaylı patch seti uygulandı; `expo-doctor` 20/20. Security audit: npm 20 moderate / 0 high-critical, NuGet vulnerable yok.
- Simulator smoke (iPhone 16e): auth ekranları doğrulandı; `--/home` deep-link Unmatched Route verdi, gerçek route `(tabs)/index` olduğu için yanlış deep-link kullanımı olarak kaydedildi. Production release checklist ve risk kaydı güncellendi.

### Phase 1 — Foundation & Core Infrastructure (2026-12-16)
- **Phase 1A (Technical Audit & Environment):** Phase 0 dokümanları denetlendi, monorepo yolları (`apps/mobile`, `backend/src/WearDiary.Api`, `infrastructure/`) ve gerçek registry sürümleri doğrulandı ([ADR-001](decisions/ADR-001-tech-stack-and-version-pinning.md)). Git repository (`main`) başlatıldı; `.gitignore`, `.gitattributes`, `.editorconfig`, `global.json` (`10.0.405`), `.nvmrc` (`24.14.1`) ve `.env.example` oluşturuldu.
- **Phase 1B (Backend Foundation):** `.NET 10` Clean Architecture solution (`WearDiary.Domain`, `WearDiary.Application`, `WearDiary.Infrastructure`, `WearDiary.Api`) ve 4 test projesi oluşturuldu. `/health/live`, `/health/ready`, `/api/v1/system/version`, RFC 7807 `GlobalExceptionHandler`, `CorrelationIdMiddleware`, `SecurityHeadersMiddleware`, Serilog, Rate Limiting, CORS ve OpenAPI/Scalar (Dev/Staging) eklendi. `System.Text.Json 11.0.1` ile NuGet güvenlik açığı uyarıları (NU1903) giderildi.
- **Phase 1C (Database & Docker):** `postgres:18-alpine` (port `5439`, `/var/lib/postgresql`), `azurite:3.38.0` (port `10000`) ve çok aşamalı non-root `Dockerfile.api` (port `5080`) ile `docker-compose.yml` hazırlandı ve doğrulandı.
- **Phase 1D & 1E (Mobile, Design System & Live Preview):** `apps/mobile` altında Expo SDK 58 (`RN 0.88.2`, `React 19.3.0`, TypeScript strict) kuruldu. Expo Router 5 sekmeli tab navigasyonu, `CreateHubSheet`, `SettingsScreen`, Dev-only `DesignSystemShowcaseScreen`, `Playfair Display` & `Plus Jakarta Sans` tipografi ve `#FAF7F2`/`#EAE0D4`/`#B29B87`/`#655549`/`#292521` semantic token'ları ile 19 yeniden kullanılabilir UI bileşeni ve TR/EN i18n oluşturuldu. iPhone 16e iOS Simulator ve Expo Web (`localhost:8081`) üzerinde canlı önizleme doğrulandı.
- **Phase 1F (CI, Security & Quality Gates):** `.github/workflows/backend-ci.yml` ve `mobile-ci.yml` oluşturuldu; tüm backend (23 test) ve mobil (12 test) testleri, lint, typecheck ve `expo-doctor` (20/20) başarıyla geçti.

### Phase 0 — Analiz, Mimari ve Dokümantasyon (2026-12-14)
- Boş çalışma alanı doğrulandı ve geliştirme başlangıç noktası kayıt altına alındı.
- Ürün gereksinimleri analiz edildi; MVP ve Post-MVP (AI Stylist, Creator Studio, RevenueCat, Redis, Öneri Feed'i) kapsamları ayrıştırıldı.
- 4 kullanıcı personası, Epic/User Story ve kabul kriterleri tanımlandı ([docs/PRD.md](PRD.md)).
- Clean Architecture Modular Monolith (.NET 10 LTS + PostgreSQL 18) ve Feature-Based Mobile (Expo SDK 58 + RN 0.88 + TS Strict) mimarisi belirlendi ([docs/ARCHITECTURE.md](ARCHITECTURE.md)).
- PostgreSQL 18 ER diyagramı, entity/ilişki kataloğu, unique kısıtları ve indeksler tasarlandı ([docs/DATABASE_DESIGN.md](DATABASE_DESIGN.md)).
- REST API v1 spesifikasyonu, Luxury Editorial tasarım sistemi (28 ekran + 6 durum), güvenlik, KVKK/GDPR gizlilik modeli, test stratejisi, dağıtım rehberi ve ADR-001..ADR-007 oluşturuldu.
