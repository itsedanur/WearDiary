# Phase 2 Production Release Checklist (Ayrı Değerlendirme)

Bu liste **production release** içindir. Development kapanış kriterleri ayrı değerlendirilir; bu listedeki açık maddeler Phase 2 development kapanışını tek başına başarısız saymaz, ancak production release blocker’ıdır.

## 1. Güvenlik ve sır yönetimi
- [ ] `Jwt__SigningKey` production’da güvenli secret store’dan gelir (random >=256-bit, issuer/audience ayrılmış).
- [ ] DB/storage/SMTP credential’ları secret store/managed identity ile sağlanır; `.env` repoda yok.
- [ ] CORS production origin’leri kısıtlı; wildcard yok.
- [ ] HTTPS zorunlu; reverse proxy/TLS/HSTS yapılandırması doğrulandı.
- [ ] Rate limit dağıtık (multi-instance) backend ile doğrulandı.
- [ ] Audit log PII/secret maskelemesi production örnek loglarında doğrulandı.

## 2. Auth/OAuth
- [ ] Google/Apple gerçek provider credentials ve platform ayarları (bundle id, redirect, Apple capability) production için doğrulandı.
- [ ] Google/Apple gerçek cihazda end-to-end login doğrulandı.
- [ ] Apple server-to-server notification / account deletion/consent revoke akışı doğrulandı.
- [ ] Refresh rotation + reuse detection production-benzeri ortamda doğrulandı.

## 3. Veri/migration
- [ ] EF migration production stratejisi: CI’da migration artifact, startup auto-migration yok, backup + rollback planı var.
- [ ] `dotnet ef migrations has-pending-model-changes` release commit’inde temiz.
- [ ] PII/soft-delete/purge saklama politikası hukuk/onaylı; otomatik purge/retention job kapsamı belgelendi.

## 4. Medya/storage
- [ ] Object storage private; signed/authorized access path production’da doğrulandı.
- [ ] EXIF/GPS temizleme ve thumbnail pipeline gerçek upload örnekleriyle doğrulandı.
- [ ] Avatar orphan cleanup (belirsiz commit sonucu) için arka plan temizliği/izleme tanımlandı.
- [ ] Storage kesintisinde deletion retry/alerting gözlemlendi.

## 5. E-posta/hesap akışları
- [ ] SMTP production provider, SPF/DKIM/DMARC doğrulandı.
- [ ] Verify/reset/deletion mail template ve linkleri production domain ile doğrulandı.
- [ ] Account deletion: request, worker retry, idempotency, veri purge kapsamı ve kullanıcı iletişimi doğrulandı.

## 6. Mobil release
- [ ] EAS production build/profile, signing, bundle identifiers doğrulandı.
- [ ] `EXPO_PUBLIC_*` değerleri production endpoint’lerine ayarlı; gizli bilgi yok.
- [ ] Push/notification izin metinleri ve privacy labels store gereksinimleriyle uyumlu.
- [ ] Gerçek cihaz smoke: register/login/verify/reset/onboarding/home/settings/avatar/delete.

## 7. Gözlemlenebilirlik/operasyon
- [ ] Sentry/OTel/structured logs production DSN ve sampling ile aktif.
- [ ] Health checks, alerts, runbook, incident contact tanımlı.
- [ ] Backup restore testi yapıldı.

## 8. Test/kanıt
- [ ] Backend: `dotnet test backend/WearDiary.sln -c Release` yeşil.
- [ ] Mobile: `npm test -- --runInBand`, `npm run typecheck`, `npm run lint`, `npx expo-doctor` yeşil.
- [ ] Güvenlik taraması bulguları gözden geçirildi; kabul edilen riskler kayıtlı.
- [ ] Release notu ve CHANGELOG güncel.
