# ADR-007: Sağlayıcıdan Bağımsız AI Stylist ve Gelecek Modül Soyutlamaları

**Durum:** Kabul Edildi  
**Tarih:** 2026-12-14  

## Bağlam
AI Stylist (kategori/renk tahmini, arka plan kaldırma, hava/etkinlik/gardırop bazlı kombin önerileri, valiz planlama) ve Creator Studio MVP sonrası fazlarda geliştirilecektir; ancak mimarinin en baştan bu modüllere hazır olması gerekir.

## Karar
1. `WearDiary.Application` katmanında `IAiStylistService` ve `IClothingVisionAnalyzer` port arayüzleri tanımlanır; somut sağlayıcılar (Gemini, OpenAI, Azure AI Vision vb.) yalnızca `Infrastructure` altında adaptör olarak eklenir.
2. AI öneri motoruna gidecek kıyafet havuzu, her zaman önce `IResourceAuthorizationService` tarafından filtrelenmiş **kullanıcının gerçekten sahip olduğu ve erişim izni bulunan** parçalardan beslenir.
3. MVP'de kıyafet ekleme akışında opsiyonel AI öneri kancası mimari olarak rezerve edilir; aktif edilene kadar null/no-op implementasyonla temiz çalışır.
4. Benzer şekilde `ICacheService` (MVP'de In-Memory → ileride Redis), `IFeedRankingStrategy` (MVP'de Kronolojik → ileride Öneri Algoritması) ve `IEntitlementService` (ileride RevenueCat) soyutlamaları tanımlanır.
