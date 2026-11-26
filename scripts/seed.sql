BEGIN;

-- 1. Customers: random names, unique synthetic emails and balances.
INSERT INTO customers (first_name, last_name, email, balance, created_at)
SELECT
    first_names[floor(random() * cardinality(first_names))::int + 1],
    last_names[floor(random() * cardinality(last_names))::int + 1],
    'customer' || n || '@example.com',
    round((random() * 20000)::numeric, 2),
    now() - interval '2 years' - random() * interval '1 year'
FROM generate_series(1, 1000) AS g(n)
CROSS JOIN (
    SELECT
    ARRAY[
        'James', 'John', 'Robert', 'Michael', 'William', 'David', 'Richard', 'Joseph', 'Thomas', 'Charles',
        'Christopher', 'Daniel', 'Matthew', 'Anthony', 'Mark', 'Donald', 'Steven', 'Paul', 'Andrew', 'Joshua',
        'Kenneth', 'Kevin', 'Brian', 'George', 'Edward', 'Ronald', 'Timothy', 'Jason', 'Jeffrey', 'Ryan',
        'Jacob', 'Gary', 'Nicholas', 'Eric', 'Jonathan', 'Stephen', 'Larry', 'Justin', 'Scott', 'Brandon',
        'Benjamin', 'Samuel', 'Gregory', 'Alexander', 'Patrick', 'Jack', 'Dennis', 'Jerry', 'Tyler', 'Aaron',
        'Emma', 'Olivia', 'Ava', 'Sophia', 'Isabella', 'Mia', 'Charlotte', 'Amelia', 'Harper', 'Evelyn',
        'Abigail', 'Emily', 'Elizabeth', 'Sofia', 'Ella', 'Madison', 'Scarlett', 'Victoria', 'Aria', 'Grace',
        'Chloe', 'Camila', 'Penelope', 'Riley', 'Layla', 'Nora', 'Lily', 'Eleanor', 'Hannah', 'Lillian',
        'Addison', 'Aubrey', 'Ellie', 'Stella', 'Natalie', 'Zoe', 'Leah', 'Hazel', 'Violet', 'Aurora',
        'Savannah', 'Audrey', 'Brooklyn', 'Bella', 'Claire', 'Skylar', 'Lucy', 'Anna', 'Caroline', 'Alice'
    ] AS first_names,
    ARRAY[
        'Smith', 'Johnson', 'Williams', 'Brown', 'Jones', 'Garcia', 'Miller', 'Davis', 'Rodriguez', 'Martinez',
        'Hernandez', 'Lopez', 'Gonzalez', 'Wilson', 'Anderson', 'Thomas', 'Taylor', 'Moore', 'Jackson', 'Martin',
        'Lee', 'Perez', 'Thompson', 'White', 'Harris', 'Sanchez', 'Clark', 'Ramirez', 'Lewis', 'Robinson',
        'Walker', 'Young', 'Allen', 'King', 'Wright', 'Scott', 'Torres', 'Nguyen', 'Hill', 'Flores',
        'Green', 'Adams', 'Nelson', 'Baker', 'Hall', 'Rivera', 'Campbell', 'Mitchell', 'Carter', 'Roberts',
        'Gomez', 'Phillips', 'Evans', 'Turner', 'Diaz', 'Parker', 'Cruz', 'Edwards', 'Collins', 'Reyes',
        'Stewart', 'Morris', 'Morales', 'Murphy', 'Cook', 'Rogers', 'Gutierrez', 'Ortiz', 'Morgan', 'Cooper',
        'Peterson', 'Bailey', 'Reed', 'Kelly', 'Howard', 'Ramos', 'Kim', 'Cox', 'Ward', 'Richardson',
        'Watson', 'Brooks', 'Chavez', 'Wood', 'James', 'Bennett', 'Gray', 'Mendoza', 'Ruiz', 'Hughes',
        'Price', 'Alvarez', 'Castillo', 'Sanders', 'Patel', 'Myers', 'Long', 'Ross', 'Foster', 'Jimenez'
    ] AS last_names
) AS name_pool;

-- 2. Categories: fixed business data.
INSERT INTO categories (name, created_at)
SELECT name, now() - interval '3 years'
FROM unnest(ARRAY[
    'Electronics', 'Clothing', 'Books', 'Sports', 'Home',
    'Beauty', 'Toys', 'Furniture', 'Garden', 'Food'
]) AS c(name);

-- 3. Products: 20 products in each category, 200 in total.
INSERT INTO products (category_id, name, price, created_at)
SELECT
    c.id,
    c.name || ' Product ' || n,
    round((50 + random() * 9950)::numeric, 2),
    now() - interval '2 years'
FROM categories AS c
CROSS JOIN generate_series(1, 20) AS g(n);

-- 4. Orders: randomly select from 900 actual customer IDs.
-- The remaining 100 customers intentionally have no orders (A1.3).
WITH eligible_customers AS (
    SELECT array_agg(id ORDER BY id) AS ids
    FROM (SELECT id FROM customers ORDER BY id LIMIT 900) AS c
)
INSERT INTO orders (customer_id, created_at)
SELECT
    ids[floor(random() * cardinality(ids))::int + 1],
    now() - random() * interval '18 months'
FROM generate_series(1, 10000) AS g(n)
CROSS JOIN eligible_customers;

-- 5. Order items: 1 to 5 positions per order.
-- MATERIALIZED ensures one random item count per order.
-- Select different products within each order using a rotating array offset.
-- Unit price is copied from the product as a historical price snapshot.
WITH product_pool AS (
    SELECT array_agg(id ORDER BY id) AS ids FROM products
), order_plan AS MATERIALIZED (
    SELECT o.id AS order_id, o.created_at,
           floor(random() * 5)::int + 1 AS item_count,
           floor(random() * cardinality(p.ids))::int AS start_offset
    FROM orders AS o
    CROSS JOIN product_pool AS p
), item_plan AS (
    SELECT o.order_id, o.created_at,
           p.ids[1 + (o.start_offset + g.n - 1) % cardinality(p.ids)] AS product_id,
           floor(random() * 5)::int + 1 AS quantity
    FROM order_plan AS o
    CROSS JOIN product_pool AS p
    CROSS JOIN LATERAL generate_series(1, o.item_count) AS g(n)
)
INSERT INTO order_items (order_id, product_id, quantity, unit_price, created_at)
SELECT i.order_id, i.product_id, i.quantity, p.price, i.created_at
FROM item_plan AS i
JOIN products AS p ON p.id = i.product_id;

COMMIT;

-- Update planner statistics for the upcoming EXPLAIN exercises.
ANALYZE customers;
ANALYZE categories;
ANALYZE products;
ANALYZE orders;
ANALYZE order_items;

-- 6. Verify the generated row counts.
SELECT 'customers' AS table_name, count(*) AS row_count FROM customers
UNION ALL SELECT 'categories', count(*) FROM categories
UNION ALL SELECT 'products', count(*) FROM products
UNION ALL SELECT 'orders', count(*) FROM orders
UNION ALL SELECT 'order_items', count(*) FROM order_items;