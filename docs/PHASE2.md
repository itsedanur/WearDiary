# WearDiary · Phase 2 doğrulama raporu

16 Aralık 2026 · Yerel geliştirme · **Development tamamlandı (quality gate geçti, 19 Aralık 2026)** · Yayın/production onayı verilmedi

> **Kapanış notu:** Phase 2 development açısından tamamlandı. Manuel simulator UI doğrulaması ve production release blocker maddeleri kapatılmadı; ayrı takiptedir (`docs/RELEASE_CHECKLIST.md`, `docs/SECURITY_RISK_REGISTER.md`).

## Kapsam ve dosyalar

Depoda başlangıç commit’i yok. Aşağıdaki envanter bu çalışma sırasında düzenlenen veya eklenen dosya gruplarını gösterir. Git geçmişinden daha önceki geliştirmelerin sahipliği belirlenemiyor.

| Alt aşama | Uygulama ve kanıt |
| --- | --- |
| 2A | Domain altında UserSettings, UserPrivacySettings ve mevcut 12 model. Infrastructure altında Persistence/Configurations ve Stores. Mevcut EF migration tekrar üretilmedi. |
| 2B | Application/Features/Auth, Abstractions/Security, Infrastructure/Sessions.cs, AccountMail.cs, DependencyInjection.cs, Api/Program.cs ve Endpoints/AccountEndpoints.cs. |
| 2C | Infrastructure/ProviderVerifier.cs, Application/Abstractions/Auth, mobil ProviderButtons.tsx ve app.config.ts. Harici hesap testi açık. |
| 2D | Infrastructure/Storage/AzureBlobMediaStorageService.cs, AvatarProcessor.cs ve Application/Features/Users. |
| 2E | UserAccountService, IUserStore, EfUserStore ve UserAccountContracts. Kimliği doğrulanmış erişim ve çift yönlü engel kontrolü. |
| 2F | apps/mobile/app/_layout.tsx, (auth)/access.tsx, src/features/auth, src/services/apiClient.ts, src/types/api.ts, paket ve kilit dosyaları. |
| 2G | (onboarding)/setup.tsx, src/features/onboarding, src/features/profile, src/features/home, src/i18n ve assets/atelier.png. |
| 2H | src/features/settings, Api/DeletionWorker.cs, Middleware/GlobalExceptionHandler.cs, AccountRulesTests, AvatarTests, AccountTests, ApiFoundationIntegrationTests, tests/session.test.ts ve tests/account.test.tsx. |

[API kataloğu](API_SPECIFICATION.md) 11 kimlik işlemi, 19 kullanıcı işlemi ve bir hesap dışa aktarma işlemi içerir. Sistem sürümüyle toplam 32 OpenAPI işlemi doğrulandı. [Gizlilik matrisi](PRIVACY.md) ile istenen varsayılanlar uyumluydu. Önceki fazların planlanan sosyal erişim kuralları bu aşamada ilişki kanıtı oluşturmaz.

## Yerel çalışma

