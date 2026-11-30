# sql-training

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
План записывается в лог на уровне `Information`. По умолчанию `explain=false`.

Для отчёта я выбрал Dapper, поскольку запрос содержит несколько JOIN, агрегацию, группировку и сортировку. Dapper позволяет напрямую контролировать SQL, упрощает анализ и оптимизацию запроса, а также преобразует результат в DTO с минимальными накладными расходами. EF Core при этом используется для CRUD-операций и работы с доменными сущностями.
