# BuyKo (Байко)

Вебсервіс порівняння цін на товари для домашніх тварин: збираєш кошик — BuyKo показує, де купити все дешевше.
Магістерський проєкт. Опис продукту: [docs/BuyKo_Project_Overview.md](docs/BuyKo_Project_Overview.md).

**Стек:** Angular 22 · ASP.NET Core (.NET 10). Дані поки захардкоджені в бекенді.

## Вимоги

- .NET SDK 10
- Node.js 22.22+, 24.15+ або 26+
- Visual Studio 2026 (solution-файли `.slnx`) або VS Code з C# Dev Kit

## Запуск

- **Visual Studio 2026:** відкрити `BuyKo.slnx`, натиснути F5 (профіль `http`).
- **VS Code:** відкрити папку репозиторію, натиснути F5 («BuyKo: API + Angular»).
- **Термінал:** `dotnet run --project src/backend/BuyKo.Api`

Браузер відкриє сайт на http://localhost:4200. API працює на http://localhost:5080,
документація API — http://localhost:5080/scalar.

Під час першого запуску бекенд сам виконає `npm install`, а Angular стартує в окремому вікні консолі.
Закривати це вікно не треба: воно зупиниться разом з API.

## Збір даних з магазинів

Воркер обходить каталоги, описані в `src/backend/BuyKo.Ingestion.Worker/stores/*.json`, і друкує
пропозиції у форматі «назва — магазин — фасування — ціна». До одного магазину — не частіше одного запиту на секунду.

- **Visual Studio 2026:** відкрити `BuyKo.Worker.slnx`, натиснути F5. Воркер там стартовий проєкт.
- **VS Code:** F5 → «Worker (appsettings.json)».
- **Термінал:** `dotnet run --project src/backend/BuyKo.Ingestion.Worker`

Скільки сторінок читати в кожному каталозі, задає `Ingestion:MaxPages` у
`src/backend/BuyKo.Ingestion.Worker/appsettings.json` (0 — увесь каталог).
Деталі: [docs/architecture.md](docs/architecture.md#збір-даних).

## Тести

```bash
dotnet test BuyKo.slnx
```

```bash
npm --prefix src/frontend test -- --watch=false
```

## Структура

| Шлях | Що там |
|---|---|
| `src/backend` | API на .NET: Controller → Service → DbService; воркер збору даних `BuyKo.Ingestion.Worker`; тести |
| `src/frontend` | Angular SPA |
| `docs/` | Опис проєкту, контракт API, архітектура, roadmap, макет головної |
