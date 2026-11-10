# Архітектура BuyKo

## Огляд

```
Браузер
  │  http://localhost:4200
  ▼
Angular 22 (dev-сервер)  ── /api, /images ──►  ASP.NET Core API (.NET 10), http://localhost:5080
                                                 │
                                                 ├─ Controllers   BuyKo.Api       HTTP: маршрути, валідація, статуси
                                                 ├─ Services      BuyKo.Services  бізнес-логіка, DTO
                                                 └─ DbServices    BuyKo.Data      доступ до даних
                                                       │
                                                       ▼
                                                 InMemoryDatabase + SeedData (зараз)
                                                 EF Core + БД (далі)
```

## Бекенд

Три шари, кожен в окремому проєкті:

| Шар | Проєкт | Відповідає за | Не робить |
|---|---|---|---|
| Controller | `BuyKo.Api` | маршрути `api/v1/*`, валідацію вводу, HTTP-статуси, ProblemDetails | бізнес-логіку, доступ до даних |
| Service | `BuyKo.Services` | правила (мінімальна ціна, порядок пропозицій, пагінація), мапінг Entity → DTO | HTTP, SQL |
| DbService | `BuyKo.Data` | фільтр, сортування, skip/take, завантаження навігацій | бізнес-правила |

- Контролери не залежать від `BuyKo.Data`, а `BuyKo.Services` не залежить від ASP.NET Core.
  Обидва правила перевіряє `BuyKo.Tests/ArchitectureTests.cs`.
- `Program.cs` — composition root: `AddBuyKoServices()` + `AddBuyKoData()`.
- Дані зараз захардкоджені (`BuyKo.Data/InMemory/SeedData.cs`). Перехід на БД змінює лише реалізації `*DbService`.

Потік запиту `GET /api/v1/products?category=cat-food`:
`ProductsController.List` → `ProductService.ListAsync` (перевірка пагінації, нормалізація `q`/`category`)
→ `ProductDbService.SearchAsync` (фільтр + сторінка) → мапінг у `ProductListItemDto` (мін. ціна серед тих, що в наявності)
→ `PagedResult` → JSON.

## Фронтенд

- Angular 22: standalone-компоненти, zoneless, OnPush за замовчуванням, сигнали.
- Дані — через `httpResource` у клієнтах `core/api/*`; моделі — `core/models/api.models.ts`.
- Маршрути: `/` — головна (за макетом `docs/design/index.html`), `/catalog?q=&category=&page=` — пошук і категорії
  (ліниве завантаження).
- Стилі: токени `--bk-*` у `src/styles.css`, стилі компонентів інкапсульовані.

## Запуск у розробці

- F5 (Visual Studio — профіль `http`, VS Code — «BuyKo: API + Angular») запускає API.
  Пакет `Microsoft.AspNetCore.SpaProxy` бачить, що Angular ще не працює, запускає `npm start` у `src/frontend`
  (в окремому вікні консолі) і перенаправляє браузер на :4200. Після зупинки API dev-сервер Angular теж зупиняється.
- Angular dev-сервер проксіює `/api` і `/images` на :5080 (`proxy.conf.json`), тому браузер бачить один origin і CORS не потрібен.
- У dev лише HTTP, без сертифікатів.
- Scalar (`/scalar`) і OpenAPI (`/openapi/v1.json`) доступні тільки в Development.
- Перший запуск на чистій копії: Debug-збірка API сама виконує `npm install` (target `EnsureFrontendPackages`).

## Ухвалені рішення

| # | Рішення | Чому |
|---|---|---|
| 1 | Шари Controller → Service → DbService в окремих проєктах | Межі перевіряє компілятор і тести; простіше підмінити дані |
| 2 | Дані захардкоджені в `InMemoryDatabase` до появи БД | Можна розробляти UI й API, поки не вирішено питання джерел даних |
| 3 | Пошук на старті — лише `q` + `category` + пагінація | Свідоме спрощення MVP; сортування й фільтри — пізніше |
| 4 | SpaProxy замість окремого запуску фронтенду | Один F5 у Visual Studio, VS Code і `dotnet run` |
| 5 | Картинки категорій віддає бекенд, кольори плиток задає фронтенд | Картинка — контент, колір — оформлення |
| 6 | Сесія — HttpOnly-cookie (ASP.NET Core Cookie Authentication), а не JWT | SPA і API з одного origin (через проксі): токени не треба зберігати в JS, немає refresh-логіки; SameSite=Strict і JSON-only ендпоінти захищають від CSRF |
| 7 | Паролі — PBKDF2-SHA256 (100 000 ітерацій, сіль 16 байт), лише в `BuyKo.Services` | Стандартний алгоритм із BCL, без нових залежностей; формат хешу містить кількість ітерацій |
| 8 | Підказки пошуку — від 3 символів, debounce 300 мс на клієнті | Менше запитів і нерелевантних підказок; сервер також відхиляє коротші запити |
| 9 | (план) `POST /optimize` без стану, позиції в тілі запиту | Працює для гостя, легко тестувати на контрольних наборах |
| 10 | (план) Стратегії `minTotalPrice` і `minStores` в контракті одразу | З 3 магазинами `minStores` — перебір 7 підмножин; у загальному випадку — задача покриття множини |
| 11 | Гостьовий кошик у localStorage (`CartStore`: лише `productId + quantity`); (план) серверний — після входу, злиття через `/cart/merge` | Реєстрація не потрібна, щоб скористатися сервісом; ціни не застарівають у кошику |
| 12 | Фасування — окремі товари, об'єднані ключем лінійки `LineKey` | Різні фасування мають різні ціни й не можуть заміняти одне одного в оптимізації (розд. 7.3), але користувачу зручно перемикатися між ними |
| 13 | Ціну за кг/л/шт рахує бекенд (`UnitPrice`) | Це бізнес-правило порівняння; фронтенд лише показує |
