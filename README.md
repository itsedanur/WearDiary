# WearDiary

**WearDiary**, iOS ve Android platformları için geliştirilen; dijital gardırop yönetimi, kombin oluşturma stüdyosu, kişisel stil günlüğü, kombin planlama, gardırop analitiği ve gizlilik odaklı sosyal moda deneyimini bir araya getiren geliştirme aşamasındaki bir mobil platformdur.

---

## Proje Durumu

- **Mevcut aşama** — Phase 2 uygulama ve doğrulama. [Çalışma raporu ve yerel kurulum](docs/PHASE2.md).
- **Canlı Altyapı:** Clean Architecture (.NET 10 LTS API) + PostgreSQL 18 + Azurite + Expo SDK 58 Mobil Uygulama

---

## 1. Gerekli Araçlar

| Araç | Doğrulanan / Hedef Sürüm | Not |
| --- | --- | --- |
| **.NET SDK** | `10.0.405` (LTS) | Kök dizindeki `global.json` ile sabitlenmiştir |
| **Node.js & npm** | `24.14.1` (LTS) / `11.11.0` | `.nvmrc` ile sabitlenmiştir |
| **Docker & Compose** | Docker `29.2+` / Compose `v5+` | PostgreSQL 18 ve Azurite için gereklidir |
| **Xcode & iOS Simulator** | Xcode `26.1+` (macOS) | iOS Simulator önizlemesi için |
| **Android Studio / SDK** | Android SDK Platform-Tools (`adb`) | Android Emulator önizlemesi için |

---

## 2. Yerel Kurulum ve Environment Configuration

1. Depoyu klonlayın ve örnek environment dosyasını kopyalayın:
   ```bash
   cp .env.example .env
   ```
2. `.env` içindeki yerel geliştirme değerlerini kontrol edin (varsayılan çakışmasız portlar):
   - PostgreSQL: `127.0.0.1:5439`
   - Azurite Blob: `127.0.0.1:10000`
   - Backend API: `0.0.0.0:5080`
   - Expo Metro / Web: `8081`
   > **Güvenlik:** `.env` dosyası `.gitignore` altındadır; gerçek secret, parola veya API anahtarlarını **asla** Git'e eklemeyin. Mobil `EXPO_PUBLIC_*` değişkenleri bundle içine gömüldüğünden gizli bilgi içeremez.

3. Port çakışması kontrolü çalıştırın:
   ```bash
   bash infrastructure/scripts/check-ports.sh
   ```

---

## 3. Docker Compose Başlatma (PostgreSQL & Azurite)

Yalnızca altyapı servislerini (PostgreSQL 18 + Azurite 3.38.0) başlatmak için:
```bash
docker compose up -d
```

Altyapı + containerized WearDiary API'yi birlikte başlatmak için:
```bash
docker compose --profile api up -d --build
docker compose ps
```

---

## 4. Backend Çalıştırma

### Seçenek A — Docker üzerinden (`.NET 10` container)
```bash
docker compose --profile api up -d --build
```
Doğrulama endpoint'leri:
- Liveness: `http://localhost:5080/health/live`
- Readiness (PostgreSQL + Azurite): `http://localhost:5080/health/ready`
- Sistem sürümü: `http://localhost:5080/api/v1/system/version`
- OpenAPI / Scalar UI (Dev/Staging): `http://localhost:5080/openapi/v1.json` ve `http://localhost:5080/scalar`

### Seçenek B — Yerel `.NET 10 SDK` üzerinden
```bash
docker compose up -d postgres azurite
cd backend
dotnet restore
dotnet run --project src/WearDiary.Api --urls http://0.0.0.0:5080
```
*(Öncesinde `.env` içindeki `ConnectionStrings__DefaultConnection` ve `Storage__ConnectionString` değerlerini shell ortamına aktarın.)*

---

## 5. Mobil Uygulama Çalıştırma ve Cihaz Bağlantıları

```bash
cd apps/mobile
npm ci
npx expo start --port 8081
```

### iOS Simulator Bağlantısı
- `npx expo start --ios --port 8081` komutunu çalıştırın (veya terminalde `i` tuşuna basın).
- `src/config/env.ts`, iOS Simulator'da geliştirme API'sine `http://localhost:5080` (veya Metro LAN IP `http://<MAC_LAN_IP>:5080`) üzerinden bağlanır.

