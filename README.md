# sql-training

## Локальный запуск

Понадобятся Docker и .NET SDK `10.0.301` или совместимая версия по `OnlineStore/global.json`.

### 1. PostgreSQL и Redis

Создайте `.env` в корне репозитория рядом с `compose.yaml`:

```dotenv
POSTGRES_PASSWORD=local_dev_password
```

Из корня репозитория выполните:

```sh
docker compose up -d
docker compose ps
```

### 2. Настройки подключения

Добавить строки подключения в `OnlineStore/OnlineStore.WebApi/appsettings.Development.json`, сохранив остальные настройки. Пароль PostgreSQL должен совпадать с паролем в `.env`.

```json
"ConnectionStrings": {
  "PostgreSQL": "Host=127.0.0.1;Port=5433;Database=sql_training;Username=student;Password=local_dev_password",
  "Redis": "127.0.0.1:6379,abortConnect=false"
}
```

### 3. Миграции и запуск API

Из корня репозитория выполните:

```sh
cd OnlineStore
dotnet tool restore --tool-manifest dotnet-tools.json
dotnet build
dotnet ef database update --project OnlineStore.Infrastructure --startup-project OnlineStore.WebApi -- --environment Development
dotnet run --project OnlineStore.WebApi
```

Откройте [Swagger UI](http://localhost:5056/swagger).

## SQL-практика

- **A0.** [Схема](scripts/schema.sql) и [наполнение базы](scripts/seed.sql). В тестовых данных 1000 клиентов, 200 товаров и 10 000 заказов.
- **A1.** [Шесть SQL-запросов](scripts/queries.sql#L1).
- **A2.** [Составной индекс и планы до и после](scripts/queries.sql#L153).
- **A3.** [Перевод баланса и пример Lost Update](scripts/queries.sql#L220).

В order_item храню цену на момент покупки (`unit_price`), чтобы изменение цены товара не пересчитывало старые заказы.

Для перевода хватило `READ COMMITTED`. Проверка остатка и списание идут в одном `UPDATE`. Если другая транзакция уже меняет баланс, PostgreSQL ждёт и проверяет условие на обновлённой строке.

### Замер составного индекса

Проверил запрос заказов клиента `500` за период с `2025-01-01` по `2026-01-01`. В таблице было 10 000 заказов, запрос в обоих случаях вернул 3 строки.

| План | Execution Time | Buffers: shared hit |
| --- | ---: | ---: |
| До индекса (`Seq Scan`) | 0,561 мс | 64 |
| После индекса (`Bitmap Index Scan` + `Bitmap Heap Scan`) | 0,091 мс | 5 |

В индексе `(customer_id, created_at)` поставил клиента первым, потому что ищу по конкретному ID. Второе поле ограничивает поиск по датам внутри заказов этого клиента. [Запрос и планы](scripts/queries.sql#L155)

## N+1 в списке заказов

Вызвал оба варианта для клиента `777` и посчитал `Executed DbCommand` в логе.

| Запрос | SQL-команд |
| --- | ---: |
| `GET /api/orders?customerId=777&optimized=false` | 15 (1 запрос заказов + 14 запросов позиций) |
| `GET /api/orders?customerId=777&optimized=true` | 1 (проекция заказов, позиций и названий товаров) |

Оба варианта запроса лежат в [OrderRepository.cs](OnlineStore/OnlineStore.Infrastructure/Persistence/Repositories/OrderRepository.cs#L10).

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

С `explain=true` отчёт идёт напрямую в PostgreSQL. Один запуск нужен для `EXPLAIN (ANALYZE, BUFFERS)`, второй возвращает данные для ответа API.

Готовый отчёт хранится в Redis 5 минут. В ключ входят обе даты и `top`. После создания, изменения или удаления заказа через `SCAN` удаляю отчёты, в период которых попадает дата создания заказа по UTC. Удаляются все варианты `top` для этого периода.

При сбое Redis отчёт читается из PostgreSQL. Если заказ уже сохранился, ошибка очистки кэша пишется в лог как `Warning`. При сбое очистки или параллельной записи в кэш старый отчёт может оставаться доступным до истечения TTL.

## Ответы на вопросы и самопроверка

Для отчёта выбрал Dapper, потому что хотел сам написать SQL с `JOIN`, группировкой и сортировкой и посмотреть план именно этого запроса. Dapper сразу читает результат в DTO. Для CRUD использую EF Core.

Если данные отчёта могут отставать на 5 минут, я бы оставил один TTL. Тогда при каждом изменении заказа не пришлось бы сканировать ключи Redis.

При повторе запроса с теми же параметрами в логе видно `Cache HIT`.

```text
info: OnlineStore.Infrastructure.Persistence.Repositories.CachedReportRepository[0]
      Cache MISS: report:top-customers:2024-01-01:2026-01-01:99
info: OnlineStore.Infrastructure.Persistence.Repositories.CachedReportRepository[0]
      Cache HIT: report:top-customers:2024-01-01:2026-01-01:99
```

### Проверка отката заказа

Для проверки нужно отправить `POST /api/orders` с существующим `customerId` и положительным `productId`, которого нет в базе. В [OrderService.cs](OnlineStore/OnlineStore.Application/Orders/OrderService.cs#L39) заголовок заказа намеренно сохраняется в транзакции до проверки товаров. Ожидаю HTTP 400 и откат транзакции. Число заказов клиента после запроса остаётся прежним.

