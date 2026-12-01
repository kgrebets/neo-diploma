# Сервіс оптимізації закупівлі

Вебсервіс, що допомагає скласти найвигідніший план закупівлі: користувач формує список товарів, а сервіс розподіляє
його між постачальниками так, щоб загальна сума була мінімальною або щоб замовлень було якнайменше.
Магістерський проєкт.

**Стек:** Angular 22 · ASP.NET Core (.NET 10) · PostgreSQL (EF Core). Схема БД: [docs/database.md](docs/database.md).

## Вимоги

- .NET SDK 10
- Node.js 22.22+, 24.15+ або 26+
- База PostgreSQL і її рядок підключення
- Visual Studio 2026 (solution-файли `.slnx`) або VS Code з C# Dev Kit

## База даних

Рядок підключення зберігається в user secrets, а не в репозиторії. Одне сховище на всіх: API, воркер, `dotnet ef`
і тести. Підходить і формат URL `postgresql://…?sslmode=require`, і формат Npgsql `Host=…;Username=…`:

```powershell
dotnet user-secrets set "ConnectionStrings:BuyKo" '<рядок підключення>' --project src/backend/BuyKo.Api
```

Створити або оновити таблиці:

```powershell
dotnet tool restore
```

```powershell
dotnet ef database update --project src/backend/BuyKo.Data
```

На сервері рядок підключення задає змінна середовища `ConnectionStrings__BuyKo`.

## Запуск

- **Visual Studio 2026:** відкрити `BuyKo.slnx`, натиснути F5 (профіль `http`).
- **VS Code:** відкрити папку репозиторію, натиснути F5 (конфігурація «API + Angular»).
- **Термінал:** `dotnet run --project src/backend/BuyKo.Api`

Браузер відкриє сайт на http://localhost:4200. API працює на http://localhost:5080,
документація API — http://localhost:5080/scalar.

Під час першого запуску бекенд сам виконає `npm install`, а Angular стартує в окремому вікні консолі.
Закривати це вікно не треба: воно зупиниться разом з API.

## Збір даних від постачальників

Воркер обходить каталоги постачальників, описані в `src/backend/BuyKo.Ingestion.Worker/stores/*.json`, записує
пропозиції (назва, розмір упаковки, ціна, наявність) у базу, а потім зіставляє їх із товарами каталогу.
До одного сайту — не частіше одного запиту на секунду.

- **Visual Studio 2026:** відкрити `BuyKo.Worker.slnx`, натиснути F5. Воркер там стартовий проєкт.
- **VS Code:** F5 → «Worker (appsettings.json)».
- **Термінал:** `dotnet run --project src/backend/BuyKo.Ingestion.Worker`

Налаштування — розділ `Ingestion` у `src/backend/BuyKo.Ingestion.Worker/appsettings.json`:
`MaxPages` — скільки сторінок читати в кожному каталозі (0 — увесь каталог), `Store` — лише один постачальник,
`DryRun` — лише вивід у консоль, без бази (для перевірки конфігу), `MatchOnly` — без обходу, лише зіставлення
й приведення каталогу до правил. Для одного запуску: `-- --store <id> --max-pages 1 --dry-run true`
або `-- --match-only true`. Деталі: [docs/architecture.md](docs/architecture.md#збір-даних).

**На GitHub Actions** (`.github/workflows/ingest.yml`) воркер запускається щодня за розкладом і вручну
(Actions → Run workflow). Рядок підключення — секрет репозиторію.

## Тести

Тести бекенду працюють зі справжнім PostgreSQL в окремих тестових базах (`<база>_tests`, `<база>_api_tests`);
робочу базу вони не чіпають.

```bash
dotnet test BuyKo.slnx
```

```bash
npm --prefix src/frontend test -- --watch=false
```

## Структура

| Шлях | Що там |
|---|---|
| `src/backend` | API на .NET: Controller → Service → DbService (EF Core); воркер збору даних; тести |
| `src/frontend` | Angular SPA |
| `docs/` | Контракт API, схема БД, архітектура, roadmap |
| `dotnet-tools.json` | Закріплена версія `dotnet-ef` |