### Android Emulator Bağlantısı
- `npx expo start --android --port 8081` komutunu çalıştırın (veya `a` tuşuna basın).
- Android Emulator'da host makine loopback'i `http://10.0.2.2:5080` otomatik olarak çözümlenir.

### Fiziksel Telefon (Expo Go / LAN) Bağlantısı
1. Telefonunuz ve Mac aynı Wi-Fi ağına bağlı olmalıdır.
2. Backend API `0.0.0.0:5080` üzerinde dinliyor olmalıdır (Docker API veya `--urls http://0.0.0.0:5080`).
3. `npx expo start --port 8081` çıktısındaki QR kodu iOS Kamera veya Android **Expo Go** ile okutun (`exp://<MAC_LAN_IP>:8081`).

### Expo Web Önizlemesi
- Aynı Expo sunucusu çalışırken tarayıcıdan `http://localhost:8081` adresini açın (veya `npm run web`).

---

## 6. Test ve Kalite Kontrollerini Çalıştırma

### Backend
```bash
cd backend
dotnet restore
dotnet build --configuration Release --no-restore
dotnet test --configuration Release --no-build
dotnet list WearDiary.sln package --vulnerable --include-transitive
```

### Mobil
```bash
cd apps/mobile
npm run typecheck
npm run lint
npm test
npx expo install --check
npx expo-doctor
```

---

## 7. Bilinen Kısıtlar ve Troubleshooting

- **Kapsam** — E-posta ile hesap yönetimi, onboarding ve gizlilik API’ye bağlıdır. Gardırop, stüdyo, günlük ve sosyal içerik gelecek fazlardadır.
- **Port 5432 Çakışması:** Yerel makinede başka bir PostgreSQL servisi 5432 portunu kullanıyorsa WearDiary Docker PostgreSQL varsayılan olarak `5439` portuna bağlanmıştır.
- **Fiziksel Cihaz API Erişimi:** Telefon `http://localhost:5080` adresine erişemez; `src/config/env.ts` Expo `hostUri` üzerinden otomatik LAN IP'sini (`http://<MAC_LAN_IP>:5080`) çözer. Bağlantı reddedilirse macOS güvenlik duvarının `5080` portuna izin verdiğini doğrulayın.
- **Docker Engine Kapalıysa:** `Testcontainers.PostgreSQL` integration testleri ve `docker compose` için Docker Desktop çalışıyor olmalıdır.

---

## Dokümantasyon Dizini

| Doküman | İçerik |
| --- | --- |
| [AGENTS.md](AGENTS.md) | Geliştirici ve AI ajanları için mühendislik kuralları, katman sınırları ve çalışma protokolü |
| [docs/PRD.md](docs/PRD.md) | Ürün vizyonu, persona'lar, MVP / Post-MVP kapsamı, user story'ler ve kabul kriterleri |
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | Sistem mimarisi, sabitlenen sürümler, repo planı ve teknik riskler |
| [docs/DATABASE_DESIGN.md](docs/DATABASE_DESIGN.md) | PostgreSQL ER diyagramı, entity ve ilişki kataloğu, indeksler ve kısıtlar |
| [docs/API_SPECIFICATION.md](docs/API_SPECIFICATION.md) | REST API v1 standartları, hata modeli ve tüm endpoint taslakları |
| [docs/DESIGN_SYSTEM.md](docs/DESIGN_SYSTEM.md) | Luxury editorial tasarım dili, renk/tipografi token'ları, ekran listesi ve navigasyon |
| [docs/SECURITY.md](docs/SECURITY.md) | Güvenlik altyapısı, hata maskeleme, rate limiting, CORS ve gelecek auth tasarımı |
| [docs/PRIVACY.md](docs/PRIVACY.md) | 4 seviyeli görünürlük modeli, engelleme, KVKK/GDPR ve UGC moderasyon kuralları |
| [docs/ROADMAP.md](docs/ROADMAP.md) | Faz bazlı geliştirme planı ve çıkış kriterleri |
| [docs/TESTING_STRATEGY.md](docs/TESTING_STRATEGY.md) | Backend ve mobil test piramidi, zorunlu güvenlik ve tutarlılık test senaryoları |
| [docs/DEPLOYMENT.md](docs/DEPLOYMENT.md) | Docker Compose, migration stratejisi, Azure altyapısı ve CI/CD |
| [docs/CHANGELOG.md](docs/CHANGELOG.md) | Sürüm ve faz değişiklik geçmişi |
| [docs/decisions/](docs/decisions/) | Architecture Decision Records (ADR-001 .. ADR-007) |
