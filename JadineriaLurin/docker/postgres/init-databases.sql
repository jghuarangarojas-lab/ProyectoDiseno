-- ============================================================================
-- Jardinería Lurín Smart - Inicialización de la base unificada
-- ----------------------------------------------------------------------------
-- Este script se ejecuta automáticamente la primera vez que arranca el
-- contenedor de PostgreSQL (volumen de datos vacío), porque está montado en
-- /docker-entrypoint-initdb.d/.
--
-- Topología de datos:
--   lurin_smart          -> base primaria (todos los microservicios)
--   lurin_smart_backup   -> base de respaldo (failover)
--
-- Cada microservicio escribe únicamente en su propio esquema:
--   auth, inventory, iot, irrigation, commercial, services, delivery
--
-- El motor solo escucha dentro de la red privada `lurin_network`.
-- ============================================================================

-- psql ejecuta cada sentencia generada por \gexec, lo que permite que el
-- script sea idempotente si se vuelve a ejecutar manualmente.

SELECT 'CREATE DATABASE lurin_smart ENCODING ''UTF8'' TEMPLATE template0'
WHERE NOT EXISTS (SELECT 1 FROM pg_database WHERE datname = 'lurin_smart')\gexec

SELECT 'CREATE DATABASE lurin_smart_backup ENCODING ''UTF8'' TEMPLATE template0'
WHERE NOT EXISTS (SELECT 1 FROM pg_database WHERE datname = 'lurin_smart_backup')\gexec

-- ----------------------------------------------------------------------------
-- Esquemas de la base primaria
-- ----------------------------------------------------------------------------
\connect lurin_smart

CREATE SCHEMA IF NOT EXISTS auth;
CREATE SCHEMA IF NOT EXISTS inventory;
CREATE SCHEMA IF NOT EXISTS iot;
CREATE SCHEMA IF NOT EXISTS irrigation;
CREATE SCHEMA IF NOT EXISTS commercial;
CREATE SCHEMA IF NOT EXISTS services;
CREATE SCHEMA IF NOT EXISTS delivery;

-- ----------------------------------------------------------------------------
-- Esquemas de la base de respaldo (idénticos a la primaria)
-- ----------------------------------------------------------------------------
\connect lurin_smart_backup

CREATE SCHEMA IF NOT EXISTS auth;
CREATE SCHEMA IF NOT EXISTS inventory;
CREATE SCHEMA IF NOT EXISTS iot;
CREATE SCHEMA IF NOT EXISTS irrigation;
CREATE SCHEMA IF NOT EXISTS commercial;
CREATE SCHEMA IF NOT EXISTS services;
CREATE SCHEMA IF NOT EXISTS delivery;

-- ----------------------------------------------------------------------------
-- Resumen esperado:
--   lurin_smart, lurin_smart_backup
--   Esquemas en ambas: auth, inventory, iot, irrigation,
--                      commercial, services, delivery
-- ----------------------------------------------------------------------------
