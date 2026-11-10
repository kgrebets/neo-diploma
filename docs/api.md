# BuyKo API — контракт

Базовий URL: `/api/v1`. Формат JSON, camelCase. Ціни в гривнях (number), час — ISO 8601 в UTC.
Інтерактивна документація: http://localhost:5080/scalar (OpenAPI: `/openapi/v1.json`).

Статуси: ✅ реалізовано (дані поки захардкоджені в бекенді), ⏳ заплановано.

## Загальні правила

- Списки повертаються як `PagedResult`: `{ items, page, limit, totalCount }`. `page` ≥ 1, `limit` від 1 до 50.
- Помилки — ProblemDetails (RFC 7807, `application/problem+json`):
  400 — помилка валідації (поле `errors` з переліком), 404 — ресурс не знайдено.
- Пропозиції «немає в наявності» (`inStock: false`) не враховуються в мінімальній ціні й оптимізації.
- Картинки віддає бекенд за відносними шляхами (`/images/...`); у dev їх проксіює Angular.

## Каталог (публічні)

### ✅ `GET /categories`

Усі категорії в порядку показу.

```json
[
  { "id": 1, "slug": "cat-food", "name": "Корм для котів", "imageUrl": "/images/categories/cat-food.svg", "productCount": 4 }
]
```

### ✅ `GET /stores`

Підключені магазини. `lastSyncAt` — коли востаннє оновлювали дані магазину.

```json
[
  { "id": 1, "name": "Магазин A", "websiteUrl": "https://store-a.example", "logoUrl": null, "lastSyncAt": "2026-11-09T06:00:00+00:00" }
]
```

### ✅ `GET /products?q=&category=&page=1&limit=20`

Пошук і сторінка категорії одним ендпоінтом. Усі параметри необов'язкові.

| Параметр | Тип | Опис |
|---|---|---|
| `q` | string | Текст; шукається в назві й бренді без урахування регістру |
| `category` | string | `slug` категорії, напр. `cat-food`. Невідомий slug дає порожній список |
| `page` | int | Номер сторінки, від 1 (за замовчуванням 1, максимум 10 000) |
| `limit` | int | Розмір сторінки, 1–50 (за замовчуванням 20) |

Порядок поки фіксований (за `id`). Сортування й інші фільтри з'являться пізніше.

```json
{
  "items": [
    {
      "id": 1,
      "name": "Royal Canin Indoor 27, сухий корм для котів, 2 кг",
      "brand": "Royal Canin",
      "categorySlug": "cat-food",
      "imageUrl": "/images/categories/cat-food.svg",
      "packSize": { "value": 2, "unit": "kg" },
      "minPrice": 598,
      "offersCount": 3
    }
  ],
  "page": 1,
  "limit": 20,
  "totalCount": 4
}
```

- `minPrice` — найнижча ціна серед пропозицій у наявності; `null`, якщо товару немає в наявності ніде.
- `offersCount` — кількість магазинів, де товар є в наявності.
- `packSize.unit`: `kg`, `g`, `l`, `ml`, `pcs`.
- Поки в товарів немає власних фото, `imageUrl` — картинка категорії.

### ✅ `GET /products/{id}`

Сторінка товару з пропозиціями всіх магазинів: спершу ті, що в наявності, від дешевшої;
`isBest: true` — найнижча ціна серед тих, що в наявності (їх може бути кілька). 404, якщо товару немає.

```json
{
  "id": 1,
  "name": "Royal Canin Indoor 27, сухий корм для котів, 2 кг",
  "brand": "Royal Canin",
  "category": { "id": 1, "slug": "cat-food", "name": "Корм для котів" },
  "imageUrl": "/images/categories/cat-food.svg",
  "packSize": { "value": 2, "unit": "kg" },
  "description": null,
  "offers": [
    { "storeId": 3, "storeName": "Магазин C", "price": 598, "oldPrice": 649, "inStock": true,
      "url": "https://store-c.example/products/1", "updatedAt": "2026-11-09T06:00:00+00:00", "isBest": true },
    { "storeId": 2, "storeName": "Магазин B", "price": 642, "oldPrice": null, "inStock": true,
      "url": "https://store-b.example/products/1", "updatedAt": "2026-11-09T06:00:00+00:00", "isBest": false }
  ]
}
```

