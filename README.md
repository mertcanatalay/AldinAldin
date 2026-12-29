# AldinAldinAPI

AldinAldin pazaryerinin backend'i: birden fazla satıcı tek bir ortak katalog üzerinden satış yapar. Web uygulaması ([AldinAldinUI](https://github.com/mertcanatalay/AldinAldinUI)) ve mobil uygulama ([AldinAldinMobile](https://github.com/mertcanatalay/AldinAldinMobile)) bu API'yi kullanır.

## Teknolojiler

| | |
| --- | --- |
| Platform | .NET 10, ASP.NET Core Web API |
| Veritabanı | PostgreSQL + EF Core 10 (Npgsql), code-first migration'lar |
| Kimlik | ASP.NET Identity, JWT + refresh token, roller: `Buyer`, `Seller` (`Admin` tanımlı ama paneli yok) |
| Uygulama | MediatR (CQRS), FluentValidation |
| Sepet | Redis (StackExchange.Redis) |
| Anlık bildirim | SignalR (`/hubs/app`): yeni sipariş, durum değişikliği, bildirimler |
| Dosyalar | Cloudinary veya SFTP (`Storage:Provider`) |
| Mail | MailKit SMTP veya yalnızca log (`Mail:Provider`) |
| Loglama | Serilog (+ Seq) |
| Dokümantasyon | Swagger / OpenAPI |

## Başlangıç

Gereksinimler: .NET 10 SDK, PostgreSQL (5432), Redis (6379). Yerelde docker'da çalıştırılabilirler.

```bash
# 1) Kişisel ayarlar: örnek dosyayı kopyalayıp doldurun (bu dosya .gitignore'da)
cp Presentation/AldinAldinAPI.Api/appsettings.Local.example.json Presentation/AldinAldinAPI.Api/appsettings.Local.json

# 2) Veritabanı şeması
dotnet ef database update -p Infrastructure/AldinAldinAPI.Persistence -s Presentation/AldinAldinAPI.Api

# 3) Çalıştırma
dotnet run --project Presentation/AldinAldinAPI.Api     # http://localhost:5084  (Swagger: /swagger)
```

`appsettings.Local.json` içindeki ayarlar:

| Anahtar | Açıklama |
| --- | --- |
| `Token:SecurityKey` | JWT imzalama anahtarı |
| `Cloudinary:*` | Fotoğraf yükleme (`Storage:Provider = Cloudinary` için) |
| `Mail:*` | Varsayılan `Provider: Log`: mailler yalnızca loga yazılır. Gerçek gönderim için `Smtp` + Host/Port/Username/Password (örnek dosyada Gmail örneği var) |
| `Sftp:Password` | `Storage:Provider = Sftp` için |

`appsettings.json` içinde: `ConnectionStrings:PostgreSQL`, `Redis`, web uygulamasının `Cors:Origins` / `Client:Url` adresi (varsayılan `http://localhost:5173`).

## Katmanlar

```
Core/
  AldinAldinAPI.Domain          Entity'ler (Product, Listing, Order, Shipment, Store…), enum'lar, rol sabitleri
  AldinAldinAPI.Application     İş kuralları: Features, DTO'lar, Mapping, Behavior'lar, arayüzler (repository, servisler)
Infrastructure/
  AldinAldinAPI.Persistence     DbContext, EF ayarları, migration'lar, repository'ler
  AldinAldinAPI.Infrastructure  JWT, mail, dosya depolama
  AldinAldinAPI.Redis           Sepet deposu (ICartStore)
  AldinAldinAPI.SignalR         Hub + IRealtimeNotifier
Presentation/
  AldinAldinAPI.Api             Controller'lar, middleware'ler (hata, log bağlamı), Program.cs
```

Bağımlılıklar içe doğru akar: Application yalnızca `ICartStore` ve `IFileStorage` gibi arayüzleri bilir, gerçek uygulamaları Infrastructure sağlar.

### Features düzeni

Her işlem kendi dosyasındadır ve namespace klasörle aynıdır:

```
Application/Features/Orders/
  Commands/    CreateOrder.cs, CancelOrder.cs, UpdateOrderStatus.cs      (veri değiştirenler: command + handler)
  Queries/     GetMyOrders.cs, GetOrderByNo.cs, GetSellerOrdersPage.cs   (veri okuyanlar: query + handler)
  Validators/  CreateOrderValidator.cs, …
```

