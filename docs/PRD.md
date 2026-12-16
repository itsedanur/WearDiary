# WearDiary — Ürün Gereksinimleri Dokümanı (PRD)

**Sürüm:** 1.0 (Phase 0 Baseline)  
**Tarih:** 2026-12-14  
**Durum:** Onay Bekliyor

---

## 1. Ürün Vizyonu ve Konumlandırma

**WearDiary**, kullanıcıların fiziksel gardıroplarını dijitalleştirmelerini, görsel bir stüdyoda kombinler tasarlamalarını, günlük ne giydiklerini kişisel bir stil günlüğüne kaydetmelerini, gelecek günler için kombin planlamalarını ve gizlilik kontrollerinden ödün vermeden seçkin bir sosyal moda topluluğunda ilham alışverişi yapmalarını sağlayan global iOS ve Android uygulamasıdır.

WearDiary bir demo veya tek kullanımlık prototip değildir; **uzun vadeli kullanıcı büyümesini, abonelik ekonomisini (RevenueCat) ve yapay zekâ / içerik üreticisi modüllerini** destekleyecek şekilde modüler olarak tasarlanır.

---

## 2. Hedef Kitle ve Kullanıcı Personaları

### Persona 1 — Selin (29, Kurumsal Strateji Uzmanı / Beyaz Yakalı)
- **Bağlam:** Haftanın 5 günü ofis ve müşteri toplantılarına katılıyor. Sabahları "bugün ne giyeceğim" karar yorgunluğu yaşıyor.
- **İhtiyaç:** Haftalık kombin planlama (`Outfit Planner`), aynı kombini kısa aralıklarla giymemek için geçmiş kayıt (`Style Diary`), kuru temizleme/terzideki kıyafetleri takip etme (`ClothingStatus`).
- **Kazanım:** Pazar akşamı 10 dakikada haftalık plan yapar; sabah hatırlatma bildirimiyle hazırlanır.

### Persona 2 — Emre (34, Sık Seyahat Eden Ürün Direktörü)
- **Bağlam:** Ayda 2-3 kez farklı iklimlere iş seyahatine çıkıyor; kapsül gardırop kurmak ve harcamalarını optimize etmek istiyor.
- **İhtiyaç:** Mevsim/hava durumuna göre kıyafet filtreleme, giyilme sıklığı ve *cost per wear* analitiği (`Wardrobe Analytics`), gelecekte seyahat valiz planlaması (`AI Stylist`).
- **Kazanım:** Kullanmadığı parçaları tespit edip bağışlar/satar; seyahat kombinlerini etkinliklere bağlar.

### Persona 3 — Maya (26, Moda İçerik Üreticisi / Influencer)
- **Bağlam:** Instagram/TikTok için günlük *Outfit of the Day* içerikleri üretiyor; takipçilerine ilham verirken kişisel özel günlüğünü ve ev adresini gizli tutmak istiyor.
- **İhtiyaç:** Estetik *Outfit Studio* kolajları ve yüksek kaliteli görsel dışa aktarma, herkese açık profil + takipçilere özel kombin paylaşımları, ancak özel günlük ve fiyat bilgilerinin gizli kalması.
- **Kazanım:** Takipçi kitlesi oluşturur, koleksiyonlardan ilham sunar; gelecekte *Creator Studio* ile marka iş birliklerini yönetir.

### Persona 4 — Zeynep (24, Stil Meraklısı & Sosyal Moda Kullanıcısı)
- **Bağlam:** Yakın arkadaşlarının gardıroplarından ilham almayı seviyor; düğün, davet ve yaz tatili için kombin fikirleri biriktiriyor.
- **İhtiyaç:** Karşılıklı arkadaşlık isteğiyle arkadaş gardıroplarını gezme, gönderileri beğenme, özel ilham koleksiyonlarına (`Date Night`, `Wedding Outfits`) kaydetme.
- **Kazanım:** Beğenilerden ayrı tutulan kişisel ilham arşivi oluşturur.

---

## 3. Kapsam Ayrımı: MVP vs. Post-MVP (Future Modules)

