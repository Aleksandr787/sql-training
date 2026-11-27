----- BLOCK A1. Запросы ---------

-- Топ-10 клиентов по суммарной выручке (SUM(qty*price)), с именем клиента.

SELECT
	CUSTOMERS.ID,
	CUSTOMERS.FIRST_NAME,
	CUSTOMERS.LAST_NAME,
	SUM(ORDER_ITEMS.QUANTITY * ORDER_ITEMS.UNIT_PRICE) AS REVENUE
FROM
	CUSTOMERS
	JOIN ORDERS ON CUSTOMERS.ID = ORDERS.CUSTOMER_ID
	JOIN ORDER_ITEMS ON ORDERS.ID = ORDER_ITEMS.ORDER_ID
GROUP BY
	CUSTOMERS.ID
ORDER BY
	REVENUE DESC
LIMIT
	10;

-- Выручка по месяцам за последний год (date_trunc), отсортированная.
SELECT
	--EXTRACT(MONTH FROM DATE_TRUNC('month', O.CREATED_AT)) as month,
	DATE_TRUNC('month', O.CREATED_AT) AS MONTH,
	SUM(O_I.QUANTITY * O_I.UNIT_PRICE) AS REVENUE
FROM
	ORDERS AS O
	JOIN ORDER_ITEMS AS O_I ON O.ID = O_I.ORDER_ID
WHERE
	O.CREATED_AT >= NOW() - INTERVAL '1 year'
GROUP BY
	DATE_TRUNC('month', O.CREATED_AT)
ORDER BY
	MONTH DESC;
    
    
-- Клиенты, у которых нет ни одного заказа (через LEFT JOIN ... IS NULL и через NOT EXISTS — оба варианта).
SELECT
	C.ID,
	C.FIRST_NAME,
	C.LAST_NAME,
	C.EMAIL
	-- O.ID
FROM
	CUSTOMERS AS C
	LEFT JOIN ORDERS AS O ON C.ID = O.CUSTOMER_ID
WHERE
	O.ID IS NULL
ORDER BY
	C.ID;

SELECT
	*
FROM
	CUSTOMERS AS C
WHERE
	NOT EXISTS (
		SELECT
			1
		FROM
			ORDERS AS O
		WHERE
			C.ID = O.CUSTOMER_ID
	);


    
    
-- Средний чек по каждому клиенту, только те, у кого средний чек > 5000 (внимание: WHERE или HAVING?).
SELECT
	CUSTOMERS.ID,
	CUSTOMERS.FIRST_NAME,
	CUSTOMERS.LAST_NAME,
	(SUM(ORDER_ITEMS.QUANTITY * ORDER_ITEMS.UNIT_PRICE) / COUNT(distinct orders.id)) AS AVG_CHECK
FROM
	CUSTOMERS
	JOIN ORDERS ON CUSTOMERS.ID = ORDERS.CUSTOMER_ID
	JOIN ORDER_ITEMS ON ORDERS.ID = ORDER_ITEMS.ORDER_ID
GROUP BY
	CUSTOMERS.ID
HAVING
	(SUM(ORDER_ITEMS.QUANTITY * ORDER_ITEMS.UNIT_PRICE) / COUNT(distinct orders.id)) > 5000
ORDER BY AVG_CHECK
    
    
-- Оконная функция: для каждого заказа — его номер по счёту у этого клиента (ROW_NUMBER() OVER (PARTITION BY customer_id ORDER BY created_at)).
SELECT
	*,
	ROW_NUMBER() OVER (
		PARTITION BY
			CUSTOMER_ID
		ORDER BY
			CREATED_AT, ID
	)
FROM
	ORDERS
    
    
-- Топ-3 товара по выручке в каждой категории (оконка + фильтр по рангу).

-- SELECT
-- 	row_number() over(
-- 		partition by categories.id,  products.id order by products.id
-- 	),
-- 	sum(order_items.quantity*order_items.unit_price) over(
-- 		partition by categories.id,  products.id order by products.id
-- 	),
-- 	-- rank() over(
-- 	-- 	partition by categories.id,  products.id order by products.id
-- 	-- ),
-- 	*,
-- FROM
-- 	CATEGORIES
-- 	JOIN PRODUCTS ON PRODUCTS.CATEGORY_ID = CATEGORIES.ID
-- 	JOIN ORDER_ITEMS ON products.id = order_items.product_id;
-- 	-- group by order_items.product_id
-- 	-- order by order_items.product_id