- Birden çok işlemin kullandığı yardımcılar özellik klasörünün kökündedir: `Products/CatalogFilters.cs`, `Cart/CartService.cs`, `Seller/SellerPaging.cs`, …
- `DTOs/`: her DTO ayrı dosyada.
- `Mapping/`: `x.ToDto()` dönüşümleri, entity başına bir dosya (`partial class Mappings`).

### İsteğin akışı

`Controller → MediatR → LoggingBehavior → ValidationBehavior (FluentValidation, hatada 400 + Türkçe mesajlar) → Handler → Repository/EF → ToDto()`

Hatalar `ExceptionMiddleware` tarafından `{ message, errors }` biçiminde JSON yanıta çevrilir.

Yeni endpoint eklemek: `Features/<Konu>/Queries|Commands/` altına query/command + handler (gerekirse validator) yazın, sonra controller'dan `mediator.Send(...)` ile çağırın. Handler'lar ve validator'lar derlemeden otomatik bulunur.

## Önemli iş kuralları

- **Çok satıcılı katalog**
  - `Product` katalogdaki üründür. `Listing` bir mağazanın o ürün için verdiği tekliftir (fiyat, stok, SKU, kargo).
  - Aynı ürünü birden fazla mağaza satabilir.
  - Öne çıkan teklif sırası: stokta olan → en ucuz → bugün kargoda → mağaza puanı yüksek.
  - Ürünün katalog bilgisini yalnızca ürünü açan satıcı değiştirebilir (`CanEditCatalog`). Diğerleri yalnızca kendi tekliflerini yönetir.
  - Ürün eklerken satıcı önce katalogda arar (barkodla da). Ürün varsa yalnızca teklif verir.
- **Siparişler**
  - Birden çok satıcı içeren siparişte her satıcı için ayrı bir `Shipment` (paket) oluşur.
  - Her satıcı kendi paketini kargolar ve kargo firması ile takip numarasını girer.
  - Alıcı tüm paketleri görür, satıcı yalnızca kendi paketini.
- **İadeler**: alıcı teslim edilmiş ürün için talep açar. Satıcı onaylar ya da reddeder, onaylanan iade geri ödenir.
- **Değerlendirmeler**: yalnızca ürünü satın alıp teslim almış alıcı yorum yapabilir. Satıcı yoruma yanıt verebilir.
- **Favoriler**: ürün ve kullanıcı başına tutulur (`Favorites` tablosu). İstemcinin gönderdiği misafir favorileri girişte birleştirilir (`POST /favorites/merge`).
- **Sepet**: Redis'te (30 gün). Misafir sepeti girişte hesaba birleştirilir.
- **Soft delete**: silinen kayıtlar veritabanında işaretlenerek kalır ve global sorgu filtreleriyle listelerin dışında tutulur.

## Sayfalama

Tüm listeler `PagedResult<T>(Items, Total, Page, PageSize, Counts?, Average?)` döndürür. `Counts` sekme sayılarını (ör. `"Kargoda": 2`), `Average` ortalama puanı taşır.

Parametreler: `?page=1&pageSize=20`. Her liste en büyük sayfa boyutunu sınırlar: katalog 60, satıcı listeleri 100.

Handler kalıbı:
1. Say.
2. Yalnızca o sayfanın Id'lerini çek (sıralı sorgudan).
3. Detayları bu Id'lerle `WithDetails()` ile yükle.

Bu, `Include`'lu sorguda `Skip/Take` kullanmayı önler.

| Endpoint | Not |
| --- | --- |
| `GET /products` | Katalog: kategori, alt kategori, marka, fiyat, arama, sıralama |
| `GET /products/facets` | Filtre sayıları |
| `GET /products/{id}/reviews` | `rating` filtresi, ortalama |
| `GET /stores/{id}/products` | Mağaza sayfası |
| `GET /orders/me`, `GET /returns/me`, `GET /favorites` | Alıcı listeleri (`GET /favorites/ids`: yalnızca kalp ikonları için) |
| `GET /seller/orders \| products \| reviews \| returns \| notifications` | Satıcı paneli, `GET /seller/summary`: menü rozet sayıları |
