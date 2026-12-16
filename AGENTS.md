# AGENTS.md — WearDiary Mühendislik ve Geliştirme Kuralları

Bu dosya, WearDiary deposunda çalışan tüm geliştiriciler ve AI kodlama ajanları için bağlayıcı çalışma kurallarını tanımlar.

---

## 1. Temel Prensipler

1. **Production-First Yaklaşım:** Demo, geçici mock veya kısa yol çözümler üretme. Her modül gerçek kullanıcıları, yüksek veri bütünlüğünü ve uzun vadeli bakımı hedeflemelidir.
2. **Aşamalı Teslimat:** Tüm uygulamayı tek seferde kodlama. [docs/ROADMAP.md](docs/ROADMAP.md) içerisindeki faz sırasını izle. Bir sonraki faza geçmeden önce mevcut fazın testlerini çalıştır, dokümantasyonu güncelle ve kullanıcı onayı al.
3. **Doğrulamadan İddia Etme:** Çalıştırılmayan testler veya doğrulanmayan derlemeler için "geçti" veya "çalışıyor" ifadesi kullanma.
4. **Mevcut Yapıya Saygı:** Var olan dosyaları ve repository durumunu incelemeden üzerine yazma; çalışan modülleri gereksiz yere yeniden yazma.
5. **Onay Gerektiren İşlemler:** Yıkıcı (destructive) işlemler, veritabanı migration reset, production deployment, ücretli dış servis aktivasyonu ve hassas veri işlemleri için kullanıcı onayı al.

---

## 2. Mimari Sınırlar

### Backend (`backend/` — ASP.NET Core Modular Monolith, Clean Architecture)

- **Katman Bağımlılık Yönü (Kesin Kural):**
  - `WearDiary.Domain` → Hiçbir dış katmana bağımlı değildir (saf C# domain entity'leri, value object'ler, domain event'ler, enum'lar, iş kuralları).
  - `WearDiary.Application` → Yalnızca `Domain` katmanına bağımlıdır (use case'ler, command/query handler'lar, port/arayüz tanımları, DTO'lar, FluentValidation validator'ları).
  - `WearDiary.Infrastructure` → `Application` ve `Domain` katmanlarına bağımlıdır (EF Core `DbContext`, PostgreSQL yapılandırmaları, JWT/OAuth sağlayıcıları, Object Storage adaptörü, EXIF temizleyici, Email/Push adaptörleri).
  - `WearDiary.Api` → `Application` ve DI kaydı için `Infrastructure` katmanına bağımlıdır (ince controller/endpoint tanımları, middleware'ler, OpenAPI yapılandırması).
- **Yasaklar:**
  - Controller veya endpoint içerisine iş mantığı (business logic) yazma.
  - Domain katmanında EF Core attribute'ları veya HTTP referansları kullanma.
  - Yetkilendirme (authorization) kontrolünü yalnızca frontend'e bırakma; her kaynak erişimi `Application` / `Infrastructure` seviyesinde sunucu tarafından doğrulanmalıdır.
  - Başlangıçta microservice oluşturma; modüller aynı solution içinde sınırlandırılmış modüller (bounded contexts) olarak yaşar.

### Mobile (`apps/mobile/` — React Native + Expo, Feature-Based Architecture)

- **Klasör Yapısı:**
  - `app/` → Yalnızca Expo Router route dosyaları (ince wrapper; ekran bileşenlerini `src/features/*` altından çağırır).
  - `src/features/<feature>/` → Özellik bazlı modüller (`auth`, `onboarding`, `wardrobe`, `outfit-studio`, `diary`, `planner`, `social`, `collections`, `analytics`, `notifications`, `profile`, `settings`). Her feature kendi `api/`, `components/`, `hooks/`, `schemas/`, `types/` alt klasörlerini barındırır.
  - `src/theme/` & `src/components/ui/` → Yeniden kullanılabilir tema token'ları ve UI bileşenleri (`AppScreen`, `AppButton`, `LoadingState`, vb.).
  - `src/services/`, `src/lib/`, `src/store/`, `src/i18n/`, `src/config/`, `src/utils/` → API istemcisi, TanStack Query kurulumu, global client store, i18next çeviri altyapısı, ortam yapılandırması ve yardımcılar.
- **Yasaklar:**
  - UI bileşenleri içinde doğrudan `fetch` / iş kuralı / token okuma yapma.
  - UI metinlerini hardcode etme; tüm metinler `i18next` çeviri anahtarlarından (`tr`, `en`) gelmelidir.
  - Hassas oturum verilerini (`accessToken`, `refreshToken`) `AsyncStorage` veya düz state içinde kalıcılaştırma; yalnızca `expo-secure-store` kullan.
  - TypeScript `any` kullanımından kaçın (`strict: true` zorunludur).

---

## 3. Veri, Gizlilik ve Finans Kuralları

1. **Saat Dilimi:** Veritabanında tüm `timestamp` alanları `UTC` (`timestamptz`) olarak saklanır. Takvim, günlük (`StyleDiaryEntry`) ve planlama (`OutfitPlan`) hesaplamalarında kullanıcının yerel tarih (`localDate` / `IANA timezone`) bilgisi açıkça korunur.
2. **Finansal Hesaplama:** Fiyat ve gardırop değeri hesaplamalarında `decimal` (`numeric(12,2)`) kullanılır; `float`/`double` kullanılmaz. Farklı para birimleri kur dönüşümü yapılmadan toplanmaz; analitik çıktı para birimine göre gruplanır.
3. **Gizlilik Varsayılanları:**
   - `StyleDiaryEntry`: varsayılan `Private`.
   - `FavoriteCollection`: varsayılan `Private`.
   - Satın alma fiyatı (`PurchasePrice`), etiketlenen kişiler (`People`), konum (`Location`), kişisel notlar (`PersonalNotes`): varsayılan olarak gizli; sosyal paylaşımlarda açık onay olmadan sızdırılmaz.
   - Engellenen kullanıcılar (`UserBlock`) her iki yönde birbirinin korunan hiçbir içeriğini göremez, arayamaz veya etkileşime giremez.
4. **Görseller:** Yüklenen tüm görsellerden sunucu tarafında EXIF/GPS konum verisi temizlenir (`ImageSharp` veya eşdeğer güvenli pipeline). Object storage erişimi görünürlük kurallarına bağlı kısa ömürlü imzalı URL veya yetki kontrollü media endpoint'i üzerinden sağlanır.

---

## 4. Her Geliştirme Fazı İçin Standart Çalışma Döngüsü

1. Faz gereksinimlerini analiz et ve etkilenecek dosyaları listele.
2. Küçük, doğrulanabilir adımlarla implementasyonu yap.
3. Backend ve/veya mobil testleri yaz ve çalıştır (`dotnet test`, `npm test`, typecheck, lint).
4. Tespit edilen hataları düzelt ve testleri yeniden çalıştır.
5. İlgili `docs/` belgelerini ve `docs/CHANGELOG.md` dosyasını güncelle.
6. Özet rapor sun ve sonraki faz için kullanıcıdan onay bekle.

---

## 5. Güvenlik ve Gizli Bilgiler

- `.env`, API key, JWT secret, database password veya cloud credential'larını **asla** git'e veya kaynak koda yazma.
- Tüm ortamlarda (`Development`, `Staging`, `Production`) örnek şablonlar (`.env.example`, `appsettings.Development.json` yer tutucuları) kullan.