WITH
	RANKING_PRODUTS AS (
		SELECT
			PRODUCTS.ID,
			PRODUCTS.CATEGORY_ID,
			PRODUCTS.NAME,
			SUM(ORDER_ITEMS.QUANTITY * ORDER_ITEMS.UNIT_PRICE) AS REVENUE,
			RANK() OVER (
				PARTITION BY
					PRODUCTS.CATEGORY_ID
				ORDER BY
					SUM(ORDER_ITEMS.QUANTITY * ORDER_ITEMS.UNIT_PRICE) DESC
			)
		FROM
			CATEGORIES
			JOIN PRODUCTS ON PRODUCTS.CATEGORY_ID = CATEGORIES.ID
			JOIN ORDER_ITEMS ON PRODUCTS.ID = ORDER_ITEMS.PRODUCT_ID
		GROUP BY
			PRODUCTS.ID
	)
SELECT
	*
FROM
	RANKING_PRODUTS
WHERE
	RANK <= 3;

------------------------






----- BLOCK A2. Индексы и EXPLAIN ---------

-- Возьми запрос «заказы клиента X за период» (WHERE customer_id = ? AND created_at BETWEEN ? AND ?). Сними EXPLAIN ANALYZE — что там (Seq Scan?).
EXPLAIN
ANALYZE
SELECT
	*
FROM
	ORDERS
WHERE
	ORDERS.CUSTOMER_ID = 500
	AND CREATED_AT BETWEEN '2025-01-01' AND '2026-01-01';

-- Execution time 0.460ms - 0.800 ms
-- "Seq Scan on orders  (cost=0.00..239.00 rows=4 width=24) (actual time=0.223..0.550 rows=3.00 loops=1)"
-- "  Filter: ((created_at >= '2025-01-01 00:00:00+00'::timestamp with time zone) AND (created_at <= '2026-01-01 00:00:00+00'::timestamp with time zone) AND (customer_id = 500))"
-- "  Rows Removed by Filter: 9997"
-- "  Buffers: shared hit=64"
-- "Planning Time: 0.055 ms"
-- "Execution Time: 0.561 ms"


-- Добавь подходящий составной индекс. Сними план снова. Зафиксируй: время до/после, сменился ли Seq Scan на Index Scan.
CREATE INDEX IDX_ORDERS_CUSTOMER_ID_CREATED_AT 
ON ORDERS (customer_id, created_at);

-- "Bitmap Heap Scan on orders  (cost=4.34..17.41 rows=4 width=24) (actual time=0.030..0.033 rows=3.00 loops=1)"
-- "  Recheck Cond: ((customer_id = 500) AND (created_at >= '2025-01-01 00:00:00+00'::timestamp with time zone) AND (created_at <= '2026-01-01 00:00:00+00'::timestamp with time zone))"
-- "  Heap Blocks: exact=3"
-- "  Buffers: shared hit=5"
-- "  ->  Bitmap Index Scan on idx_orders_customer_id_created_at  (cost=0.00..4.33 rows=4 width=0) (actual time=0.023..0.024 rows=3.00 loops=1)"
-- "        Index Cond: ((customer_id = 500) AND (created_at >= '2025-01-01 00:00:00+00'::timestamp with time zone) AND (created_at <= '2026-01-01 00:00:00+00'::timestamp with time zone))"
-- "        Index Searches: 1"
-- "        Buffers: shared hit=2"
-- "Planning Time: 0.057 ms"
-- "Execution Time: 0.091 ms"

-- bofore ~561ms, after ~0.091ms;

-- Объясни словами: почему порядок колонок в составном индексе важен;
-- Потому что в b-tree записи упорядочены слева на право, как мы указывали колонки при создании составного индекса.
-- То есть, если индекс (customer_id, created_at), то в дереве записи сначала упорядочены по customer_id,
-- а затем по created_at,
-- и нам нужно использовать Leftmost Prefix Rule - индекс будет использоваться если мы в
-- указываем те же колонки как в индексе.
-- ( В новых версиях постгресс можно пропускать что-то из этого порядка, но всё равно рекомендуется придерживаться правила )

-- Объясни словами: почему индекс на LOWER(email) нужен, если ищешь по WHERE LOWER(email) = ....
-- Потому что если у нас индекс просто на email, то он хранит в себе значения email
-- и поэтому при поиске по lower(email) (по преобразованному email из какой-то фукнции)
-- обычный индекс не сможет эффективно искать email.
-- Если нам важно искать по lower(email), то можно создать функциональный индекс именно на lower(email)

-- Покажи случай, где индекс не помогает (LIKE '%abc%'), и чем это лечить.
-- Например, индекс на email, и мы ищем LIKE(ivan%) - это будет работать, - тут индекс легко сможет найти все значения которые начинаются на ivan
-- а вот LIKE(%ivanov) или LIKE(%ivanov%) - уже не сможет, так как придется все значения перебирать и уже смысл индекса теряется.
-- в таком случае можно использовать расширения для триграммных индексов (pg_trgm)
-- и создать GIN индекс с триграммным расширением (USING GIN (email gin_trgm_ops);)
-- если нужно искать слова, то можно использовать tsvector
-- если поиск по LIKE(%ivanov), то можно использовать reverse(email) индекс, (но %ivan% это не вылечит, так что тут два способа выше)

