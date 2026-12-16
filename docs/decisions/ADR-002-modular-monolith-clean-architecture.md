# ADR-002: Backend İçin Clean Architecture Tabanlı Modular Monolith

**Durum:** Kabul Edildi  
**Tarih:** 2026-12-14  

## Bağlam
Platform birden fazla zengin domain içeriyor (Auth, Wardrobe, Outfit Studio, Diary/Planner, Social, Moderation, Analytics, AI, Creator Studio). Başlangıçta microservice'lere bölmek; dağıtık transaction karmaşıklığı, operasyonel yük ve geliştirme hızı kaybı yaratır.

## Karar
Backend tek bir ASP.NET Core solution'ı içinde **Modular Monolith + Clean Architecture** (4 katman: `Domain`, `Application`, `Infrastructure`, `API`) olarak yapılandırılır. Modüller birbirleriyle doğrudan DbContext üzerinden değil, `Application` içindeki iyi tanımlanmış servis/port arayüzleri ve domain kuralları üzerinden iletişim kurar.

## Sonuçlar
- **Artılar:** `StyleDiary` ↔ `ClothingItem` (`WearCount`) ve `OutfitPlan` → `StyleDiaryEntry` dönüşümleri tek PostgreSQL transaction'ı içinde ACID güvencesiyle çalışır; dağıtım ve test basit kalır.
- **Evrim Yolu:** İleride yoğun trafik alan bir modül (ör. AI Stylist veya Media Processing) temiz arayüz sınırı sayesinde ayrı servise çıkarılabilir.
