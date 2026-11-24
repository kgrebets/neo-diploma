# BuyKo API — контракт

Базовий URL: `/api/v1`. Формат JSON, camelCase. Ціни в гривнях (number), час — ISO 8601 в UTC.
Інтерактивна документація: http://localhost:5080/scalar (OpenAPI: `/openapi/v1.json`).

Статуси: ✅ реалізовано (дані з PostgreSQL; у розробці — демо-каталог), ⏳ заплановано.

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
- `imageUrl` — фото товару (`/images/{categoryId}/{productId}.webp`, WebP до 600 px), а поки його немає — картинка категорії (`/images/categories/{slug}.svg`). Так само в підказках пошуку й кошику.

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
  "description": "Повнораціонний сухий корм для дорослих котів…",
  "minPrice": 598,
  "maxPrice": 689,
  "unitPriceBase": "kg",
  "attributes": [ { "name": "Тип корму", "value": "Сухий" }, { "name": "Вік тварини", "value": "Дорослі коти 1–7 років" } ],
  "variants": [
    { "id": 27, "packSize": { "value": 400, "unit": "g" }, "minPrice": 185, "isCurrent": false },
    { "id": 1, "packSize": { "value": 2, "unit": "kg" }, "minPrice": 598, "isCurrent": true },
    { "id": 28, "packSize": { "value": 10, "unit": "kg" }, "minPrice": 2745, "isCurrent": false }
  ],
  "offers": [
    { "storeId": 3, "storeName": "Магазин C", "price": 598, "unitPrice": 299, "oldPrice": 649, "inStock": true,
      "url": "https://store-c.example/products/1", "updatedAt": "2026-11-09T06:00:00+00:00", "isBest": true },
    { "storeId": 2, "storeName": "Магазин B", "price": 642, "unitPrice": 321, "oldPrice": null, "inStock": true,
      "url": "https://store-b.example/products/1", "updatedAt": "2026-11-09T06:00:00+00:00", "isBest": false }
  ]
}
```

- `minPrice` / `maxPrice` — діапазон цін серед пропозицій у наявності (`null`, якщо в наявності немає ніде).
- `unitPrice` — ціна за базову одиницю `unitPriceBase`: `kg` (для кг і г), `l` (для л і мл) або `pcs` (за штуку).
  Дає змогу порівнювати різні фасування.
- `offers` — лише пропозиції в наявності, від найдешевшої (`inStock` завжди `true`, поле лишається для сумісності).
  Порожній список — товару зараз немає в жодному магазині.
- `variants` — фасування однієї лінійки товару (від меншого), поточне позначене `isCurrent`. Кожне фасування —
  окремий товар зі своїми пропозиціями. Фасування, якого немає в наявності в жодному магазині, не показується
  (поточне лишається завжди). Порожній список, якщо інших фасувань у наявності немає.
- `attributes` — характеристики в порядку показу.

### ✅ `GET /products/{id}/similar?limit=4`

Альтернативи для сторінки товару: інші товари тієї ж категорії, без фасувань цього ж товару; спершу ті, що є
в наявності й найближчі за ціною. `limit` 1–12 (за замовчуванням 4). Відповідь — масив карток, як `items`
у `GET /products`. 404, якщо товару немає.

### ✅ `GET /autocomplete?q=&limit=7`

Підказки для пошуку в хедері. `q` — 3–100 символів (коротше — 400), `limit` — кількість товарів, 1–10 (за замовчуванням 7).
Категорії (до 3), у назві яких є текст, і товари, де текст є в назві чи бренді: спершу ті, що з нього починаються.
Фронтенд надсилає запит через 300 мс після останнього натискання клавіші.

```json
{
  "categories": [ { "id": 1, "slug": "cat-food", "name": "Корм для котів" } ],
  "products": [
    { "id": 1, "name": "Royal Canin Indoor 27, сухий корм для котів, 2 кг", "brand": "Royal Canin",
      "imageUrl": "/images/categories/cat-food.svg", "minPrice": 598 }
  ]
}
```

## Автентифікація

Сесія — HttpOnly-cookie `buyko.auth` (SameSite=Strict, 14 днів із продовженням), її ставить і знімає API.
Фронтенд токенів не бачить і не зберігає. Користувачі зберігаються в БД (таблиця `users`); у розробці
порожня база отримує демо-акаунт `kostya@gmail.com` / `Qwerty123` (`BuyKo.Data/Seeding/SeedData.cs`).

Відповідь із користувачем (`UserDto`): `{ "id": 1, "email": "kostya@gmail.com", "name": "Костя" }`.

### ✅ `POST /auth/register`

Тіло: `{ "email", "password", "name" }`. Одразу виконує вхід.

- `email` — коректний, до 254 символів; зберігається в нижньому регістрі.
- `password` — 8–100 символів, хоча б одна літера й одна цифра.
- `name` — 2–50 символів.

201 + `UserDto`; 400 — помилки валідації в `errors`, ключі — назви полів JSON (`email`, `password`, `name`);
409 — email уже зареєстровано.

### ✅ `POST /auth/login`

Тіло: `{ "email", "password" }`. 200 + `UserDto` і cookie; 401 «Невірний email або пароль»
(не уточнюємо, що саме не так).

### ✅ `POST /auth/logout`

204, cookie видаляється.

### ✅ `GET /auth/me`

200 + `UserDto`; 401, якщо сесії немає або акаунт зник (наприклад, після перезапуску API).

## Кошик

### ✅ `POST /optimize`

Оптимізація кошика — без стану: кошик приходить у запиті (гостьовий кошик живе в localStorage),
ціни беруться в момент виклику. Тому ендпоінт однаково працює для гостя й залогіненого і легко
перевіряється на контрольних наборах (розд. 13.3 опису проєкту).

Запит — до 50 різних товарів, кількість 1–99; повтор того самого `productId` — 400.

```json
{ "items": [ { "productId": 1, "quantity": 1 }, { "productId": 6, "quantity": 1 }, { "productId": 4, "quantity": 2 } ] }
```

Відповідь містить **обидва плани** одразу (сторінка кошика показує їх поруч):

```json
{
  "currency": "UAH",
  "items": [
    { "productId": 1, "name": "Royal Canin Indoor 27, сухий корм для котів, 2 кг", "categoryName": "Корм для котів",
      "imageUrl": "/images/categories/cat-food.svg", "packSize": { "value": 2, "unit": "kg" }, "quantity": 1,
      "offers": [ { "storeId": 1, "storeName": "Магазин A", "price": 689, "inStock": true, "url": "https://store-a.example/products/1" } ] }
  ],
  "plans": [
    { "strategy": "minTotalPrice", "total": 1177, "storesCount": 2, "stores": [
      { "storeId": 3, "storeName": "Магазин C", "websiteUrl": "https://store-c.example", "subtotal": 598, "units": 1,
        "lines": [ { "productId": 1, "quantity": 1, "unitPrice": 598, "lineTotal": 598, "url": "https://store-c.example/products/1" } ] },
      { "storeId": 1, "storeName": "Магазин A", "websiteUrl": "https://store-a.example", "subtotal": 579, "units": 1,
        "lines": [ { "productId": 6, "quantity": 1, "unitPrice": 579, "lineTotal": 579, "url": "https://store-a.example/products/6" } ] }
    ] },
    { "strategy": "minStores", "total": 1254, "storesCount": 1, "stores": [ { "storeId": 2, "storeName": "Магазин B", "…": "…" } ] }
  ],
  "maxTotal": 1301,
  "bestSingleStoreTotal": 1254,
  "unavailable": [ { "productId": 4, "name": "Whiskas вологий корм…", "imageUrl": "…", "quantity": 2, "reason": "noOffers" } ]
}
```

- **`minTotalPrice`** — мінімальна сума: кожен товар там, де він найдешевший (лише пропозиції в наявності).
  За рівних цін обирається варіант з меншою кількістю магазинів.
- **`minStores`** — мінімум магазинів (задача покриття множини): найменша кількість магазинів, у яких є всі товари;
  серед таких — найдешевший варіант. Якщо вистачає одного магазину, це «все в одному магазині».
- Алгоритм — точний перебір підмножин магазинів (для 3 магазинів — 7 варіантів); понад 16 магазинів —
  жадібне наближення. Код: `BuyKo.Services/Optimization/CartOptimizer.cs`.
- `stores` у плані відсортовані за `subtotal`, від більшого; `units` — кількість упаковок у магазині.
- `items` — товари, які можна купити, з пропозиціями **всіх** магазинів: назва, фото й фасування для рядків плану (рядок «В інших: …» з цих пропозицій сторінка кошика з 2026-11-23 не показує).
- `maxTotal` — вартість за найвищими цінами (база для «Ваша економія»); `bestSingleStoreTotal` — найдешевше
  в одному магазині (`null`, якщо жоден магазин не має всього). Обидва — базові стратегії для порівняння (розд. 13.5).
- `unavailable` — товари поза планами: `noOffers` (ніде немає в наявності — сценарій 4: товар не підміняється
  іншим) або `notFound` (товару більше немає в каталозі).
- Доставка не враховується (розд. 7.4) — інтерфейс про це повідомляє.

## Збережені кошики

Знімки кошика залогіненого користувача, лише на сервері (таблиці `saved_carts`, `saved_cart_items`).
Поточний кошик і далі живе в localStorage. Цін у знімку немає: їх рахує `POST /optimize`, коли збережений кошик
додають до поточного. Окремої назви теж немає: інтерфейс показує дату й час збереження (`createdAt`).
Усі три ендпоінти потребують сесії: без неї — 401 ProblemDetails. Чужі кошики не видно й не видалити.

Відповідь із кошиком (`SavedCartDto`):

```json
{
  "id": 7,
  "createdAt": "2026-11-24T18:45:12+00:00",
  "items": [
    { "productId": 1, "name": "Royal Canin Indoor 27, сухий корм для котів, 2 кг",
      "imageUrl": "/images/1/1.webp", "quantity": 2 }
  ]
}
```

- `items` — за назвою товару; `imageUrl` — як у каталозі (фото товару або картинка категорії).
- Товар, якого більше немає в каталозі (злитий із дублікатом), зникає з усіх збережених кошиків;
  кошик, у якому не лишилося товарів, приходить з порожнім `items`.

### ✅ `GET /saved-carts`

200 + масив `SavedCartDto`, від найновішого.

### ✅ `POST /saved-carts`

Тіло — як у `POST /optimize`: `{ "items": [ { "productId": 1, "quantity": 2 } ] }`, 1–50 різних товарів,
кількість 1–99. Товари, яких немає в каталозі, пропускаються.

201 + `SavedCartDto`; 400 — помилки валідації або жодного з товарів немає в каталозі;
409 — уже збережено 50 кошиків (спершу треба видалити старі).

### ✅ `DELETE /saved-carts/{id}`

204; 404, якщо кошика немає або він чужий.

## Заплановано

| Статус | Ендпоінт | Опис |
|---|---|---|
| ⏳ | `GET /cart` | Серверний кошик залогіненого користувача |
| ⏳ | `PUT /cart/items/{productId}` `{ quantity }` | Додати товар або змінити кількість (ідемпотентно) |
| ⏳ | `DELETE /cart/items/{productId}`, `DELETE /cart` | Прибрати позицію, очистити кошик |
| ⏳ | `POST /cart/merge` `{ items }` | Злити гостьовий кошик (localStorage) із серверним після входу |
| ⏳ | `POST /auth/request-password-reset` `{ email }` | Лист для скидання пароля; завжди 202 |
| ⏳ | `POST /auth/reset-password` `{ email, token, newPassword }` | Новий пароль за токеном з листа |
| ⏳ | `GET /go/{offerId}` | Редирект 302 у магазин із записом переходу (метрики) |
| ⏳ | `POST /admin/stores/{id}/sync`, `GET /admin/sync-runs` | Ручний запуск імпорту, журнал імпортів (роль Admin) |
| ⏳ | `GET /admin/matches?status=pending`, `POST /admin/matches/{id}/approve` і `/reject` | Ручна перевірка сумнівних зіставлень товарів (роль Admin) |
