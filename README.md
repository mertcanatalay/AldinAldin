# AldinAldin

Çok satıcılı bir e-ticaret pazaryeri. Satıcılar ortak bir ürün kataloğuna teklif verir. Alıcılar web veya mobil uygulamadan aynı hesap, sepet ve favorilerle alışveriş yapar.

![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-4169E1?logo=postgresql&logoColor=white)
![Redis](https://img.shields.io/badge/Redis-DC382D?logo=redis&logoColor=white)
![React](https://img.shields.io/badge/React-19-61DAFB?logo=react&logoColor=black)
![TypeScript](https://img.shields.io/badge/TypeScript-3178C6?logo=typescript&logoColor=white)
![Expo](https://img.shields.io/badge/Expo-58-000020?logo=expo&logoColor=white)

## Projeler

| Klasör | Ne | Teknolojiler |
| --- | --- | --- |
| [**AldinAldinAPI**](AldinAldinAPI) | Backend (REST API + anlık bildirim) | .NET 10, ASP.NET Core, EF Core, PostgreSQL, Redis, SignalR, MediatR, Serilog |
| [**AldinAldinUI**](AldinAldinUI) | Web: alıcı mağazası + satıcı paneli | React 19, Vite, TypeScript, MUI, SignalR |
| [**AldinAldinMobile**](AldinAldinMobile) | iOS / Android uygulaması (yalnızca alıcı) | Expo, React Native, expo-router, TanStack Query, zustand |

Her projenin ayrıntılı kurulumu, klasör yapısı ve mimari notları kendi README'sinde.

## Mimari

```mermaid
flowchart LR
    UI["AldinAldinUI<br/>Web (React)"] -- "REST + JWT" --> API
    MOB["AldinAldinMobile<br/>iOS / Android (Expo)"] -- "REST + JWT" --> API
    API -. "SignalR /hubs/app" .-> UI
    API -. "SignalR /hubs/app" .-> MOB
    API["AldinAldinAPI<br/>.NET 10"] --> PG[(PostgreSQL)]
    API --> RD[(Redis<br/>sepet)]
    API --> FS[["Cloudinary / SFTP<br/>dosyalar"]]
    API --> SEQ[["Seq<br/>loglar"]]
```

API, Clean Architecture ile katmanlara ayrılmış durumda: Domain → Application (CQRS) → Infrastructure → Api. Ayrıntılar [AldinAldinAPI/README.md](AldinAldinAPI/README.md) dosyasında.

## Özellikler

**Alıcı (web + mobil)**
- Katalog, kategori, filtreleme, sıralama, ürün detayı ve yorumlar
- Sepet ve favoriler. Misafirken eklenenler giriş yapınca hesaba aktarılır.
- Ödeme, adres ve kart yönetimi
- Sipariş takibi, kargo takibi, iade talebi
- Anlık bildirimler (SignalR)

**Satıcı (web)**
- Katalogda ürün arayıp teklif verme ya da yeni ürün ekleme (kamerayla barkod okuma destekli)
- Siparişleri paket bazında kargolama (kargo firması + takip numarası)
- İadeleri onaylama veya reddetme, yorumlara yanıt verme
- Yeni siparişler için anlık bildirim

## Hızlı başlangıç

**Gereksinimler:** .NET 10 SDK, Node.js, PostgreSQL (5432), Redis (6379). Seq isteğe bağlı (5341).

```bash
git clone https://github.com/mertcanatalay/AldinAldin.git
cd AldinAldin
```

**1. API**: http://localhost:5084 (Swagger: `/swagger`)
```bash
cd AldinAldinAPI
cp Presentation/AldinAldinAPI.Api/appsettings.Local.example.json Presentation/AldinAldinAPI.Api/appsettings.Local.json
dotnet ef database update -p Infrastructure/AldinAldinAPI.Persistence -s Presentation/AldinAldinAPI.Api
dotnet run --project Presentation/AldinAldinAPI.Api
```

**2. Web**: http://localhost:5173
```bash
cd AldinAldinUI
cp .env.example .env        # VITE_API_URL=http://localhost:5084/api
npm install && npm run dev
```

**3. Mobil**
```bash
cd AldinAldinMobile
cp .env.example .env        # EXPO_PUBLIC_API_URL (Android emülatörde http://10.0.2.2:5084/api)
npm install && npx expo start
```

> Web uygulaması `VITE_API_URL` boş bırakılırsa örnek verilerle (mock modu) çalışır, API kurmadan arayüzü denemek için kullanılabilir.

<details>
<summary>Altyapıyı Docker ile ayağa kaldırmak</summary>

```bash
docker run -d --name aldinaldin-pg    -p 5432:5432 -e POSTGRES_PASSWORD=123456 postgres
docker run -d --name aldinaldin-redis -p 6379:6379 redis
docker run -d --name aldinaldin-seq   -p 5341:80   -e ACCEPT_EULA=Y datalust/seq
```

Şifre `appsettings.json` içindeki varsayılan bağlantı cümlesiyle aynı. Kendi ortamında değiştir.
</details>

## Repo yapısı

```
AldinAldin/
├── AldinAldinAPI/      .NET çözümü (AldinAldinAPI.slnx)
├── AldinAldinUI/       Vite + React projesi
└── AldinAldinMobile/   Expo projesi
```

Bu repo eskiden ayrı olan üç reponun birleşimi. Her projenin commit geçmişi kendi klasöründe korunuyor (`git log -- AldinAldinAPI/`).