----------------------





----- BLOCK A3. Транзакция и изоляция ---------
-- Реализуй «перевод баланса» между двумя клиентами (добавь поле balance): списать у одного, зачислить другому — атомарно.


-- Напиши на чистом SQL (BEGIN; ... COMMIT;) с проверкой «достаточно ли средств».
select * from customers order by id limit 2;
BEGIN;

DO $$
BEGIN
	UPDATE CUSTOMERS
	SET
		BALANCE = BALANCE - 1000
	WHERE
		CUSTOMERS.ID = 1
		AND CUSTOMERS.BALANCE >= 1000;
	
	IF NOT FOUND THEN
	    RAISE EXCEPTION 'Insufficient funds or customer not found';
	END IF;
	
	UPDATE CUSTOMERS
	SET
		BALANCE = BALANCE + 1000
	WHERE
		ID = 2;
	
	IF NOT FOUND THEN
	    RAISE EXCEPTION 'customer not found';
	END IF;
END;
$$;

COMMIT;

-------------
BEGIN;

WITH
    recipient AS (
        SELECT id
        FROM customers
        WHERE id = 2
        FOR UPDATE
    ),
    withdrawal AS (
        UPDATE customers
        SET balance = balance - 1000
        WHERE id = 1 AND balance >= 1000
            AND EXISTS (SELECT 1 FROM recipient)
        RETURNING id
    )
UPDATE customers
SET balance = balance + 1000
WHERE id = 2 AND EXISTS (SELECT 1 FROM withdrawal)
RETURNING id, balance;

COMMIT;

-- Объясни, какой уровень изоляции нужен и какая аномалия грозит при слишком слабом (подсказка: два параллельных списания).

-- В текущей реализации READ COMMITTED будет достаточно, потому что UPDATE сам по себе накладывает блокировку на строку,
-- а после снятия блокировки postgres повторно проверяет условие WHERE на актуальной версии строки.
-- + я обновляю баланс SET balance = balance - 1000, то есть, если бы я сначала делал SELECT balance (например, 1800),
-- а затем делал SET balance = 1800 - 1000, тогда был бы риск того, что параллельная транзакция изменила баланс и закоммитила строку
-- после моего SELECT в первой транзакции. Получается, баланс уже будет другой, и UPDATE в первой транзакции перезапишет данные
-- из другой транзакции. Произошёл бы Lost Update.

-- Если бы у меня был не просто UPDATE customers SET balance = balance - 1000, а какая-то дополнительная логика с SELECT сверху,
-- которая влияла бы на мой UPDATE, тогда READ COMMITTED без дополнительных блокировок могло бы не хватить.
-- В таком случае можно было бы использовать SELECT FOR UPDATE либо повысить уровень изоляции до REPEATABLE READ или SERIALIZABLE,
-- в зависимости от бизнес-логики.

-- Воспроизведи (на словах или двумя сессиями psql) гонку и покажи, как её закрывает SELECT ... FOR UPDATE или нужный уровень изоляции.

-- У клиента баланс 1500, и две параллельные транзакции хотят списать по 1000.

-- Обе транзакции работают на уровне READ COMMITTED.
-- 1. Транзакция A делает SELECT и получает баланс 1500.
-- 2. Транзакция B делает SELECT и получает баланс 1500.
-- 3. Транзакция A вычисляет новый баланс (500), делает UPDATE и COMMIT.
-- 4. Транзакция B также вычисляет баланс (500), делает UPDATE и COMMIT.

-- Получается, было списано 2000, но баланс уменьшился только на 1000.
-- Произошла аномалия Lost Update.

-- Если использовать SELECT FOR UPDATE:
-- 1. Транзакция A читает баланс 1500 и блокирует строку.
-- 2. Транзакция B пытается прочитать баланс через SELECT FOR UPDATE и ожидает снятия блокировки.
-- 3. Транзакция A списывает 1000 и делает COMMIT.
-- 4. Транзакция B получает актуальный баланс (500).
-- 5. Средств недостаточно, транзакция B делает ROLLBACK.

-- SELECT FOR UPDATE позволяет предотвратить Lost Update без повышения уровня изоляции.

-- Если без SELECT FOR UPDATE, то можно повысить уровень изоляции до REPETABLE READ
-- И в этом же примере тогда транзакция В получит ошибку сериализации, так как транзакция А изменила строку,
-- транзакция B попыталась изменить изменившую строку и в таком случае postgres выкидывает ошибку сериализации

----------------------