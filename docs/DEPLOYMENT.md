# WearDiary — Dağıtım ve Altyapı Rehberi (Deployment)

**Sürüm:** 1.0 (Phase 0 Baseline)  
**Tarih:** 2026-12-14

---

## 1. Ortam Ayrımı (Environment Separation)

| Özellik | Development | Staging | Production |
| --- | --- | --- | --- |
| **API Hosting** | Local Docker / `dotnet run` | Azure Container Apps (Staging) | Azure Container Apps (Prod, Auto-scale) |
| **Veritabanı** | Local Docker PostgreSQL 18 | Azure DB for PostgreSQL Flexible (Burstable) | Azure DB for PostgreSQL Flexible (HA + Automated Backup) |
| **Object Storage** | Azurite (Docker Blob Emülatör) | Azure Blob Storage (Staging Container) | Azure Blob Storage (Prod, Private + Geo-Redundant) |
| **Secret Yönetimi** | `.env` (gitignored) + User Secrets | Azure Key Vault (Staging) | Azure Key Vault (Prod, Managed Identity) |
| **OpenAPI / Scalar UI** | Açık | Açık (Internal/Protected) | **Kapalı** |
| **Hata İzleme** | Console Serilog | Sentry (`staging`) | Sentry (`production`) |
| **Önbellek** | `InMemoryCacheService` | `InMemoryCacheService` / Redis (opsiyonel) | Redis (ihtiyaç eşiğinde `ICacheService` üzerinden aktif) |

---

## 2. Yerel Geliştirme (Docker Compose)

Kök dizindeki `docker-compose.yml` aşağıdaki servisleri ayağa kaldırır:
- `postgres`: `postgres:18-alpine` (kalıcı `weardiary_pgdata` volume `/var/lib/postgresql`, `UTC` timezone, dev host portu `127.0.0.1:5439`, `pg_isready` healthcheck)
- `azurite`: `mcr.microsoft.com/azure-storage/azurite:3.38.0` (kalıcı `weardiary_azurite_data` volume, yalnızca blob servisi `127.0.0.1:10000`, TCP healthcheck)
- `api`: `profiles: ["api"]` altında `infrastructure/docker/Dockerfile.api` (çok aşamalı `.NET 10 SDK` build → `.NET 10 ASP.NET Runtime`, non-root `USER $APP_UID`, `postgres` ve `azurite` sağlıklı olana kadar bekler, port `5080->8080`)

---

## 3. Veritabanı Migration Stratejisi

- **Kontrolsüz Otomatik Migration Yasağı:** Production (ve Staging) ortamında uygulama açılışında `context.Database.Migrate()` **kesinlikle çalıştırılmaz**.
- **Design-Time Üretim:** `DesignTimeDbContextFactory`, bağlantı dizesini yalnızca `ConnectionStrings__DefaultConnection` ortam değişkeninden okur; `__ef_migrations_history` tablosunu `public` şemasında tutar.
- **Deployment Sırası:** Release pipeline içinde önce idempotent `efbundle` (veya review edilmiş SQL migration script'i) ayrı bir migration adımıyla uygulanır; başarılı olduktan sonra yeni API container sürümü devreye alınır.
- **Phase 1 Notu:** Phase 1'de sahte business tabloları oluşturulmamıştır; gerçek domain migration'ları Phase 2 itibarıyla üretilecektir.

---

## 3. CI/CD (GitHub Actions)

### Sürekli Entegrasyon (Her PR ve `main` push)
1. **Backend Workflow (`backend-ci.yml`):**
   - `.NET 10` SDK kurulumu
   - `dotnet restore` & `dotnet build --configuration Release`
   - PostgreSQL servis konteyneri (veya Testcontainers) ile unit + integration + authorization testleri
2. **Mobile Workflow (`mobile-ci.yml`):**
   - `Node 24` kurulumu, `npm ci`
   - `npx tsc --noEmit` (TypeScript strict)
   - `npm run lint` & `npm test`

### Sürekli Dağıtım (Onaylı Staging & Production)
- **Backend:** Docker image build → GitHub Container Registry / Azure Container Registry → `Staging` otomatik, `Production` manuel onay (`environment: production`) + EF Core migration kontrolü.
- **Mobile:** Expo EAS Build (`development`, `preview` internal test, `production` App Store Connect & Google Play Console) + Expo Push Notifications credential yönetimi.

---

## 4. Üretim Operasyonları ve Güvenlik Kuralı

- Production veritabanı migration'ları, migration reset işlemleri, ücretli cloud/RevenueCat servis aktivasyonları ve production deploy'ları **kullanıcı onayı olmadan** otomatik tetiklenmez.
- Tüm production logları yapılandırılmış JSON formatında Sentry / Azure Monitor'e aktarılır; sağlık kontrolü `/health/live` ve `/health/ready` endpoint'lerinden izlenir.
