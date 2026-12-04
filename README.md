# sql-training

## Локальный запуск

Понадобятся Docker и .NET SDK `10.0.301` или совместимая версия по `OnlineStore/global.json`.

### 1. Запустите PostgreSQL и Redis

Создайте `.env` в корне репозитория рядом с `compose.yaml`:

```dotenv
POSTGRES_PASSWORD=local_dev_password
```

Из корня репозитория выполните:

```sh
docker compose up -d
docker compose ps
```

### 2. Настройте подключение

Добавьте строки подключения в `OnlineStore/OnlineStore.WebApi/appsettings.Development.json`, сохранив остальные настройки. Пароль PostgreSQL должен совпадать с паролем в `.env`.

```json
"ConnectionStrings": {
  "PostgreSQL": "Host=127.0.0.1;Port=5433;Database=sql_training;Username=student;Password=local_dev_password",
  "Redis": "127.0.0.1:6379,abortConnect=false"
}
```

### 3. Соберите и запустите API

Из корня репозитория выполните:

```sh
cd OnlineStore
dotnet tool restore --tool-manifest dotnet-tools.json
dotnet build
dotnet ef database update --project OnlineStore.Infrastructure --startup-project OnlineStore.WebApi -- --environment Development
dotnet run --project OnlineStore.WebApi --launch-profile http
```

Откройте [Swagger UI](http://localhost:5056/swagger).

## n+1 problem logs before and after:

n + 1 logs: OnlineStore\docs\n-plus-one.log

---

## SQL-инъекция в EF Core

**Небезопасный вариант:**

```csharp
context.Products.FromSqlRaw(
    $"SELECT * FROM products WHERE name = '{name}'");
```

**Безопасный вариант:**

```csharp
context.Products.FromSqlInterpolated(
    $"SELECT * FROM products WHERE name = {name}");
```

При использовании LINQ EF Core автоматически параметризирует входные значения.

## SQL-инъекция в Dapper

**Небезопасный вариант:**

```csharp
await connection.QueryAsync<ProductDto>(
    $"SELECT * FROM products WHERE name = '{name}'");
```

**Безопасный вариант:**

```csharp
await connection.QueryAsync<ProductDto>(
    "SELECT * FROM products WHERE name = @Name",
    new { Name = name });
```

## Пример SQL-инъекции

Если пользователь передаст вместо названия товара:

```sql
' OR 1=1 --
```

Небезопасный запрос превратится в:

```sql
SELECT * FROM products WHERE name = '' OR 1=1 --'
```

В результате будут возвращены все товары.

### Почему параметризация защищает от SQL-инъекций?

SQL-команда и значения параметров передаются отдельно.
Пользовательский ввод воспринимается СУБД как данные,
а не как часть исполняемого SQL-кода.

---

## Отчёт Top Customers

`GET /api/reports/top-customers?from=2026-01-01&to=2026-11-30&top=25` возвращает до 25 клиентов по выручке за период. Параметр `top` принимает значения от 1 до 300, по умолчанию 10. Обе даты включены, границы дней определяются в UTC. Выручка считается по количеству и цене за единицу, сохранённым в позициях заказа.

Параметр `explain=true`. Запрос выполняется дважды: для `EXPLAIN (ANALYZE, BUFFERS)` и для ответа API.

Отчёт использует Redis Cache-Aside с TTL 5 минут. Ключ включает обе даты и `top`.
Инвалидация: После успешного создания, обновления или удаления заказа приложение через `SCAN` находит ключи отчётов и удаляет те, в чей период попадает дата создания заказа по UTC, включая обе границы и все значения `top`.
Запросы с `explain=true` обращаются к PostgreSQL напрямую.

При ошибке Redis приложение пишет `Warning`: отчёт можно получить из PostgreSQL, а сохранённый заказ засчитывается как успешная операция. При сбое инвалидации или параллельном заполнении кэша результат может оставаться устаревшим до истечения TTL.

# Ответы на вопросы + самопроверка:

Dapper: Для отчёта я выбрал Dapper, поскольку запрос содержит несколько JOIN, агрегацию, группировку и сортировку. Dapper позволяет напрямую контролировать SQL, упрощает анализ и оптимизацию запроса, а также преобразует результат в DTO с минимальными накладными расходами. EF Core при этом используется для CRUD-операций и работы с доменными сущностями.

Invalidation: Я реализовал выборочную инвалидацию кэша совместно с TTL в 5 минут. Однако, если для аналитического отчёта допустима задержка актуализации данных до 5 минут, я бы предпочёл использовать только TTL, чтобы избежать дополнительной нагрузки на Redis при сканировании и удалении ключей.

Dapper-отчёт при повторном вызове берётся из Redis (видно по времени ответа / логу «cache hit»):

info: OnlineStore.Infrastructure.Persistence.Repositories.CachedReportRepository[0]
      Cache MISS: report:top-customers:2024-01-01:2026-01-01:99
info: OnlineStore.Infrastructure.Persistence.Repositories.CachedReportRepository[0]
      Cache HIT: report:top-customers:2024-01-01:2026-01-01:99
info: OnlineStore.Infrastructure.Persistence.Repositories.CachedReportRepository[0]
      Cache MISS: report:top-customers:2024-01-01:2026-01-01:100
info: OnlineStore.Infrastructure.Persistence.Repositories.CachedReportRepository[0]
      Cache HIT: report:top-customers:2024-01-01:2026-01-01:100

