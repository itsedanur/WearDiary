# WearDiary — Tasarım Sistemi, Ekran Listesi ve Navigasyon Mimarisi

**Tasarım Dili:** Luxury Fashion Editorial — Minimalist, Zarif, Sıcak Nötr, Görsel Odaklı  
**Tarih:** 2026-12-14

---

## 1. Renk Paleti ve Design Token'lar

| Token Adı | Hex Kodu | Rolü & Kullanım Alanı |
| --- | --- | --- |
| `color.bg.canvas` (**Ivory**) | `#FAF7F2` | Ana sayfa ve editoryal ekran arka planı |
| `color.surface.sand` (**Sand**) | `#EAE0D4` | Kart yüzeyleri, input arka planları, ikincil paneller |
| `color.accent.taupe` (**Taupe**) | `#B29B87` | İkincil vurgu, ince kenarlıklar (`1px`), aktif olmayan ikon vurgusu, etiketler |
| `color.brand.mocha` (**Mocha**) | `#655549` | İkincil metinler, alt başlıklar, aktif zarif buton/ikon vurguları |
| `color.ink.espresso` (**Espresso**) | `#292521` | Ana başlıklar, birincil butonlar, yüksek kontrastlı gövde metinleri |

### Anlamsal (Semantic) Renk Genişletmeleri (Paletle Uyumlu)
- `color.semantic.success`: `#4E6B56` (Muted Sage — onay ve başarı banner'ları)
- `color.semantic.warning`: `#A67B43` (Warm Ochre — kuru temizleme/terzi uyarıları)
- `color.semantic.error`: `#9E4742` (Terracotta Crimson — form hataları, silme aksiyonları)
- `color.overlay.scrim`: `rgba(41, 37, 33, 0.45)` (Espresso tabanlı modal karartması)

> **Kontrast Kuralı:** Espresso (`#292521`) üzerinde Ivory (`#FAF7F2`) metin oranı WCAG AAA (> 12:1) sağlar. Taupe (`#B29B87`) hiçbir zaman küçük gövde metni rengi olarak kullanılmaz; yalnızca dekoratif çizgi, badge arka planı veya kalın büyük vurguda kullanılır.

---

## 2. Tipografi Sistemi

- **Display & Başlık Ailesi (Serif):** `Playfair Display` (Google Fonts — **SIL Open Font License 1.1**, ticari mobil uygulama dağıtımı ücretsiz ve izinli; sistem fallback: `Georgia`) — Editorial başlıklar, sezon başlıkları, onboarding mesajları.
- **Genel Arayüz & Gövde Ailesi (Sans-Serif):** `Plus Jakarta Sans` (Google Fonts — **SIL Open Font License 1.1**, ticari mobil uygulama dağıtımı ücretsiz ve izinli; sistem fallback: `SF Pro` / `Roboto`) — Okunabilir etiketler, formlar, sayısal analitik (`tabular-nums`).

| Token | Font | Boyut / Satır Yüksekliği | Kullanım |
| --- | --- | --- | --- |
| `type.editorial.h1` | Serif SemiBold | `32px / 38px` | Onboarding, Profil ve Koleksiyon başlıkları |
| `type.editorial.h2` | Serif Medium | `24px / 30px` | Bölüm başlıkları, Outfit Studio başlığı |
| `type.ui.title` | Sans SemiBold | `18px / 24px` | Kart başlıkları, modal başlıkları |
| `type.ui.body` | Sans Regular | `15px / 22px` | Açıklamalar, günlük notları |
| `type.ui.caption` | Sans Medium | `12px / 16px` | Marka, beden, durum rozetleri (`letter-spacing: 0.4px`) |

---

## 3. Boşluk, Oran ve Görsel Odaklılık Kuralları

- **Generous Whitespace:** Ekran kenar boşluğu minimum `20px` (`space.5`), bölümler arası `28px–36px`.
- **Görsel Oranları:** Kıyafet kartları `3:4` dikey editoryal oranda (`border-radius: 12px`, ince `1px` Sand/Taupe çerçeve); Outfit Studio canvas `4:5` oranında.
- **Dashboard Klişelerinden Kaçınma:** Ağır gölgeler, parlak neon grafikler ve sıkışık tablolar kullanılmaz; analitik bileşenleri dergi mizanpajı estetiğinde sunulur.

---

## 4. Zorunlu 6 Ekran Durumu (Screen States)

Her ekran ortak `<ScreenStateContainer />` bileşeni üzerinden aşağıdaki 6 durumu tutarlı biçimde yönetir:
1. **Loading:** Editoryal Ivory/Sand shimmer skeleton kartları (layout sıçramasını önler).
2. **Empty:** Zarif çizgisel illüstrasyon/ikon + kısa i18n açıklaması + net birincil aksiyon ("İlk parçanı ekle").
3. **Error:** `ProblemDetails` dostu hata mesajı + "Tekrar Dene" aksiyonu.
4. **Success:** Başarılı içerik görünümü + aksiyon geri bildirimi (toast/banner).
5. **Offline:** Ağ bağlantısı yokken kalıcı olmayan yumuşak üst şerit + önbelleğe alınmış (TanStack Query cache) salt-okunur görünüm.
6. **Permission Denied:** Kamera/galeri/bildirim izni reddedildiğinde kullanıcıyı ayarlara yönlendiren nazik açıklama; gizli içerikte `403` dostu durum ekranı.

### Erişilebilirlik, Safe Area ve Klavye
- Tüm ekranlarda `react-native-safe-area-context` (`SafeAreaView` / `useSafeAreaInsets`).
- Form ekranlarında `KeyboardAvoidingView` + otomatik input odak kaydırma.
- Dinamik yazı boyutu (`allowFontScaling`), minimum `44x44pt` dokunma hedefi, `accessibilityLabel` ve `accessibilityRole` zorunluluğu.

---

## 5. Ekran Listesi ve Navigasyon Akışı

```mermaid
flowchart TD
    Root["Root Gate (Auth + Onboarding Check)"]
    Root -->|"Unauthenticated"| AuthStack["Auth Stack"]
    Root -->|"Auth & !OnboardingCompleted"| Onboarding["Onboarding Wizard (Atlanabilir)"]
    Root -->|"Ready"| Tabs["Main Bottom Tab Bar (5 Sekme)"]

    AuthStack --> Welcome["Welcome / Editorial Intro"]
    Welcome --> SignIn["Sign In (Email / Google / Apple)"]
    Welcome --> SignUp["Sign Up + Username Check"]
    SignUp --> VerifyEmail["Email Verification"]
    SignIn --> Forgot["Forgot / Reset Password"]

    Tabs --> Home["1. Home Tab"]
    Tabs --> Wardrobe["2. Wardrobe Tab"]
    Tabs --> Create["3. Create Action Sheet"]
    Tabs --> Social["4. Social Tab"]
    Tabs --> Profile["5. Profile Tab"]

    Home --> Diary["Style Diary (Calendar/Week/List)"]
    Home --> Planner["Outfit Planner (Calendar/Event)"]
    Home --> Analytics["Wardrobe Analytics"]

    Wardrobe --> ItemDetail["Clothing Item Detail & Wear History"]
    Wardrobe --> AddItem["Add/Edit Clothing Item"]

    Create --> AddItem
    Create --> Studio["Outfit Studio (Canvas)"]
    Create --> LogDiary["Log Style Diary Entry"]
    Create --> NewPost["Create Social Post"]

    Social --> UserSearch["Discover & Search Users"]
    Social --> UserProfile["User Profile (Public/Friend)"]
    UserProfile --> FriendWardrobe["Friend Wardrobe (Read-Only)"]
    Social --> PostDetail["Post Detail & Comments"]
    Social --> FriendsScreen["Friends & Requests"]

    Profile --> OutfitList["My Outfits"]
    Profile --> Collections["Favorites & Collections"]
    Profile --> Notifications["Notifications Center"]
    Profile --> Settings["Settings (Privacy, Lang, Notif, Export, Delete)"]
```

### Tam Ekran Envanteri (28 Ekran / Modal)
1. Welcome Screen  
2. Sign In Screen  
3. Sign Up Screen  
4. Email Verification Screen  
5. Forgot & Reset Password Screen  
6. Onboarding Flow (Multi-step + Skip)  
7. Home Screen (Editorial Today, Planned Outfit, Quick Diary/Planner, Analytics Teaser)  
8. Wardrobe Grid & Filter Screen  
9. Clothing Item Detail Screen  
10. Add / Edit Clothing Item Screen (Camera / Gallery / Manual)  
11. Outfit Studio Canvas Screen (Drag/Drop/Scale/Rotate/Layers/Background)  
12. Outfit Detail & Export Screen  
13. Style Diary Screen (Monthly Calendar / Weekly / Chronological List + Search)  
14. Style Diary Entry Create / Detail Screen  
15. Outfit Planner Screen (Daily / Weekly / Monthly + Event Assignment)  
16. Create Hub Action Sheet (4 Oluşturma Seçeneği)  
17. Social Feed Screen (Chronological Feed)  
18. Social Post Create Screen  
19. Social Post Detail & Comments Screen  
20. Discover & Search Users Screen  
21. Friends & Requests Screen  
22. External User Profile Screen  
23. Friend Wardrobe & Outfits Viewer Screen (Read-Only)  
24. Favorites & Collections Screen (Collection Grid & Detail)  
25. Wardrobe Analytics Screen  
26. Notifications Center Screen  
27. Profile & My Outfits Screen  
28. Settings Hub (Language TR/EN, Privacy Settings, Notification Preferences, Blocked Users, Data Export, Delete Account) + Report Content Modal
