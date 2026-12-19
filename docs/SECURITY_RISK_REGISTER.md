# Güvenlik risk kaydı · 19 Aralık 2026

## Mobil bağımlılıklar

Tam tarama 22 orta → 22 orta. npm audit --omit=dev 20 orta → 20 orta. Her iki taramada yüksek ve kritik sayısı sıfır. 22 paket kaydı beş kök duyuruyu ve bu paketlere bağımlı üst paketleri kapsar. Onaylı Expo/Jest patch seti sonrası 19 Aralık 2026’da sayılar değişmedi. Duyuruların etkileri aşağıda gruplanmıştır. Üst paketlerin sürüm aralığı npm tarafından bağımlılık zinciri üzerinden hesaplanır. Her sürümün her duyurudan etkilendiği varsayılmamalı.

| Kod | Kaynak | Etkilenen aralık | İlk yama | Etki |
| --- | --- | --- | --- | --- |
| A1 | glob [GHSA-3g3m-2fjr-6pw4](https://github.com/advisories/GHSA-3g3m-2fjr-6pw4) | `>=9.0.0 <13.0.7` | 13.0.7 / 14.0.2 | İptal edilen dizin taraması sürebilir |
| A2 | glob [GHSA-qxr8-q827-836c](https://github.com/advisories/GHSA-qxr8-q827-836c) | `>=13.0.5 <=14.0.5` | 14.0.6 | Hariç tutma kalıplarında kaynak tüketimi |
| A3 | glob [GHSA-c6wh-w8c3-cv3g](https://github.com/advisories/GHSA-c6wh-w8c3-cv3g) | `<=14.0.5` | 14.0.6 | Bazı dizin adlarında hariç tutma kuralı atlanabilir |
| A4 | minimatch [GHSA-g3hv-75wg-m249](https://github.com/advisories/GHSA-g3hv-75wg-m249) | `>=7.0.0 <11.0.1` | 11.0.1 | Kalıp işleme sırasında aşırı kaynak tüketimi |
| A5 | minimatch [GHSA-c859-jr93-m5j4](https://github.com/advisories/GHSA-c859-jr93-m5j4) | `>=7.4.0 <=11.0.7` | 11.0.8 | Kaçış işlemi beklenmedik eşleşme üretebilir |

## Paket envanteri

Prod sütunu npm’in --omit=dev taramasındaki görünürlüğü gösterir. Jest paketlerinin burada görünmesi uygulamada cihaz üzerinde çalıştıklarını kanıtlamaz. D doğrudan, T geçişli bağımlılığı ifade eder. Her satırın etki ve uyumluluk kararı son sütundaki gruba bağlıdır.

| Paket | Sürüm (önce → sonra) | npm aralığı | Duyuru zinciri | Tür | Prod | Kullanım ve karar |
| --- | --- | --- | --- | --- | --- | --- |
| @expo/fingerprint | 0.22.0 | `>=0.11.12-canary-20250303-4dba60e` | A4, A5 | T | Evet | E |
| @jest/core | 30.5.2 | `>=30.5.0` | A1, A2, A3, A4, A5 | T | Evet | J |
| @jest/expect | 30.5.2 | `>=30.5.0` | A1, A2, A3, A4, A5 | T | Evet | J |
| @jest/globals | 30.5.2 | `>=30.5.0` | A1, A2, A3, A4, A5 | T | Evet | J |
| @jest/reporters | 30.5.2 | `>=30.5.0` | A1, A2, A3, A4, A5 | T | Evet | J |
| @jest/transform | 29.7.0, 30.5.2 | `>=25.1.0` | A1, A2, A3, A4, A5 | T | Evet | J |
| @react-native/jest-preset | 0.88.2 | `*` | A1, A2, A3, A4, A5 | T | Hayır | J |
| babel-jest | 29.7.0, 30.5.2 | `>=25.1.0` | A1, A2, A3, A4, A5 | T | Evet | J |
| babel-plugin-istanbul | 6.1.1, 8.0.0 → 6.1.1, 8.0.2 | `>=5.1.2` | A1, A2, A3, A4, A5 | T | Evet | J |
| expo | 58.1.3 → 58.1.4 | `>=53.0.0-canary-20241211-61c49bd` | A4, A5 | D | Evet | E |
| glob | 10.5.0, 13.0.7, 7.2.3 | `<=14.0.5` | A1, A2, A3, A4, A5 | T | Evet | G |
| jest | 30.5.2 | `>=30.5.0` | A1, A2, A3, A4, A5 | D | Evet | J |
| jest-circus | 30.5.2 | `>=30.5.0` | A1, A2, A3, A4, A5 | T | Evet | J |
| jest-cli | 30.5.2 | `>=30.5.0` | A1, A2, A3, A4, A5 | T | Evet | J |
| jest-config | 30.5.2 | `>=30.5.0` | A1, A2, A3, A4, A5 | T | Evet | J |
| jest-expo | 58.0.16 → 58.0.17 | `>=56.0.1` | A1, A2, A3, A4, A5 | D | Hayır | J |
| jest-resolve-dependencies | 30.5.2 | `>=30.5.0` | A1, A2, A3, A4, A5 | T | Evet | J |
| jest-runner | 30.5.2 | `>=30.5.0` | A1, A2, A3, A4, A5 | T | Evet | J |
| jest-runtime | 30.5.2 | `>=30.5.0` | A1, A2, A3, A4, A5 | T | Evet | J |
| jest-snapshot | 30.5.2 | `>=30.5.0` | A1, A2, A3, A4, A5 | T | Evet | J |
| minimatch | 10.2.6, 9.0.9 | `7.0.0 - 11.0.7` | A4, A5 | T | Evet | G |
| test-exclude | 6.0.0, 7.0.2 | `>=5.2.0` | A1, A2, A3, A4, A5 | T | Evet | J |

### Etki, uyumluluk ve önerilen işlemler

- **E · Expo** — Expo doğrudan çalışma zamanı bağımlılığıdır. Fingerprint proje girdilerini derleme sırasında işler. Uygulama formlarının dosya eşleme kalıplarına veri aktardığı bir yol görülmedi. Yerel ve CI derleme girdileri açısından risk sürüyor. SDK 58.1.4 korunuyor. Expo 52’ye dönüş reddedildi. SDK 58 uyumlu bir fingerprint sürümünde minimatch 11.0.8 veya daha yenisi desteklendiğinde güncelle.
- **J · Test ve kapsam araçları** — Jest, dönüşüm ve kapsam raporu zinciri. Çalışma zamanı erişimi düşük, güvenilmeyen proje veya PR girdilerinde CI etkisi olası. Korumalı sırları PR işlerine verme. Jest 30.5.2 ve jest-expo 58.0.17 ile uyumlu bir üst paket yaması doğrulanmadı. Jest 30.4.2 ve jest-expo 56 önerileri geriye geçiştir. Desteklenen sürüm çıktığında test ve paketlemeyi tekrar çalıştır.
- **G · Ortak dosya araçları** — glob 7, 10 ve 13 ile minimatch 9 ve 10 dallarında kurulu sürümler ilgili ana sürümün son yayınları. Glob 13.0.7 A1 için yamalıdır ancak diğer glob duyuruları sürer. Tüm bulgular için glob en az 14.0.6 ve minimatch en az 11.0.8 gerektirir. Geçişli paketler bu ana sürümleri kabul etmiyor. Zorunlu override, eski glob çağrı biçimini bozabilir. Üst paket desteğini bekle. Tek başına yüklü minimatch 11.0.13 diğer kopyaları düzeltmez.
- İzole kuru çalıştırma ve kilit dosyası denemesinin ardından npm audit fix --ignore-scripts ile uyumlu babel-plugin-istanbul 8.0.2 yaması alındı. --force kullanılmadı. CI yüksek ve kritik bulgularda durmalıdır. Tüm açık kayıtları bir sonraki Expo/Jest yamasında ve yayın öncesi tekrar tara.

## Diğer açık riskler

- Harici sağlayıcıların gerçek kimlik kanıtı, Apple relay ve yetki iptali doğrulaması bekliyor. [Kurulum](OAUTH_SETUP.md).
- Dağıtık istek sınırlama, SMTP hata telafisi, silme kuyruğu kesinti testi, yetim medya, yedek saklama ve hukuki onaylar yayın öncesi açık. [Kontrol listesi](RELEASE_CHECKLIST.md).
- Avatar upload DB commit sonucu belirsizse yeni blob’lar bilerek silinmiyor; orphan medya cleanup/izleme production öncesi netleştirilmeli.
- Account deletion için kullanıcı-initiated cancellation endpoint’i yok (yalnızca domain status enum’unda `Cancelled` mevcut); ürün kararı ve API kapsamı netleştirilmeli.
- Expo Router’da `/home` route’u yok (`(tabs)/index` gerçek home). Yanlış deep-link `--/home` Unmatched Route verir; deep-link şeması/redirect dokümante edilmeli.
- Yerel görüntüler, uygulama günlükleri ve test posta kutusu Git dışında kalmalıdır. Geçmişte sızan sırların döndürülmesi ayrı bir operasyon gerektirir.

## Phase 2 Quality Gate notu (19 Aralık 2026)

- Doğrulandı: backend `dotnet test backend/WearDiary.sln -c Release` (Domain 16, Application 13, Infrastructure 2, Api Integration 18 = 49 test) yeşil. Mobile `npm test -- --runInBand` 7/27, `npm run typecheck`, `npm run lint`, `npx expo-doctor` 20/20 yeşil.
- Doğrulandı (API): geçici kullanıcı ile register/verify/login/onboarding/complete/refresh/me akışı yerel API + Mailpit üzerinden geçti.
- Kısmi: iPhone 16e simulator’da welcome/login/register/verify/forgot/reset ekranları screenshot ile doğrulandı; gerçek form girişiyle UI login/onboarding/home geçişi manuel adım gerektirir.
- Tamamlanamadı (kısıt): gerçek Google/Apple OAuth, gerçek cihaz E2E, distributed rate limit, production SMTP/TLS, push, store metadata.