### 3.1 MVP Kapsamı (Core Production Release — Phase 1–8)
1. **Kimlik Doğrulama & Hesap Yönetimi:** E-posta kayıt/doğrulama, giriş, Google & Apple OAuth, şifre sıfırlama, JWT + Refresh Token Rotation, benzersiz kullanıcı adı, profil (fotoğraf, bio, stil tercihleri, dil TR/EN), gizlilik ayarları, hesap silme, kişisel veri dışa aktarma (KVKK/GDPR).
2. **Onboarding:** Atlanabilir, premium editoryal akış (stil tercihleri, yaşam tarzı, çalışma ortamı, favori renkler, kullanım amacı, tercih edilen kategoriler).
3. **Digital Wardrobe:** Kamera/galeri/manuel kıyafet ekleme, tüm zorunlu alanlar, 10 kategori, 7 durum (`Available`, `In laundry`, `At dry cleaner`, `At tailor`, `Archived`, `Donated`, `Sold`), çoklu filtreleme, günlük kayıtlarından güvenilir giyilme sayısı ve son giyilme tarihi hesaplama.
4. **Outfit Studio:** Gardırop parçalarıyla canvas üzerinde drag & drop, konumlandırma, ölçekleme, döndürme, z-index katman sıralaması, arka plan seçimi, meta veriler (ad, açıklama, etiket, kategori, mevsim, etkinlik), JSON düzen kalıcılığı (tekrar açıp düzenleme), kopyalama, paylaşma ve PNG/JPEG görsel dışa aktarma.
5. **Style Diary:** Tarih/saat, aynı günde birden fazla kombin, outfit/kıyafet bağlantısı, fotoğraf, konum, kişiler, etkinlik, hava durumu, ruh hali, kişisel not, paylaşım durumu. Aylık takvim, haftalık görünüm, kronolojik liste; tarih/kişi/mekân/etkinlik/kıyafet arama. Varsayılan `Private`; kişi ve konum gizliliği.
6. **Outfit Planner:** Günlük/haftalık/aylık planlama, etkinliğe atama, değiştirme, push hatırlatma bildirimi, tek seferlik (idempotent) "Giyildi olarak işaretle" ile Style Diary kaydı üretimi.
7. **Social Wardrobe:**
   - Kullanıcı keşfi: kullanıcı adıyla arama, profil görüntüleme, önerilen kullanıcılar, karşılıklı arkadaşlık (istek gönder/kabul/reddet/geri çek/çıkar) ve tek yönlü takip (takip et/bırak).
   - Arkadaş gardıropları (read-only): izinli kategorilerde gezinme, kombin görüntüleme, kıyafet/kombin beğenme, favoriye kaydetme, koleksiyon ekleme.
   - Social Feed (v1 kronolojik): OOTD, kombin, stil önerisi, gardırop paylaşımı, moda ilhamı, creator gönderileri; fotoğraf, açıklama, etiket, ilişkili kombin, beğeni, yorum, favoriye kaydetme, paylaşım, raporlama.
   - Favorites & Collections: Beğeni ≠ Favori; varsayılan `Private` özel koleksiyonlar (`Office Inspiration`, `Summer Looks`, vb.).
8. **Privacy & Safety:** 4 görünürlük seviyesi (`Private`, `FriendsOnly`, `FollowersOnly`, `Public`), sunucu tarafı yetkilendirme, engelleme, kullanıcı/gönderi/yorum raporlama, içerik silme, moderasyon akışı, rate limiting, spam önleme, EXIF GPS temizleme, yetkili media erişimi.
9. **Notifications:** 8 bildirim türü için ayrı ayrı açma/kapama tercihleri + Expo Push Notifications + uygulama içi bildirim merkezi.
10. **Wardrobe Analytics:** Toplam adet, toplam değer (para birimi bazlı gruplu, dönüşümsüz `decimal`), kategori & renk dağılımı, en çok/az giyilenler, uzun süredir giyilmeyenler, kombin tekrar sıklığı, aylık harcama, cost per wear, gardırop kullanım oranı.
11. **i18n (TR/EN) & Luxury Editorial UI/UX:** İlk sürümden itibaren tam yerelleştirme ve 6 ekran durumu (Loading, Empty, Error, Success, Offline, Permission Denied).