- PostgreSQL 18.7 üzerinde `weardiary_dev` veritabanına `20261216013657_Phase2AuthUsersPrivacyOnboarding` için EF’nin idempotent SQL çıktısı uygulandı. Geçmiş tablosunda kayıt doğrulandı. Reset yapılmadı. Normalize kullanıcı adı ve e-posta, token hash’leri ve sağlayıcı/subject tekildir. Engel anahtarı iki kullanıcıdan oluşur. Süre sonu indeksleri vardır. EF model karşılaştırması bekleyen şema değişikliği göstermedi. CLI 10.0.4 ve runtime 10.0.16 farkı uyarı üretiyor.
- Yerelde `docker compose --profile api up -d --build` ile servisler açılır. Yeni bir veritabanında önce bağlantı bilgisini gizli ortam değişkeninden sağlayıp backend içinde `dotnet ef database update -p src/WearDiary.Infrastructure -s src/WearDiary.Api` çalıştır. Üretimde gözden geçirilmiş migration dağıtımı gerekir.
- [Sağlık](http://localhost:5080/health/ready), [Mailpit](http://localhost:8025), [Expo Web](http://localhost:8081) ve [OpenAPI](http://localhost:5080/openapi/v1.json). Yerel Mailpit SMTP 1025. Gerçek kullanıcı verilerini test ortamına aktarma. Sonraki çalıştırmalarda mobil dizininde `npx expo start --lan`, ardından iOS için i ve web için w kullanılır. Aynı ağdaki telefon için Metro QR kodu ve gerektiğinde `EXPO_PUBLIC_API_BASE_URL=http://<Mac-LAN-IP>:5080` kullanılır. LAN üzerinde gerçek kimlik bilgileriyle HTTP kullanma.
- Development ortamında eksik veya örnek JWT anahtarı için süreçte rastgele anahtar oluşturulur. API yeniden başlarsa access token geçersizleşebilir. Staging ve production için güvenli kaynaktan rastgele en az 256 bitlik `Jwt__SigningKey`, ayrı issuer ve audience sağla. SMTP için `Email__SmtpHost`, `Email__SmtpPort`, `Email__FromAddress`, `Email__UseSsl`, gerektiğinde `Email__Username` ve `Email__Password` sağla. Harici SMTP için TLS gerekir.
- E-posta doğrulaması 24 saat, yeniden gönderim beklemesi 60 saniye ve sıfırlama kodu bir saattir. Geçerli akış Mailpit’teki kodu ilgili alana yapıştırır. `weardiary://access?screen=verify` ve `weardiary://access?screen=reset` yalnızca ekran seçer. Kodu URL’ye, loglara veya analitiğe koyma. Üretimde Universal Links ve Android App Links alan adı doğrulaması ile tek kullanımlık kod teslimini ayrıca test et.
- Kullanıcı adı 3–30 ASCII harf, rakam, nokta veya alt çizgi içerir. Baş ve son karakter alfanümeriktir. Ayrılmış adlar Username.cs içindedir. E-posta ve kullanıcı adı kırpılır, kültürden bağımsız küçük harfe dönüştürülür. Şifre ASP.NET Core Identity ile hash’lenir. E-posta doğrulanmadan oturum verilmez.
- JWT’de imza, algoritma, issuer, audience ve ömür doğrulanır. Her istek kullanıcı durumunu, token sürümünü ve etkin oturum ailesini denetler. Varsayılanlar 15 dakika ve 30 gün olup Jwt__AccessTokenMinutes ve Jwt__RefreshTokenDays ile yönetilir. Refresh token rastgele üretilir, SHA-256 özeti saklanır. Tekrar kullanım ve eşzamanlı çakışma aileyi iptal eder. Mobil yenileme istekleri paylaşılır. Native saklama SecureStore, web saklama sekme belleğidir. Web yenilenince tekrar giriş gerekir. Çıkışta sorgu önbelleği temizlenir. Ağ yokken yerel çıkış sunucudaki iptali garanti etmez.
- Avatar için 5 MiB, her kenarda 32–4096 piksel ve tek kare sınırı vardır. SkiaSharp dosyayı çözer, yönü düzeltir ve ortadan kare kırpar. Metadata kopyalamadan en fazla 1024 ve 192 piksel JPEG üretir. Azurite private container üzerinde saklanır. Marka ve üçüncü taraf fotoğrafı kullanılmadı. Karşılama görseli bu proje için ImageGen ile üretildi. Yayın öncesi varlık ve lisans incelemesi açık.

## Doğrulama

Release derlemesi (`dotnet build -c Release`) sıfır hata ve uyarı ile tamamlandı. `dotnet test backend/WearDiary.sln -c Release` sonucu: Domain 16, Application 13, Infrastructure 2, API Integration 18 olmak üzere **49 test geçti**. Testcontainers ayrı PostgreSQL üzerinde çalıştı; e-posta teslimi test gelen kutusu/Mailpit ile doğrulandı.

Mobilde 7 suite / 27 Jest testi (`--runInBand`), `tsc --noEmit`, `eslint` ve Expo Doctor 20/20 geçti. `npx expo export --platform all` ile iOS/Android/web bundle üretildi. İmzalı mağaza paketleri üretilmedi.

NuGet vulnerable taraması temiz. `npm audit --omit=dev` 20 moderate / 0 high / 0 critical bildirdi; bulgular Expo/Jest/glob/minimatch zincirindedir ve onaysız update yapılmadı (`docs/SECURITY_RISK_REGISTER.md`).

iPhone 16e (iOS 26.1, Expo Go) simulator smoke: welcome/login/register/verify/forgot/reset ekranları açıldı ve screenshot alındı (`docs/screenshots/phase2/`). Yanlış deep-link `--/home` Unmatched Route verdi; gerçek home route `(tabs)/index` olduğu için bu navigation implementasyon hatası değil, test deep-link hatası olarak kaydedildi. Gerçek UI form girişiyle login/onboarding/home geçişi manuel doğrulama adımı olarak bırakıldı; aynı akış yerel API + Mailpit ile geçici kullanıcı üzerinden doğrulandı.

Yerel HTTP üzerinden sentetik kullanıcı kaydı, Mailpit doğrulaması, giriş, yenileme, profil okuma, gerçek PNG yükleme, korumalı JPEG thumbnail okuma, avatar kaldırma ve çıkış denendi. iPhone 16e üzerinde Expo Go ile giriş, onboarding, Home, yeniden açılış ve profil/ayar navigasyonu gözlemlendi. Xcode UI testi geçici yerel test projesinde çalıştı. Görüntüler sentetik hesaba aittir. Ekran görüntüsü, o ekrandaki tüm eylemlerin test edildiğini göstermez.

Expo Web, Chrome üzerinde 390 × 844 görünümde yeni bir sentetik kullanıcıyla denendi. Gerçek formdan kayıt 202, Mailpit kodunu doğrulama ekranına girerek doğrulama 200, giriş 200, onboarding okuma 200 döndü. Expo Go üzerinde XCUITest kayıt denemesi iOS otomatik güçlü parola katmanında kaldı. Elle ve ilişkili alan adları tanımlanmış Development Build ile tekrar sınanmalı. Bu sonuç mobil kaydın uçtan uca doğrulaması olarak sayılmadı. iOS giriş ve onboarding kontrolü ayrı, önceden doğrulanmış sentetik hesapla yapıldı.

## Silme, saklama ve yayın engelleri

- DELETE metni ile açık onay ve mevcut parola veya aynı provider/subject için son beş dakikada düzenlenmiş kimlik kanıtı gerekir. İlk kayıt PendingDeletion durumuna geçer, erişim kapatılır. Referanslı avatarlar kaldırıldıktan sonra kimlik alanları anonimleştirilir, tokenlar, dış bağlantılar, engeller, onaylar ve stil tercihleri temizlenir. İkinci işlem tamamlanınca durum Completed olur. İki dakikadan eski bekleyen işler beş dakikalık aralıklarla tekrar denenir. Depolama kesintisi sırasında yeniden deneme ayrıca test edilmeli.
- Anonim hesap satırı, hesap kimliği, zamanlar, gizlilik değerleri ve denetim kaydı şu anda otomatik zaman aşımına uğramaz. Mailpit iletileri, yedekler, sağlayıcı kayıtları ve başarısız yüklemelerden kalan sahipsiz nesneler ayrı temizlik gerektirir. Saklama ve silme süreleri hukuk ve operasyon ekipleriyle kesinleştirilmelidir. İlerideki her modül için silme ve dışa aktarma kapsamını genişlet.
- Google için sunucuda OAUTH_GOOGLE_CLIENT_ID, mobilde EXPO_PUBLIC_GOOGLE_WEB_ID, iOS istemci kimliği EXPO_PUBLIC_GOOGLE_IOS_ID ve ters URL şeması EXPO_PUBLIC_GOOGLE_IOS_SCHEME gerekir. Apple için OAUTH_APPLE_CLIENT_ID, EXPO_PUBLIC_APPLE_SIGN_IN=true ve Sign in with Apple yetkisi gerekir. Gerçek cihazda uygun Development Build kullan. Token imzası ve subject doğrulanır. Apple nonce SHA-256 olarak karşılaştırılır. E-posta eşleşmesi hesap birleştirmez. Yeni sağlayıcı hesapları için onay zorunludur. Gerçek sağlayıcı, relay, yeniden kimlik doğrulama ve Apple yetki iptali testleri açık. Apple yetki iptali entegrasyonu ayrıca tamamlanmalı.
- Yayın öncesi sunucuya bağlı tek kullanımlık sağlayıcı challenge, dağıtık rate limiting, SMTP teslim kuyruğu, zamanlama üzerinden hesap keşfi incelemesi, avatar hata telafisi, çevrimdışı iptal stratejisi ve gerçek cihaz erişilebilirlik testleri gereklidir. Şifre sıfırlama ve hesap silme için entegrasyon testi bulunur. Mobilde tüm olumsuz koşullar ve gerçek OAuth uçtan uca kanıtlanmadı.
- Kullanım koşulları ve aydınlatma metni taslaktır. KVKK ve GDPR incelemesi, uygulama dışı silme talebi sayfası, mağaza gizlilik bildirimleri, Apple veri silme ve sağlayıcı yetki iptali yayın kontrolüne eklenmiştir. Hukuki uygunluk iddiası yoktur. [Apple hesap silme](https://developer.apple.com/support/offering-account-deletion-in-your-app/), [Google Play hesap silme](https://support.google.com/googleplay/android-developer/answer/13327111), [GDPR](https://eur-lex.europa.eu/eli/reg/2016/679/oj/eng).
- Teknik başvurular [Google kimlik doğrulama](https://developers.google.com/identity/gsi/web/guides/verify-google-id-token), [Apple doğrulama](https://developer.apple.com/documentation/signinwithapple/verifying-a-user), [Expo SecureStore](https://docs.expo.dev/versions/v58.0.0/sdk/securestore/) ve [korumalı rotalar](https://docs.expo.dev/router/advanced/protected/).

## iPhone 16e ekranları

Görüntüler sadece yerel docs/screenshots/phase2 dizininde tutulur. Git paylaşımı dışında bırakılmıştır.
