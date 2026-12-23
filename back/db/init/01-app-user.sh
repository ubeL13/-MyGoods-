#!/bin/sh
# Создаёт пользователя mygoods_app, под которым работает API.
# Ему можно только читать и менять строки в таблицах: удалить таблицу или изменить схему он не может.
# Схему меняют миграции под владельцем базы (POSTGRES_USER).
#
# Docker запускает скрипт сам при первом создании базы (пустой volume).
# Для уже созданной базы: docker compose exec postgres sh /docker-entrypoint-initdb.d/01-app-user.sh
# Повторный запуск безопасен: роль не пересоздаётся, пароль и права обновляются.
set -e

: "${APP_DB_PASSWORD:?Не задан APP_DB_PASSWORD (см. back/.env.example)}"

psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" \
  -v app_password="$APP_DB_PASSWORD" -v db_name="$POSTGRES_DB" <<'SQL'
SELECT 'CREATE ROLE mygoods_app LOGIN'
WHERE NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'mygoods_app') \gexec

ALTER ROLE mygoods_app WITH LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE PASSWORD :'app_password';

-- Подключаться к базе — только явно разрешённым ролям
REVOKE CONNECT ON DATABASE :"db_name" FROM PUBLIC;
GRANT CONNECT ON DATABASE :"db_name" TO mygoods_app;

-- Объекты схемы использовать можно, создавать новые нельзя
REVOKE CREATE ON SCHEMA public FROM PUBLIC;
GRANT USAGE ON SCHEMA public TO mygoods_app;

-- Уже существующие таблицы и последовательности
GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO mygoods_app;
GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO mygoods_app;

-- Таблицы, которые позже создадут миграции владельца
ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO mygoods_app;
ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT USAGE, SELECT ON SEQUENCES TO mygoods_app;
SQL

# История миграций приложению только для чтения (таблицы нет, пока миграции не применены)
psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" <<'SQL'
DO $$
BEGIN
  IF to_regclass('public."__EFMigrationsHistory"') IS NOT NULL THEN
    REVOKE ALL PRIVILEGES ON TABLE public."__EFMigrationsHistory" FROM mygoods_app;
    GRANT SELECT ON TABLE public."__EFMigrationsHistory" TO mygoods_app;
  END IF;
END $$;

-- Журнал действий: приложение только читает и добавляет, исправить или удалить запись не может
DO $$
DECLARE journal text;
BEGIN
  FOREACH journal IN ARRAY ARRAY['AuditRecords', 'AuditBatches'] LOOP
    IF to_regclass(format('public.%I', journal)) IS NOT NULL THEN
      EXECUTE format('REVOKE ALL PRIVILEGES ON TABLE public.%I FROM mygoods_app', journal);
      EXECUTE format('GRANT SELECT, INSERT ON TABLE public.%I TO mygoods_app', journal);
    END IF;
  END LOOP;
END $$;
SQL