## Заплановано

| Статус | Ендпоінт | Опис |
|---|---|---|
| ⏳ | `GET /autocomplete?q=&limit=7` | Підказки в пошуку: товари (з мінімальною ціною), категорії, бренди |
| ⏳ | `POST /optimize` | Оптимізація кошика, без стану (контракт нижче) |
| ⏳ | `GET /cart` | Серверний кошик залогіненого користувача |
| ⏳ | `PUT /cart/items/{productId}` `{ quantity }` | Додати товар або змінити кількість (ідемпотентно) |
| ⏳ | `DELETE /cart/items/{productId}`, `DELETE /cart` | Прибрати позицію, очистити кошик |
| ⏳ | `POST /cart/merge` `{ items }` | Злити гостьовий кошик (localStorage) із серверним після входу |
| ⏳ | `POST /auth/register` `{ email, name, password }` | Реєстрація |
| ⏳ | `POST /auth/login` `{ email, password }` | Вхід, у відповідь токени |
| ⏳ | `POST /auth/refresh`, `POST /auth/logout` | Оновити access-токен, відкликати refresh-токен |
| ⏳ | `GET /auth/me` | Поточний користувач (ім'я в хедері) |
| ⏳ | `POST /auth/request-password-reset` `{ email }` | Лист для скидання пароля; завжди 202 |
| ⏳ | `POST /auth/reset-password` `{ email, token, newPassword }` | Новий пароль за токеном з листа |
| ⏳ | `GET /go/{offerId}` | Редирект 302 у магазин із записом переходу (метрики) |
| ⏳ | `POST /admin/stores/{id}/sync`, `GET /admin/sync-runs` | Ручний запуск імпорту, журнал імпортів (роль Admin) |
| ⏳ | `GET /admin/matches?status=pending`, `POST /admin/matches/{id}/approve` і `/reject` | Ручна перевірка сумнівних зіставлень товарів (роль Admin) |

### ⏳ Чернетка контракту `POST /optimize`

Приймає позиції в тілі запиту, тому однаково працює для гостя й залогіненого і легко тестується
на контрольних наборах (розд. 13.3 опису проєкту).

```json
{
  "strategy": "minTotalPrice",
  "items": [
    { "productId": 1, "quantity": 2 },
    { "productId": 7, "quantity": 1 },
    { "productId": 4, "quantity": 3 }
  ]
}
```

- `strategy`: `minTotalPrice` (мінімальна сума) або `minStores` (мінімум магазинів).
- Рівні суми: для `minTotalPrice` перемагає варіант з меншою кількістю магазинів, для `minStores` — з меншою сумою.

```json
{
  "strategy": "minTotalPrice",
  "currency": "UAH",
  "total": 1841,
  "storesCount": 2,
  "bestSingleStoreTotal": 1868,
  "savings": 27,
  "stores": [
    {
      "storeId": 3, "storeName": "Магазин C", "subtotal": 1196,
      "items": [ { "productId": 1, "name": "…", "quantity": 2, "unitPrice": 598, "lineTotal": 1196,
                   "url": "https://store-c.example/products/1", "priceUpdatedAt": "2026-11-09T06:00:00+00:00" } ]
    },
    {
      "storeId": 2, "storeName": "Магазин B", "subtotal": 645,
      "items": [ { "productId": 7, "name": "…", "quantity": 1, "unitPrice": 645, "lineTotal": 645,
                   "url": "https://store-b.example/products/7", "priceUpdatedAt": "2026-11-09T06:00:00+00:00" } ]
    }
  ],
  "unavailable": [ { "productId": 4, "name": "…", "reason": "noOffers" } ]
}
```

- `bestSingleStoreTotal` — найдешевший варіант купити все доступне в одному магазині (`null`, якщо такого магазину немає);
  `savings` — різниця з `total`. Це і цифра для UI, і базова стратегія для порівняння (розд. 13.5).
- `unavailable` — сценарій 4: товар не підміняється іншим, а явно показується як відсутній.
