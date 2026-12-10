-- Наполнение каталога anybyte до заданного числа публичных объявлений (PostgreSQL).
-- Копирует одобренные демонстрационные объявления: новый Id, номер в названии, случайная цена.
-- Запуск (пример для 1 000 объявлений):
--   psql "$PG" -v target=1000 -f scripts/seed-catalog.sql
-- ПРОВЕРИТЬ перед запуском: имена таблицы и столбцов (EF Core по умолчанию — "Projects", "Id", "Title", "Price",
-- "Review", "Deleted", "Withdrawn", "Sold", "CreatedAt", "UpdatedAt"); при другой схеме поправить.
-- Скрипт запускать на тестовой базе: он изменяет данные.

BEGIN;
SELECT set_config('seed.target', :'target', true);

CREATE TEMP TABLE seed_src AS
SELECT * FROM "Projects"
WHERE "Review" = 'approved' AND NOT "Deleted" AND NOT "Withdrawn" AND NOT "Sold";

CREATE TEMP TABLE seed_new AS SELECT * FROM seed_src WHERE false;

DO $$
DECLARE
    have int;
    need int;
    target int := current_setting('seed.target')::int;
BEGIN
    SELECT count(*) INTO have FROM "Projects"
    WHERE "Review" = 'approved' AND NOT "Deleted" AND NOT "Withdrawn" AND NOT "Sold";
    need := target - have;
    IF need > 0 THEN
        INSERT INTO seed_new
        SELECT s.* FROM generate_series(1, need) g
        CROSS JOIN LATERAL (SELECT * FROM seed_src OFFSET (g % (SELECT count(*) FROM seed_src)) LIMIT 1) s;
    END IF;
END $$;

UPDATE seed_new SET
    "Id" = gen_random_uuid(),
    "Title" = left("Title", 100) || ' #' || (floor(random() * 1000000))::int,
    "Price" = 1000 + floor(random() * 299000),
    "Featured" = false,
    "Views" = floor(random() * 500),
    "CreatedAt" = now() - (random() * interval '180 days'),
    "UpdatedAt" = now();

INSERT INTO "Projects" SELECT * FROM seed_new;

SELECT count(*) AS public_listings FROM "Projects"
WHERE "Review" = 'approved' AND NOT "Deleted" AND NOT "Withdrawn" AND NOT "Sold";

COMMIT;
