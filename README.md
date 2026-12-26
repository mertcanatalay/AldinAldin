# AldinAldin UI

The web app of the AldinAldin marketplace: the buyer storefront and the **seller panel**. Its backend is [AldinAldinAPI](https://github.com/mertcanatalay/AldinAldinAPI).

React 19 + Vite + TypeScript · MUI 9 · React Router 8 · Axios · material-react-table · SignalR · react-toastify · @zxing/browser

```bash
npm install
npm run dev      # http://localhost:5173
npm run build    # tsc -b + vite build
```

## Backend connection

Copy `.env.example` to `.env` and set `VITE_API_URL` (e.g. `http://localhost:5084/api`).

If it is left empty, the services run on the sample data in `src/data/mockData.ts` (mock mode):
- Any email/password logs in as a buyer.
- An email containing `satici` logs in to the seller panel.

In development, the `/api/files/...` photo addresses are forwarded to the API by Vite's proxy (`vite.config.ts`).

## Folder structure

```
src/
├── api/              axiosClient (token, refresh, error toasts) + services/ (product, order, return, review, favorite, store…)
│                     mockPaging.ts: paging in mock mode
├── components/
│   ├── common/       SectionCard, StatusChip, EmptyState, ListPagination, PageTitle…
│   ├── form/         CategoryPicker, ProductImagesField, BarcodeScanButton (camera barcode reading)
│   ├── home/         HomeHero (campaign slider)
│   ├── layout/       Header, Footer, AccountSidebar, SellerSidebar, SellerTopbar
│   ├── product/      ProductCard, ProductGrid, FilterSidebar, SubCategoryChips, SortSelect
│   └── seller/       CatalogSearchDialog (make an offer on an existing catalog product)
├── context/          AuthContext, ShopContext (cart + favorites), RealtimeContext (SignalR)
├── data/             Mock data, info page texts
├── hooks/            useAsync (data fetching), useDebouncedValue (search delay)
├── layouts/          MainLayout, AuthLayout, AccountLayout, SellerLayout
├── pages/
│   ├── web/          Home, catalog, product detail, store, cart, checkout, order confirmation
│   ├── auth/         Login, register (buyer/seller), forgot password
│   ├── account/      Orders, cargo tracking, returns, addresses, cards, favorites, notifications
│   └── seller/       Dashboard, orders, products, product form, returns, reviews, notifications, account
├── routes/           router (lazy pages), guards (RequireAuth / GuestOnly / role)
├── theme/            Design tokens + MUI theme
├── types/            Shared TypeScript types (Paged<T>, Product, Order…)
└── utils/            Formatting, constants, catalog query (toCatalogQuery)
```

## Main behaviors

- **Catalog and lists**
  - Filtering, sorting and paging run on the server. The catalog page number is kept in the URL.
  - The lists use `ListPagination`, and empty lists show `EmptyState`.
- **Favorites**
  - Logged-in buyer: favorites live on the server, and the heart icons only fetch the Id list.
  - Guest: favorites are kept in localStorage and moved to the account on login.
- **Cart**: the guest cart is merged into the account on login.
- **Seller panel**
  - Orders are shipped per parcel (carrier + tracking number).
  - Returns are approved or rejected, and the seller can reply to reviews.
  - The menu badge counts come from `GET /seller/summary`.
- **Adding a product**
  - Done from the Dashboard → "Yeni Ürün Ekle".
  - A catalog search opens first. If the product exists, the seller makes an offer; if not, the product form opens.
  - Barcode fields have a camera button (works on HTTPS or localhost).
- **Real-time**: new orders and status changes arrive as notifications through SignalR.

## Routes

| Path | Page |
| --- | --- |
| `/`, `/products`, `/product/:id`, `/cart`, `/store/:id` | Storefront |
| `/checkout`, `/order-confirmation/:orderNo` | Checkout (login required) |
| `/login`, `/register`, `/forgot-password`, `/reset-password` | Authentication |
| `/account/*` (orders, orders/:orderNo, orders/:orderNo/tracking, returns, addresses, cards, favorites, notifications) | My account (buyer) |
| `/about`, `/delivery`, `/returns-policy`, `/faq`, `/contact` | Info pages |
| `/distance-sales-agreement`, `/terms`, `/privacy`, `/cookies` | Legal texts (`src/data/infoPages.ts`, draft) |
| `/forbidden` | Redirect when the role is insufficient |
| `/seller/*` (orders, orders/:orderNo, products, products/new, products/:id/edit, returns, reviews, notifications, account) | Seller panel (seller role required) |
