# AldinAldin UI

AldinAldin pazaryerinin web uygulaması: alıcı mağazası ve **satıcı paneli**. Backend'i [AldinAldinAPI](https://github.com/mertcanatalay/AldinAldinAPI).

React 19 + Vite + TypeScript · MUI 9 · React Router 8 · Axios · material-react-table · SignalR · react-toastify · @zxing/browser

```bash
npm install
npm run dev      # http://localhost:5173
npm run build    # tsc -b + vite build
```

## Backend bağlantısı

`.env.example` dosyasını `.env` olarak kopyalayıp `VITE_API_URL` değerini girin (ör. `http://localhost:5084/api`).

Boş bırakılırsa servisler `src/data/mockData.ts` içindeki örnek verilerle çalışır (mock modu):
- Herhangi bir e-posta/şifre ile alıcı olarak giriş yapılır.
- E-postada `satici` geçiyorsa satıcı paneline giriş yapılır.

Geliştirmede `/api/files/...` fotoğraf adresleri Vite proxy'si ile API'ye yönlendirilir (`vite.config.ts`).

## Klasör yapısı

```
src/
├── api/              axiosClient (token, yenileme, hata mesajları) + services/ (product, order, return, review, favorite, store…)
│                     mockPaging.ts: mock modunda sayfalama
├── components/
│   ├── common/       SectionCard, StatusChip, EmptyState, ListPagination, PageTitle…
│   ├── form/         CategoryPicker, ProductImagesField, BarcodeScanButton (kamerayla barkod okuma)
│   ├── home/         HomeHero (kampanya slaytı)
│   ├── layout/       Header, Footer, AccountSidebar, SellerSidebar, SellerTopbar
│   ├── product/      ProductCard, ProductGrid, FilterSidebar, SubCategoryChips, SortSelect
│   └── seller/       CatalogSearchDialog (katalogdaki mevcut ürüne teklif verme)
├── context/          AuthContext, ShopContext (sepet + favoriler), RealtimeContext (SignalR)
├── data/             Mock veriler, bilgi sayfası metinleri
├── hooks/            useAsync (veri çekme), useDebouncedValue (arama gecikmesi)
├── layouts/          MainLayout, AuthLayout, AccountLayout, SellerLayout
├── pages/
│   ├── web/          Ana sayfa, katalog, ürün detayı, mağaza, sepet, ödeme, sipariş onayı
│   ├── auth/         Giriş, kayıt (alıcı/satıcı), şifremi unuttum
│   ├── account/      Siparişler, kargo takibi, iadeler, adresler, kartlar, favoriler, bildirimler
│   └── seller/       Dashboard, siparişler, ürünler, ürün formu, iadeler, değerlendirmeler, bildirimler, hesap
├── routes/           router (lazy sayfalar), guard'lar (RequireAuth / GuestOnly / rol)
├── theme/            Tasarım token'ları + MUI teması
├── types/            Ortak TypeScript tipleri (Paged<T>, Product, Order…)
└── utils/            Biçimlendirme, sabitler, katalog sorgusu (toCatalogQuery)
```

## Temel davranışlar

- **Katalog ve listeler**
  - Filtreleme, sıralama ve sayfalama sunucuda yapılır. Katalogda sayfa numarası URL'de tutulur.
  - Listeler `ListPagination` kullanır, boş listelerde `EmptyState` gösterilir.
- **Favoriler**
  - Giriş yapmış alıcı: favoriler sunucuda tutulur, kalp ikonları yalnızca Id listesini çeker.
  - Misafir: favoriler localStorage'da tutulur ve girişte hesaba aktarılır.
- **Sepet**: misafir sepeti girişte hesaba birleştirilir.
- **Satıcı paneli**
  - Siparişler paket bazında kargolanır (kargo firması + takip numarası).
  - İadeler onaylanır ya da reddedilir, satıcı yorumlara yanıt verebilir.
  - Menüdeki rozet sayıları `GET /seller/summary` ile gelir.
- **Ürün ekleme**
  - Dashboard → "Yeni Ürün Ekle" ile yapılır.
  - Önce katalog araması açılır. Ürün varsa satıcı teklif verir, yoksa ürün formu açılır.
  - Barkod alanlarında kamera butonu var (HTTPS veya localhost'ta çalışır).
- **Anlık bildirim**: yeni sipariş ve durum değişiklikleri SignalR ile bildirim olarak düşer.

## Rotalar

| Yol | Sayfa |
| --- | --- |
| `/`, `/products`, `/product/:id`, `/cart`, `/store/:id` | Mağaza |
| `/checkout`, `/order-confirmation/:orderNo` | Ödeme (giriş gerekli) |
| `/login`, `/register`, `/forgot-password`, `/reset-password` | Kimlik doğrulama |
| `/account/*` (orders, orders/:orderNo, orders/:orderNo/tracking, returns, addresses, cards, favorites, notifications) | Hesabım (alıcı) |
| `/about`, `/delivery`, `/returns-policy`, `/faq`, `/contact` | Bilgi sayfaları |
| `/distance-sales-agreement`, `/terms`, `/privacy`, `/cookies` | Yasal metinler (`src/data/infoPages.ts`, taslak) |
| `/forbidden` | Rol yetersizse yönlendirilen sayfa |
| `/seller/*` (orders, orders/:orderNo, products, products/new, products/:id/edit, returns, reviews, notifications, account) | Satıcı paneli (satıcı rolü gerekli) |
