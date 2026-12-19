# WearDiary — Geliştirme Yol Haritası (Roadmap)

Bu yol haritası, tüm uygulamayı tek seferde kodlamak yerine her modülü küçük, doğrulanabilir ve test edilebilir fazlara böler. Her faz sonunda testler çalıştırılır, dokümantasyon güncellenir ve bir sonraki faza geçmeden kullanıcı onayı alınır.

---

## Faz Özeti

| Faz | Başlık | Kapsam Özeti | Durum |
| --- | --- | --- | --- |
| **Phase 0** | Analiz, Mimari & Dokümantasyon | Gereksinim analizi, PRD, ER diyagramı, API taslağı, güvenlik/gizlilik modeli, ADR'ler | **Tamamlandı** |
| **Phase 1** | Foundation & Core Infrastructure | Repo iskeleti (`apps/mobile` + `backend/`), Docker Compose (PostgreSQL 18 + Azurite 3.38.0), CI pipeline, Design System (19 UI bileşeni), TR/EN i18n, Health/Version API, iOS Simulator canlı önizleme | **Tamamlandı** |
| **Phase 2** | Auth, Users, Privacy Core & Onboarding | E-posta kayıt/doğrulama, JWT + Refresh Token Rotation, Google & Apple OAuth, SecureStore, profil, gizlilik ayarları, onboarding akışı, hesap silme & veri export altyapısı | [Development tamamlandı (quality gate geçti); manuel simulator + production blocker'lar açık](PHASE2.md) |
| **Phase 3** | Digital Wardrobe & Media Pipeline | Kıyafet CRUD, EXIF GPS temizleme, object storage upload + yetkili erişim, thumbnail üretimi, 10 kategori / 7 durum, çoklu filtreleme | Beklemede |
| **Phase 4** | Outfit Studio | Canvas bileşeni (Reanimated + Gesture Handler), drag/drop/scale/rotate/z-index/background, layout JSON kalıcılığı, kopyalama, görsel dışa aktarma | Beklemede |
| **Phase 5** | Style Diary & Outfit Planner | Günlük CRUD, takvim/haftalık/liste görünümleri, arama, planlama CRUD, idempotent "giyildi" dönüşümü, giyilme sayısı senkronizasyonu, yerel bildirim/push hatırlatıcılar | Beklemede |
| **Phase 6** | Social Wardrobe, Favorites & Collections | Kullanıcı arama, arkadaşlık & takip, read-only arkadaş gardırobu, kronolojik feed, beğeni, yorum, favori koleksiyonları | Beklemede |
| **Phase 7** | Safety, Moderation & Notifications | Engelleme (çift yönlü erişim/cache temizliği), raporlama (user/post/comment), admin moderasyon endpoint'leri, rate limiting, 8 bildirim türü & tercihler | Beklemede |
| **Phase 8** | Wardrobe Analytics, Hardening & Beta Prep | Analitik metrikleri (`decimal`, para birimi gruplu), kapsamlı güvenlik/E2E testleri, Sentry, performans profili, App Store / Play Store hazırlığı | Beklemede |
| **Phase 9+** | Post-MVP Modüller | AI Stylist (vizyon + öneri), Creator Studio, RevenueCat Abonelikler, Redis önbellek, Kişiselleştirilmiş Feed | Planlandı |

---

## Faz Çıkış Kriterleri (Definition of Done)

Her faz yalnızca aşağıdaki koşullar sağlandığında tamamlanmış sayılır:
1. Planlanan tüm backend ve mobil görevler Clean Architecture / Feature-Based kurallara uygun yazılmış olmalı.
2. Backend unit + integration + authorization testleri ve mobil component/validation testleri çalıştırılıp **tümü geçmiş** olmalı.
3. OpenAPI dokümantasyonu ve `docs/` altındaki ilgili spesifikasyonlar güncel kodu yansıtmalı.
4. `docs/CHANGELOG.md` güncellenmiş olmalı.
5. Kullanıcıya faz raporu sunulup onay alınmış olmalı.
