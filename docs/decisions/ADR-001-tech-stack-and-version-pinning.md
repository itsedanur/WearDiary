# ADR-001: Teknoloji Yığını ve Sürüm Sabitleme Politikası

**Durum:** Kabul Edildi  
**Tarih:** 2026-12-14  

## Bağlam
WearDiary uzun vadede gerçek kullanıcıları, abonelikleri ve sosyal etkileşimleri taşıyacak production-ready bir iOS/Android ve ASP.NET Core platformudur. Sürümlerin rastgele veya uyumsuz seçilmesi native build kırılmalarına, güvenlik yaması eksikliklerine ve bakım maliyetine yol açar.

## Karar
1. **Backend:** `.NET 10.0 (LTS, SDK 10.0.405)` + `EF Core 10.0.x` (`Microsoft.EntityFrameworkCore.Design 10.0.16`) + `Npgsql.EntityFrameworkCore.PostgreSQL 10.0.4` + `FluentValidation 12.2.0` + `Microsoft.AspNetCore.OpenApi 10.0.16` + `Scalar.AspNetCore 3.5.0` + `Serilog.AspNetCore 11.0.1` + `Asp.Versioning.Http 10.2.3` + `Azure.Storage.Blobs 12.30.2` + `PostgreSQL 18.x`. (.NET 11 STS yerine 2028 sonuna kadar LTS desteği sunan .NET 10 seçilmiştir; Azure DB for PostgreSQL'de standart destekli PostgreSQL 18 tercih edilmiştir.)
2. **Mobil:** `Expo SDK 58` (`expo 58.1.3`, `React Native 0.88.2`, `React 19.3.0`, `TypeScript strict: true`), `expo-router ~58.1.0`, `TanStack Query 5.108.7`, `Zustand 5.1.0`, `React Hook Form 7.93.0`, `Zod 4.6.7`, `react-native-reanimated 4.7.1`, `react-native-gesture-handler ~3.3.0`, `i18next 27.2.12` + `react-i18next 18.0.3`, `Node.js 24.14.1` (`.nvmrc`).
3. **Sabitleme:** Kök dizinde `global.json` (`10.0.405`), `.nvmrc` (`24.14.1`), `backend/Directory.Packages.props` ile merkezi .NET sürüm yönetimi; `apps/mobile/package.json` içinde Expo uyumluluk tablosuna (`bundledNativeModules.json`) uygun sürüm sabitlemesi + `package-lock.json` kilidi uygulanacaktır.

## Phase 1A Teknik Denetim Güncellemesi (2026-12-14)
- **Registry Doğrulaması:** İlk Phase 0 taslağında tahmin edilen `react-native-reanimated 4.8.x` ve `gesture-handler 3.5.x` sürümlerinin bağımsız en son npm sürümleri olduğu, ancak Expo SDK 58 resmî `bundledNativeModules.json` uyumluluk tablosunun `react-native 0.88.2`, `react 19.3.0`, `react-native-reanimated 4.7.1` ve `react-native-gesture-handler ~3.3.0` gerektirdiği doğrulandı; Expo uyumluluk tablosu esas alındı.
- **NuGet Patch Doğrulaması:** `Npgsql.EntityFrameworkCore.PostgreSQL` `10.0.4`, `Microsoft.AspNetCore.OpenApi` `10.0.16`, `Scalar.AspNetCore` `3.5.0`, `Testcontainers.PostgreSQL` `4.17.0`, `NetArchTest.Rules` `1.3.2` olarak gerçek NuGet registry'den doğrulandı.
- **Test Assertion Kütüphanesi:** `FluentAssertions` v8'in ticari lisans değişikliği nedeniyle ticari proje riskini önlemek için yerleşik xUnit `Assert` (ve gerekirse açık kaynaklı/MIT doğrulama yardımcıları) tercih edilmiştir.
- **Yerel Ortam Notu:** Mevcut makinede `.NET 9.0.203` (ve 6/7/8) SDK'ları bulunmakta olup `.NET 10 SDK` henüz kurulu değildir; kullanıcı onayıyla mevcut SDK'lar kaldırılmadan yan yana kurulacaktır.
