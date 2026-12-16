# WearDiary — Gizlilik, Veri Koruma ve Moderasyon Politikası (Privacy)

**Sürüm:** 1.0 (Phase 0 Baseline)  
**Uyumluluk Hedefleri:** KVKK (6698), GDPR, Apple App Store & Google Play UGC Guidelines  
**Tarih:** 2026-12-14

---

## 1. Dört Seviyeli Görünürlük Modeli

Profil, gardırop, kıyafet, kombin ve sosyal gönderiler için standart görünürlük seviyeleri:

| Seviye | Kimler Erişebilir? |
| --- | --- |
| `Private` | Yalnızca içerik sahibi |
| `FriendsOnly` | İçerik sahibi + onaylanmış karşılıklı arkadaşlar (`Friendship.Status == Accepted`) |
| `FollowersOnly` | İçerik sahibi + onaylanmış arkadaşlar + takipçiler (`UserFollow`) |
| `Public` | Engellenmemiş tüm kimliği doğrulanmış (veya izinli) kullanıcılar |

> **Temel İlke:** Profilin `Public` olması, kullanıcının kişisel `StyleDiary`'sinin, tüm `Wardrobe` envanterinin veya finansal verilerinin herkese açık olduğu anlamına **kesinlikle gelmez**. Her kaynak kendi görünürlük alanını ve alan bazlı gizlilik maskesini taşır.

---

## 2. Varsayılan Gizlilik Matrisi (Phase 2 Default-Deny Güncellemesi)

| Veri / Kaynak | Varsayılan Görünürlük | Paylaşım & Sızıntı Koruması |
| --- | --- | --- |
| **Profile** | `FriendsOnly` | Yalnızca sahip ve onaylı arkadaşlara açık; Phase 6 öncesi yalnızca sahip görür (`default-deny`). |
| **Wardrobe** | `Private` | Kullanıcı açıkça değiştirmediği sürece yalnızca sahip erişebilir. |
| **Outfit** | `Private` | Kullanıcı açıkça değiştirmediği sürece yalnızca sahip erişebilir. |
| **Style Diary Kaydı** | `Private` | Kullanıcı açıkça paylaşım seçmedikçe yalnızca sahip görür. |
| **Favorite Collections** | `Private` | Kullanıcı koleksiyonunu açıkça paylaşmadıkça gizlidir. |
| **Satın Alma Fiyatı & Tarihi** | `Private` (Owner-only) | Arkadaş gardırobunda ve sosyal paylaşımda her zaman hariç tutulur. |
| **Kişisel Notlar (Personal Notes)** | `Private` (Owner-only) | Asla sosyal gönderiye veya başka kullanıcı API yanıtlarına taşınmaz. |
| **Kişi & Konum Bilgisi (People & Locations)** | `Private` | Sosyal gönderiye dönüştürülse bile açık onay verilmedikçe gizlidir. |
| **Outfit Planner** | `Private` (Owner-only) | Gelecek planları yalnızca sahibe özeldir. |

> **Çelişki Çözümü Notu (Phase 2):** Phase 0 taslağında yer alan "Kıyafet/Kombin için `FriendsOnly` veya `Private` önerisi", gizlilik öncelikli `default-deny` ilkesi gereği kesin olarak **`Private`** başlangıç varsayılanına sabitlenmiştir.

---

## 3. Engelleme (UserBlock) Kuralları

Kullanıcı A, Kullanıcı B'yi engellediğinde (`UserBlock` oluşturulduğunda):
1. **Çift Yönlü İzolasyon:** A, B'nin; B de A'nın profilini, gönderilerini, yorumlarını, kombinlerini, gardırobunu ve arama sonuçlarını göremez.
2. **İlişki Temizliği:** Aralarındaki aktif `Friendship` ve her iki yöndeki `UserFollow` kayıtları otomatik sonlandırılır.
3. **Etkileşim Yasağı:** Yorum atma, beğenme, arkadaşlık isteği gönderme veya takip etme `403/404` ile reddedilir.

---

## 4. Gizlilik Değişikliğinde Erişim & Cache Güncelleme

Kullanıcı bir kıyafeti, kombini, profili veya koleksiyonu daha kısıtlı bir görünürlüğe çektiğinde (örn. `Public` → `Private`):
1. `UserPrivacySettings.MediaAccessVersion` veya ilgili kaynağın access versiyonu artırılır.
2. Kısa ömürlü imzalı medya URL'leri / media proxy erişim kontrolü yeni versiyonu doğruladığı için eski bağlantılar geçersiz kalır.
3. Varsa sunucu tarafı `ICacheService` (ve ileride Redis) ilgili anahtarları invalidate eder.
4. Feed ve arama sorguları anlık DB görünürlük/engel filtresiyle çalıştığı için gizlenen içerik hemen kaybolur.

---

## 5. KVKK & GDPR Hakları

1. **Veri Minimizasyonu:** Onboarding soruları tamamen opsiyoneldir; zorunlu olmayan kişisel veri toplanmaz.
2. **Kişisel Verileri Dışa Aktarma (`GET /api/v1/account/export`):**
   - Kullanıcı profili, gardırop kayıtları, kombin düzenleri, günlük kayıtları, planlar, koleksiyonlar ve sosyal gönderilerini yapılandırılmış JSON (+ medya indeks listesi) paketi olarak indirebilir.
3. **Hesap Silme (`DELETE /api/v1/users/me`):**
   - Çift adımlı doğrulama (şifre veya güncel OAuth re-auth) sonrası tüm refresh token'lar iptal edilir.
   - Kişisel profil, günlük, plan, gardırop kayıtları ve object storage'daki tüm kullanıcı görselleri silinir/anonimleştirilir.
   - Uygulama içi bildirimi ve yasal saklama sınırları dışındaki veriler temizlenir.

---

## 6. App Store & Google Play UGC Güvenliği

Sosyal içerik barındıran tüm mobil uygulamalar için zorunlu olan aşağıdaki mekanizmalar MVP'de yer alır:
- Her gönderi, yorum ve profilde tek dokunuşla **Raporla (`POST /reports`)** ve **Engelle (`POST /blocks/{userId}`)** seçenekleri.
- Gönderi sahibinin kendi gönderisindeki uygunsuz yorumu silebilmesi (`Comment Moderation`).
- Raporlanan içeriklerin admin moderasyon kuyruğuna düşmesi, otomatik eşik (ör. N farklı kullanıcı raporu) ile geçici gizleme ve admin inceleme/kaldırma akışı.
- Kayıt sırasında Kullanım Koşulları ve Gizlilik Politikası açık onayı (sıfır toleranslı taciz/nefret söylemi politikası).

### Phase 2 uygulama sınırı

Profilin varsayılanı FriendsOnly, diğer yedi alanın varsayılanı Private. Arkadaş ve takipçi modülleri yokken bu seviyelerde yalnızca sahip erişebilir. Public profil için de oturum gerekir. Engel denetimi iki yönlüdür. Avatar aracısı her okumada kullanıcı, hedef, engel ve medya sürümünü doğrular. HTTP önbelleği kapalıdır. Önceden indirilmiş bir kopya uzaktan geri alınamaz.

Dışa aktarma yalnızca mevcut hesap kapsamını içerir. Silme ve saklama sınırları [uygulama raporunda](PHASE2.md) açıklanmıştır.
