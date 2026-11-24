# Порівняння цін на товари для тварин

Вебсервіс порівняння цін на товари для домашніх тварин: збираєш кошик — сервіс показує, де купити все дешевше.
Магістерський проєкт. Опис продукту: [docs/BuyKo_Project_Overview.md](docs/BuyKo_Project_Overview.md).

**Стек:** Angular 22 · ASP.NET Core (.NET 10) · PostgreSQL (EF Core). Схема БД: [docs/database.md](docs/database.md).

## Вимоги

- .NET SDK 10
- Node.js 22.22+, 24.15+ або 26+
- База PostgreSQL (проєкт використовує безкоштовний [Neon](https://neon.tech)) і її рядок підключення
- Visual Studio 2026 (solution-файли `.slnx`) або VS Code з C# Dev Kit

## База даних

Рядок підключення зберігається в user secrets (`%APPDATA%\Microsoft\UserSecrets\buyko-backend`), а не в репозиторії.
Одне сховище на всіх: API, воркер, `dotnet ef` і тести. Підходить і формат Neon `postgresql://…?sslmode=require`,
і формат Npgsql `Host=…;Username=…`:

```powershell
dotnet user-secrets set "ConnectionStrings:BuyKo" '<рядок підключення>' --project src/backend/BuyKo.Api
```

Створити або оновити таблиці (міграції з `src/backend/BuyKo.Data/Database/Migrations`):

```powershell
dotnet tool restore
```

```powershell
dotnet ef database update --project src/backend/BuyKo.Data
```

На сервері рядок підключення задає змінна середовища `ConnectionStrings__BuyKo`.

## Запуск

- **Visual Studio 2026:** відкрити `BuyKo.slnx`, натиснути F5 (профіль `http`).
- **VS Code:** відкрити папку репозиторію, натиснути F5 («BuyKo: API + Angular»).
- **Термінал:** `dotnet run --project src/backend/BuyKo.Api`

Браузер відкриє сайт на http://localhost:4200. API працює на http://localhost:5080,
документація API — http://localhost:5080/scalar. Товари на сайті — ті, що зібрав воркер (нижче).

Під час першого запуску бекенд сам виконає `npm install`, а Angular стартує в окремому вікні консолі.
Закривати це вікно не треба: воно зупиниться разом з API.

## Збір даних з магазинів

Воркер обходить каталоги, описані в `src/backend/BuyKo.Ingestion.Worker/stores/*.json`, друкує пропозиції у форматі
«назва — магазин — фасування — ціна» й записує їх у базу, а потім зіставляє нові пропозиції з товарами.
До одного магазину — не частіше одного запиту на секунду.

- **Visual Studio 2026:** відкрити `BuyKo.Worker.slnx`, натиснути F5. Воркер там стартовий проєкт.
- **VS Code:** F5 → «Worker (appsettings.json)».
- **Термінал:** `dotnet run --project src/backend/BuyKo.Ingestion.Worker`

Налаштування — розділ `Ingestion` у `src/backend/BuyKo.Ingestion.Worker/appsettings.json`:
`MaxPages` — скільки сторінок читати в кожному каталозі (0 — увесь каталог), `Store` — лише один магазин,
`DryRun` — лише вивід у консоль, без бази (для перевірки конфігу магазину), `MatchOnly` — без обходу магазинів, лише
зіставлення й приведення каталогу до правил (після їх зміни). Для одного запуску:
`-- --store rost --max-pages 1 --dry-run true` або `-- --match-only true`.
Деталі: [docs/architecture.md](docs/architecture.md#збір-даних).

**На GitHub Actions** (`.github/workflows/ingest.yml`): щодня о 17:00 UTC (19:00 за Києвом узимку) — усі магазини,
увесь каталог; вручну — Actions → «Ingest stores» → Run workflow (магазин, сторінок, dry run, match only), зупинка —
«Cancel workflow». Рядок підключення — секрет репозиторію `BUYKO_CONNECTION_STRING`.

## Тести

Тести бекенду працюють зі справжнім PostgreSQL: поруч із робочою базою вони самі створюють і використовують
`<база>_tests` та `<база>_api_tests` (той самий рядок підключення). Робочу базу тести не чіпають.

```bash
dotnet test BuyKo.slnx
```

```bash
npm --prefix src/frontend test -- --watch=false
```

## Структура

| Шлях | Що там |
|---|---|
| `src/backend` | API на .NET: Controller → Service → DbService (EF Core); воркер збору даних `BuyKo.Ingestion.Worker`; тести |
| `src/frontend` | Angular SPA |
| `docs/` | Опис проєкту, контракт API, схема БД, архітектура, roadmap, макет головної |
| `dotnet-tools.json` | Закріплена версія `dotnet-ef` |