### 3.2 MVP Dışı / Gelecek Fazlar (Post-MVP)
| Modül | Kapsam | Mimari Hazırlık (MVP'de Yapılacak) |
| --- | --- | --- |
| **AI Stylist (Bölüm 14)** | Fotoğraftan kategori/renk tahmini, arka plan kaldırma, hava/etkinlik/stil/az kullanılan parça tabanlı kombin önerileri, seyahat valiz planlama | `IAiStylistService` ve `IClothingVisionAnalyzer` port arayüzleri; kıyafet eklemede AI slotu ve erişim izni filtresi tasarımı |
| **Creator Studio (Bölüm 15)** | İçerik takvimi, marka iş birlikleri, kampanyalar, çekim planı, paylaşım geçmişi, affiliate linkler, PR ürünleri, performans | `UserRole` / `CreatorProfile` uzantı noktası ve gönderi tipinde `CreatorPost` desteği |
| **Abonelikler (RevenueCat)** | Pro/Creator katmanları, gelişmiş analitik veya AI kullanım limitleri | `IEntitlementService` arayüzü ve webhook altyapısı ayrımı |
| **Öneri Algoritmalı Feed** | Kişiselleştirilmiş ranking feed | `IFeedRankingStrategy` arayüzü (MVP'de `ChronologicalFeedStrategy`) |
| **Redis Dağıtık Önbellek** | Yüksek ölçekli feed/session/rate-limit cache | `ICacheService` soyutlaması (MVP'de in-memory + DB index; ihtiyaçta Redis) |

---

## 4. User Story'ler ve Kabul Kriterleri (Özet Kataloğu)

### Epic A — Kimlik Doğrulama & Hesap
- **US-A1 (Kayıt ve E-posta Doğrulama):** Yeni kullanıcı olarak e-posta, şifre ve benzersiz kullanıcı adıyla kayıt olup doğrulama bağlantısı/kodu ile hesabımı aktifleştirebilmeliyim.
  - *AC:* Kullanıcı adı benzersiz ve normalize edilmiş (`lowercase`) kontrol edilir; şifre minimum karmaşıklık kuralını geçer; doğrulanmamış hesap kritik sosyal/yazma işlemlerini yapamaz; token'lar SecureStore'da saklanır.
- **US-A2 (OAuth Girişi):** Google veya Apple hesabımla güvenli biçimde giriş yapabilmeliyim.
  - *AC:* Sunucu Google ID token / Apple identity token imzasını ve `aud`/`iss` alanlarını doğrular; ilk girişte benzersiz kullanıcı adı seçimi/ataması ve onboarding tetiklenir.
- **US-A3 (Oturum Güvenliği & Refresh Rotation):** Uygulama arka plandan döndüğünde oturumum güvenli şekilde yenilenmelidir.
  - *AC:* Refresh token her kullanımda döndürülür (rotation); iptal edilmiş/eski bir refresh token tekrar kullanılırsa (reuse detection) tüm token ailesi iptal edilir ve 401 döner.
- **US-A4 (Veri Dışa Aktarma & Hesap Silme):** KVKK/GDPR kapsamında tüm verilerimi dışa aktarabilmeli ve hesabımı kalıcı olarak silebilmeliyim.
  - *AC:* Export talebi JSON/ZIP arşiv üretir; hesap silme onay gerektirir, oturumları kapatır, kişisel verileri ve object storage medyalarını temizler/anonimleştirir.

### Epic B — Onboarding
- **US-B1:** Yeni kullanıcı olarak 4-6 kısa adımda stil tercihlerimi seçebilmeli veya istediğim an "Atla" ile ana ekrana geçebilmeliyim.
  - *AC:* Tüm sorular opsiyoneldir; atlandığında `onboardingCompleted = true` işaretlenir ve kullanıcı daha sonra Profil > Stil Tercihleri'nden düzenleyebilir.

### Epic C — Digital Wardrobe
- **US-C1 (Kıyafet Ekleme):** Kamera, galeri veya manuel formla kıyafet ekleyebilmeliyim.
  - *AC:* Yüklenen görselden EXIF/GPS verisi silinir, thumbnail üretilir; `PurchasePrice` `decimal` olarak kaydedilir ve `Currency` zorunludur (fiyat girildiyse); varsayılan görünürlük kullanıcı ayarına uyar ve fiyat varsayılan gizlidir.
- **US-C2 (Filtreleme & Durum Yönetimi):** Kıyafetlerimi kategori, marka, renk, mevsim, stil ve duruma (`In laundry`, `At dry cleaner` vb.) göre filtreleyebilmeliyim.
  - *AC:* Çoklu filtre kombinasyonları sayfalanmış (`cursor` veya `page`) biçimde döner; `Archived`/`Donated`/`Sold` parçalar varsayılan aktif gardırop görünümünde filtrelenebilir.
- **US-C3 (Giyilme İstatistikleri):** Her kıyafetin detayında toplam giyilme sayısı ve son giyilme tarihi doğru görünmelidir.
  - *AC:* Bu değerler `StyleDiaryEntry` kayıtlarından güvenilir biçimde (silinen günlük kayıtları düşülerek) hesaplanır/senkronize edilir; kullanıcı elle sahte sayı manipülasyonu yapamaz.

### Epic D — Outfit Studio
- **US-D1 (Görsel Kombin Tasarımı):** Gardırobumdaki parçaları canvas üzerine sürükleyip boyutlandırarak, döndürerek, katman sırasını değiştirerek ve arka plan seçerek kombin oluşturabilmeliyim.
  - *AC:* Her katman için `clothingItemId`, `x`, `y`, `scale`, `rotation`, `zIndex`, `flip/crop` bilgileri veritabanında yapılandırılmış JSON (`layout_data`) olarak saklanır; kombin tekrar açıldığında aynı konum/ölçek/sırayla yüklenir.
- **US-D2 (Kopyalama & Dışa Aktarma):** Var olan kombini kopyalayıp düzenleyebilmeli ve yüksek kaliteli görsel olarak dışa aktarabilmeliyim.
  - *AC:* Kopyalama bağımsız yeni bir `Outfit` kaydı oluşturur; dışa aktarma cihaz galerisine/paylaşım menüsüne temiz editoryal görsel üretir.

### Epic E — Style Diary & Outfit Planner
- **US-E1 (Günlük Kaydı):** Aynı gün içinde birden fazla kombin kaydı ekleyebilmeli, kişi/konum/etkinlik/hava/ruh hali/not girebilmeliyim.
  - *AC:* Kayıt varsayılan `Private` oluşturulur; aylık takvim, haftalık görünüm ve kronolojik liste kullanıcının yerel saat dilimine göre gruplanır; kişi ve konum alanları açık izin olmadan paylaşımda gösterilmez.
- **US-E2 (Kombin Planlama & Giyildi İşareti):** Gelecek bir güne veya etkinliğe kombin planlayabilmeli, hatırlatma alabilmeli ve zamanı geldiğinde "Giyildi" olarak işaretleyebilmeliyim.
  - *AC:* `OutfitPlan` ile `StyleDiaryEntry` ayrı tablolarda tutulur; bir planı "Giyildi" işaretlemek idempotent olarak (tekrar tıklamada mükerrer kayıt açmadan) `StyleDiaryEntry` oluşturur ve plan durumunu `Completed` yapar.

### Epic F — Social Wardrobe, Favoriler & Koleksiyonlar
- **US-F1 (Arkadaşlık vs. Takip):** Arkadaşlık isteği gönderip yönetebilmeli, ayrıca başka kullanıcıları tek yönlü takip edebilmeliyim.
  - *AC:* Aynı iki kullanıcı arasında mükerrer aktif/bekleyen arkadaşlık isteği oluşturulamaz (DB unique constraint); arkadaşlık onaylandığında iki yönlü, takip ise tek yönlüdür.
- **US-F2 (Arkadaş Gardırobu & Gizlilik):** Erişim iznim olan arkadaşımın gardırobunu kategorilere göre gezebilmeli, ancak düzenleyememeliyim.
  - *AC:* Sunucu her istekte engel durumu + arkadaşlık + parça `Visibility` kontrolü yapar; `PurchasePrice` dışarıya döndürülmez; yazma/düzenleme istekleri `403 Forbidden` döner.
- **US-F3 (Beğeni vs. Favori Koleksiyonlar):** Bir gönderiyi veya kombini beğenebilir, ayrıca kendi özel ilham koleksiyonuma kaydedebilirim.
  - *AC:* Beğeni sosyal sayaç ve bildirim üretir; favori/koleksiyon kişiseldir ve varsayılan `Private`tır; aynı kullanıcı aynı öğeyi iki kez beğenemez veya aynı koleksiyona mükerrer ekleyemez.

### Epic G — Privacy, Safety & Analytics
- **US-G1 (Engelleme ve Gizlilik Değişikliği):** Bir kullanıcıyı engellediğimde veya gardırop görünürlüğümü `Public`'ten `Private`'a çektiğimde içeriğime erişim anında kesilmelidir.
  - *AC:* Engellenen kullanıcı ile içerik/profil/arama/feed erişimi çift taraflı kesilir; görünürlük düşürüldüğünde mevcut önbellek ve medya erişim yetkileri güncellenir/iptal edilir.
- **US-G2 (Wardrobe Analytics):** Gardırobumun değerini, kullanım oranını ve *cost per wear* metriklerini görebilmeliyim.
  - *AC:* Farklı para birimleri ayrı satırlarda/gruplarda raporlanır (örn. TRY ve USD ayrı toplanır); `wearCount == 0` parçalar için `costPerWear = null` (veya "Henüz giyilmedi") gösterilir, sıfıra bölme hatası oluşmaz.

---

## 5. Ekran Listesi ve Navigasyon Akışı

Ekran listesi ve görsel hiyerarşi detayı [docs/DESIGN_SYSTEM.md](docs/DESIGN_SYSTEM.md) dosyasında tanımlanmıştır. Özet akış:

- **Auth Stack:** Welcome -> Sign In / Sign Up -> Email Verification -> Forgot/Reset Password -> Onboarding (Skip / Complete)
- **Main Bottom Tab Navigation (5 Sekme):**
  1. **Home:** Editoryal günün özeti, bugünün planlanan kombini, hızlı Style Diary / Outfit Planner erişimi, Wardrobe Analytics özet kartı, son ilhamlar.
  2. **Wardrobe:** Dijital gardırop ızgarası, kategori/durum/renk/mevsim/stil filtreleri, kıyafet detay & giyilme geçmişi.
  3. **Create (Action Sheet / Modal Hub):**
     - Kıyafet Ekle (Kamera / Galeri / Manuel)
     - Kombin Oluştur (Outfit Studio)
     - Günlük Kaydı Ekle (Style Diary)
     - Sosyal Gönderi Paylaş (Create Post)
  4. **Social:** Kronolojik Sosyal Akış, Keşfet & Kullanıcı Arama, Arkadaşlık İstekleri, Arkadaş Gardırobu Görüntüleyici, Gönderi Detay & Yorumlar.
  5. **Profile:** Kullanıcı profili, takipçi/arkadaş sayıları, kendi kombinleri, Wardrobe Analytics tam ekranı, kısayollar (Friends, Favorites & Collections, Notifications, Settings).
- **Yardımcı / Stack Ekranları:** Style Diary (Takvim / Haftalık / Liste), Outfit Planner (Takvim / Etkinlik / Hatırlatma), Outfit Studio Canvas, Notifications, Friends Management, Favorites & Collections, Privacy & Notification Settings, Account Export/Delete, Moderation Report Modal.

---

## 6. Uluslararasılaştırma (i18n) ve Yerelleştirme

- İlk günden itibaren **Türkçe (`tr`)** ve **İngilizce (`en`)** tam sözlük desteği.
- Sayı, tarih, saat ve para birimi biçimlendirmesi `Intl.DateTimeFormat` ve `Intl.NumberFormat` üzerinden kullanıcının aktif `locale` ve `timezone` ayarına göre yapılır.
- Tüm tarih/saat verileri API <-> DB arasında UTC (`ISO 8601` / `timestamptz`) taşınır; günlük ve planlama kayıtlarında `entryLocalDate` / `plannedLocalDate` (`YYYY-MM-DD`) ayrıca saklanır.
