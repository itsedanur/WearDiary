# WearDiary — Veritabanı Tasarımı (Database Design)

**Veritabanı:** PostgreSQL 18  
**ORM:** Entity Framework Core 10 (`Npgsql.EntityFrameworkCore.PostgreSQL 10.0.0`)  
**Tarih:** 2026-12-14

---

## 1. Tasarım İlkeleri

1. **UTC Zaman Damgaları:** Tüm `created_at`, `updated_at`, `expires_at`, `worn_at_utc` alanları `timestamptz` (UTC) olarak saklanır. Günlük ve planlama takvim sorguları için ayrıca `local_date` (`date`) ve `timezone_id` (`varchar(64)`) tutulur.
2. **Finansal Hassasiyet:** Tüm fiyatlar `numeric(12,2)` (C# `decimal`) olarak saklanır ve yanında ISO 4217 `currency` (`char(3)`) zorunludur.
3. **Mükerrerliği Önleyen Kısıtlar:** Arkadaşlık, takip, engelleme, beğeni, favori ve plan→günlük dönüşümü veritabanı seviyesinde `UNIQUE` indekslerle korunur.
4. **Görünürlük & Yumuşak Silme:** Kullanıcı içeriği silindiğinde (`deleted_at` + aktif medya temizliği) ilişkili feed ve koleksiyon görünümlerinden anında düşer; denormalize sayaçlar transactional güncellenir.

---

## 2. Entity-Relationship (ER) Diyagramı

```mermaid
erDiagram
    USERS ||--o| USER_PROFILES : has
    USERS ||--o| USER_PRIVACY_SETTINGS : configures
    USERS ||--o{ REFRESH_TOKENS : owns
    USERS ||--o{ EXTERNAL_LOGINS : links
    USERS ||--o{ CLOTHING_ITEMS : owns
    USERS ||--o{ OUTFITS : creates
    USERS ||--o{ STYLE_DIARY_ENTRIES : logs
    USERS ||--o{ OUTFIT_PLANS : schedules
    USERS ||--o{ SOCIAL_POSTS : publishes
    USERS ||--o{ FAVORITE_COLLECTIONS : owns
    USERS ||--o{ NOTIFICATIONS : receives
    USERS ||--o{ NOTIFICATION_PREFERENCES : configures
    USERS ||--o{ PUSH_DEVICES : registers

    OUTFITS ||--o{ OUTFIT_ITEMS : contains
    CLOTHING_ITEMS ||--o{ OUTFIT_ITEMS : used_in

    STYLE_DIARY_ENTRIES }o--o| OUTFITS : references
    STYLE_DIARY_ENTRIES ||--o{ STYLE_DIARY_ITEMS : includes
    CLOTHING_ITEMS ||--o{ STYLE_DIARY_ITEMS : worn_in

    OUTFIT_PLANS }o--o| OUTFITS : plans
    OUTFIT_PLANS }o--o| STYLE_DIARY_ENTRIES : converts_to

    USERS ||--o{ FRIENDSHIPS : requests_or_receives
    USERS ||--o{ USER_FOLLOWS : follows_or_followed
    USERS ||--o{ USER_BLOCKS : blocks_or_blocked

    SOCIAL_POSTS }o--o| OUTFITS : showcases
    SOCIAL_POSTS ||--o{ POST_COMMENTS : has
    SOCIAL_POSTS ||--o{ CONTENT_LIKES : receives
    FAVORITE_COLLECTIONS ||--o{ FAVORITE_ITEMS : archives
    USERS ||--o{ MODERATION_REPORTS : submits
```

---

## 3. Entity ve İlişki Kataloğu

### 3.1 Kimlik, Profil, Onay, Gizlilik ve Hesap Yaşam Döngüsü Modülü (Phase 2)

| Entity | Temel Alanlar | İlişkiler & Kısıtlar |
| --- | --- | --- |
| **`users`** | `id (uuid PK)`, `email`, `email_normalized (unique)`, `email_verified (bool)`, `email_verified_at_utc`, `username (varchar(30))`, `username_normalized (varchar(30), unique)`, `password_hash (text nullable)`, `status (Active/Disabled/PendingDeletion/Deleted)`, `token_version (int)`, `created_at_utc`, `updated_at_utc`, `deleted_at_utc` | `email_normalized` ve `username_normalized` üzerinde unique index; OAuth kullanıcılarında `password_hash` null olabilir. |
| **`user_profiles`** | `user_id (uuid PK/FK)`, `first_name (varchar(80))`, `last_name (varchar(80) nullable)`, `display_name (varchar(120))`, `bio (varchar(500) nullable)`, `city (varchar(100) nullable)`, `avatar_storage_key (nullable)`, `avatar_thumbnail_storage_key (nullable)`, `avatar_media_version (int)`, `onboarding_current_step (enum)`, `onboarding_completed (bool)`, `onboarding_completed_at_utc`, `created_at_utc`, `updated_at_utc` | 1-1 `users` (`Cascade`). |
| **`user_settings`** | `user_id (uuid PK/FK)`, `preferred_language (tr/en)`, `timezone_id (varchar(64))`, `updated_at_utc` | 1-1 `users`. |
| **`user_privacy_settings`** | `user_id (uuid PK/FK)`, `profile_visibility (default FriendsOnly)`, `wardrobe_visibility (default Private)`, `outfit_visibility (default Private)`, `style_diary_visibility (default Private)`, `favorite_collections_visibility (default Private)`, `purchase_price_visibility (default Private)`, `personal_notes_visibility (default Private)`, `people_and_locations_visibility (default Private)`, `media_access_version (int)`, `updated_at_utc` | 1-1 `users`. `Visibility` enum: `Private`, `FriendsOnly`, `FollowersOnly`, `Public`. |
| **`user_style_preferences`** | `id (uuid PK)`, `user_id (FK)`, `preference_type (Style/UsageGoal)`, `value (varchar(64))`, `created_at_utc` | `UNIQUE(user_id, preference_type, value)`. |
| **`user_consents`** | `id (uuid PK)`, `user_id (FK)`, `consent_type (TermsOfService/PrivacyNotice/Marketing)`, `granted (bool)`, `document_version (varchar(32))`, `recorded_at_utc`, `withdrawn_at_utc (nullable)` | Pazarlama onayı varsayılan `false`. |
| **`refresh_tokens`** | `id (uuid PK)`, `user_id (FK)`, `token_hash (varchar(128), unique)`, `family_id (uuid)`, `device_name`, `expires_at_utc`, `revoked_at_utc`, `revoked_reason`, `replaced_by_token_id (uuid nullable)`, `created_at_utc` | Reuse detection için `family_id` ve `expires_at_utc` indeksleri. |
| **`email_verification_tokens`** | `id (uuid PK)`, `user_id (FK)`, `token_hash (varchar(128), unique)`, `email_normalized`, `expires_at_utc`, `used_at_utc`, `invalidated_at_utc`, `created_at_utc` | Tek kullanımlık, süreli ve resend cooldown indeksli. |
| **`password_reset_tokens`** | `id (uuid PK)`, `user_id (FK)`, `token_hash (varchar(128), unique)`, `expires_at_utc`, `used_at_utc`, `invalidated_at_utc`, `created_at_utc` | Tek kullanımlık ve süreli. |
| **`external_logins`** | `id (uuid PK)`, `user_id (FK)`, `provider (Google/Apple)`, `provider_subject (varchar(255))`, `provider_email`, `is_private_relay_email (bool)`, `created_at_utc` | `UNIQUE(provider, provider_subject)`. |
| **`user_blocks`** | `blocker_id (FK)`, `blocked_id (FK)`, `created_at_utc` | Composite PK `(blocker_id, blocked_id)`, `CHECK (blocker_id <> blocked_id)`. |
| **`account_deletion_requests`** | `id (uuid PK)`, `user_id (FK)`, `status (Pending/Completed/Cancelled)`, `requested_at_utc`, `completed_at_utc`, `retention_notes` | KVKK/GDPR denetlenebilir silme durumu. |

### 3.2 Digital Wardrobe Modülü

| Entity | Temel Alanlar | İlişkiler & Kısıtlar |
| --- | --- | --- |
| **`clothing_items`** | `id (uuid PK)`, `user_id (FK)`, `name (varchar(120))`, `description (varchar(1000))`, `category (enum)`, `subcategory (varchar(80))`, `brand (varchar(100))`, `colors (text[])`, `size (varchar(32))`, `material (varchar(100))`, `season (enum)`, `style (varchar(64))`, `purchase_price (numeric(12,2) nullable)`, `currency (char(3) nullable)`, `purchase_date (date nullable)`, `image_url`, `thumbnail_url`, `image_storage_key`, `visibility (enum)`, `clothing_status (enum)`, `wear_count (int default 0)`, `last_worn_at_utc (timestamptz nullable)`, `created_at`, `updated_at`, `deleted_at` | `category`: `Tops, Bottoms, Dresses, Outerwear, Shoes, Bags, Jewelry, Accessories, Sportswear, Other`. `clothing_status`: `Available, InLaundry, AtDryCleaner, AtTailor, Archived, Donated, Sold`. `CHECK (purchase_price IS NULL OR currency IS NOT NULL)`. `wear_count` ve `last_worn_at_utc` yalnızca `StyleDiaryEntry` mutasyonlarıyla transactional güncellenir. |

### 3.3 Outfit Studio Modülü

| Entity | Temel Alanlar | İlişkiler & Kısıtlar |
| --- | --- | --- |
| **`outfits`** | `id (uuid PK)`, `user_id (FK)`, `name (varchar(120))`, `description (varchar(1000))`, `tags (text[])`, `category (varchar(64))`, `season (enum)`, `event_type (varchar(64))`, `background_style (jsonb)`, `layout_data (jsonb)`, `preview_image_url`, `visibility (enum)`, `copied_from_outfit_id (uuid nullable)`, `created_at`, `updated_at`, `deleted_at` | `layout_data`: Canvas boyut referansı ve katman dizisi (`itemId`, `x`, `y`, `scale`, `rotation`, `zIndex`, `opacity`, `flipX`). |
| **`outfit_items`** | `id (uuid PK)`, `outfit_id (FK)`, `clothing_item_id (FK)`, `z_index (int)` | `UNIQUE(outfit_id, clothing_item_id)` veya aynı parçanın katman referansı için indeks; kıyafet bazlı "bu kıyafet hangi kombinlerde var" sorgusunu hızlandırır. |

### 3.4 Style Diary & Outfit Planner Modülü

| Entity | Temel Alanlar | İlişkiler & Kısıtlar |
| --- | --- | --- |
| **`style_diary_entries`** | `id (uuid PK)`, `user_id (FK)`, `outfit_id (uuid FK nullable)`, `worn_at_utc (timestamptz)`, `local_date (date)`, `timezone_id (varchar(64))`, `location (varchar(160) nullable)`, `people (text[])`, `event_name (varchar(120) nullable)`, `occasion (varchar(80) nullable)`, `weather_summary (varchar(80) nullable)`, `mood (varchar(64) nullable)`, `personal_notes (text nullable)`, `photo_urls (text[])`, `visibility (enum default Private)`, `is_shared_to_social (bool)`, `allow_location_in_share (bool default false)`, `allow_people_in_share (bool default false)`, `created_at`, `updated_at`, `deleted_at` | Aynı günde (`local_date`) birden fazla kayıt desteklenir. İndeks: `(user_id, local_date)`. Varsayılan `visibility = Private`. |
| **`style_diary_items`** | `style_diary_entry_id (FK)`, `clothing_item_id (FK)` | Composite PK `(style_diary_entry_id, clothing_item_id)`. Giyilme sayısı hesaplamasının tek gerçek kaynağıdır. |
| **`outfit_plans`** | `id (uuid PK)`, `user_id (FK)`, `outfit_id (uuid FK nullable)`, `planned_local_date (date)`, `timezone_id (varchar(64))`, `event_name (varchar(120) nullable)`, `occasion (varchar(80) nullable)`, `reminder_at_utc (timestamptz nullable)`, `reminder_sent (bool default false)`, `status (Planned/Worn/Cancelled)`, `worn_diary_entry_id (uuid FK nullable)`, `notes (varchar(500))`, `created_at`, `updated_at` | `worn_diary_entry_id` üzerinde unique filtered index (`WHERE worn_diary_entry_id IS NOT NULL`) ile mükerrer günlük kaydı engellenir. |

### 3.5 Social Wardrobe, Favoriler, Güvenlik ve Bildirimler

| Entity | Temel Alanlar | İlişkiler & Kısıtlar |
| --- | --- | --- |
| **`friendships`** | `id (uuid PK)`, `requester_id (FK)`, `addressee_id (FK)`, `pair_low_user_id (uuid)`, `pair_high_user_id (uuid)`, `status (Pending/Accepted/Declined/Cancelled)`, `responded_at`, `created_at` | `CHECK (requester_id <> addressee_id)`. Aktif/bekleyen kayıtlar için `UNIQUE(pair_low_user_id, pair_high_user_id) WHERE status IN ('Pending','Accepted')` — çift yönlü mükerrer isteği veritabanında engeller. |
| **`user_follows`** | `follower_id (FK)`, `followee_id (FK)`, `created_at` | Composite PK `(follower_id, followee_id)`, `CHECK (follower_id <> followee_id)`. Tek yönlü ilişki. |
| **`user_blocks`** | `blocker_id (FK)`, `blocked_id (FK)`, `created_at` | Composite PK `(blocker_id, blocked_id)`, `CHECK (blocker_id <> blocked_id)`. |
| **`social_posts`** | `id (uuid PK)`, `author_id (FK)`, `post_type (OOTD/OutfitShare/StyleTip/WardrobeShare/Inspiration/CreatorPost)`, `outfit_id (uuid FK nullable)`, `diary_entry_id (uuid FK nullable)`, `caption (varchar(2000))`, `tags (text[])`, `photo_urls (text[])`, `visibility (enum)`, `like_count (int)`, `comment_count (int)`, `is_hidden_by_moderation (bool)`, `created_at`, `updated_at`, `deleted_at` | Kronolojik feed indeksi: `(created_at DESC, id DESC) WHERE deleted_at IS NULL AND is_hidden_by_moderation = false`. |
| **`post_comments`** | `id (uuid PK)`, `post_id (FK)`, `author_id (FK)`, `content (varchar(1000))`, `is_hidden_by_moderation (bool)`, `created_at`, `updated_at`, `deleted_at` | İndeks: `(post_id, created_at ASC)`. |
| **`content_likes`** | `id (uuid PK)`, `user_id (FK)`, `target_type (Post/Outfit/ClothingItem)`, `target_id (uuid)`, `created_at` | `UNIQUE(user_id, target_type, target_id)` — mükerrer beğeni imkânsızdır. |
| **`favorite_collections`** | `id (uuid PK)`, `user_id (FK)`, `name (varchar(80))`, `description (varchar(300))`, `visibility (enum default Private)`, `created_at`, `updated_at`, `deleted_at` | Kullanıcı özel koleksiyonları (`Office Inspiration`, `Summer Looks`, vb.). Varsayılan `Private`. |
| **`favorite_items`** | `id (uuid PK)`, `collection_id (FK)`, `user_id (FK)`, `target_type (Post/Outfit/ClothingItem)`, `target_id (uuid)`, `created_at` | `UNIQUE(collection_id, target_type, target_id)` — aynı koleksiyona aynı öğe ikinci kez eklenemez. |
| **`moderation_reports`** | `id (uuid PK)`, `reporter_id (FK)`, `target_type (User/Post/Comment)`, `target_id (uuid)`, `reason (enum)`, `details (varchar(1000))`, `status (Pending/UnderReview/ResolvedActionTaken/Dismissed)`, `reviewed_by_admin_id (uuid nullable)`, `resolution_notes`, `created_at`, `reviewed_at` | Spam önleme için kısa sürede aynı hedefe tekrar raporlama kontrolü. |
| **`notifications`** | `id (uuid PK)`, `user_id (FK)`, `actor_id (uuid nullable)`, `type (8 enum değeri)`, `target_type`, `target_id`, `payload (jsonb)`, `is_read (bool)`, `created_at` | İndeks: `(user_id, is_read, created_at DESC)`. |
| **`notification_preferences`** | `user_id (uuid PK/FK)`, `friend_request (bool)`, `friend_accepted (bool)`, `new_follower (bool)`, `outfit_like (bool)`, `clothing_like (bool)`, `new_comment (bool)`, `outfit_reminder (bool)`, `event_reminder (bool)`, `updated_at` | 8 bildirim türü ayrı ayrı toggle edilir. |
| **`push_devices`** | `id (uuid PK)`, `user_id (FK)`, `expo_push_token (varchar(255), unique)`, `platform (iOS/Android)`, `is_active (bool)`, `updated_at` | Cihaz bazlı push yönetimi. |

## Phase 2 migration doğrulaması

`20261216013657_Phase2AuthUsersPrivacyOnboarding` migration’ı yerel PostgreSQL 18 üzerinde uygulandı. EF kaydı public.__ef_migrations_history içindedir. Modelde refresh token iptal zamanı, tek kullanımlık kodların kullanım ve iptal zamanları, kullanıcı token sürümü ve avatar sürümü eşzamanlı güncelleme kontrolünde kullanılır. Bunlar mevcut sütunların EF eşlemeleridir. Ayrı bir şema sıfırlama veya ikinci başlangıç migration’ı gerekmez.
