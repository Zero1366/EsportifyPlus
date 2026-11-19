
-- ==========================================
-- ESPORTIFY+
-- VERIFICATION POSTGRESQL
-- ==========================================

-- Ce fichier sert a verifier :
-- 1. La connexion PostgreSQL
-- 2. Les tables
-- 3. Les colonnes
-- 4. Les migrations EF Core
-- 5. Les contraintes
-- 6. Les cles etrangeres
-- 7. Les index
-- 8. Les permissions
-- 9. Les permissions du schema
-- 10. Les tables metier
--
-- Aucune donnee n'est modifiee.


-- ==========================================
-- 1. INFORMATIONS SUR LA BASE CONNECTEE
-- ==========================================

SELECT
    current_database() AS database_name,
    current_user AS connected_role,
    current_schema() AS active_schema,
    version() AS postgresql_version;


-- ==========================================
-- 2. LISTE DES TABLES
-- ==========================================

SELECT
    table_schema,
    table_name
FROM information_schema.tables
WHERE table_type = 'BASE TABLE'
AND table_schema NOT IN (
    'pg_catalog',
    'information_schema'
)
ORDER BY
    table_schema,
    table_name;


-- ==========================================
-- 3. VERIFICATION DES COLONNES
-- ==========================================

SELECT
    table_schema,
    table_name,
    ordinal_position,
    column_name,
    data_type,
    is_nullable
FROM information_schema.columns
WHERE table_schema NOT IN (
    'pg_catalog',
    'information_schema'
)
ORDER BY
    table_schema,
    table_name,
    ordinal_position;


-- ==========================================
-- 4. MIGRATIONS ENTITY FRAMEWORK CORE
-- ==========================================

SELECT
    table_schema,
    table_name,
    CASE
        WHEN table_name = '__EFMigrationsHistory'
        THEN 'Migration table found'
        ELSE 'Other table'
    END AS observation
FROM information_schema.tables
WHERE table_name = '__EFMigrationsHistory'
ORDER BY
    table_schema,
    table_name;

-- Pour consulter les migrations appliquees :
-- Decommenter uniquement si la table existe
-- dans le schema public.
--
-- SELECT *
-- FROM public."__EFMigrationsHistory"
-- ORDER BY "MigrationId";


-- ==========================================
-- 5. CONTRAINTES DES TABLES
-- ==========================================

SELECT
    tc.table_schema,
    tc.table_name,
    tc.constraint_name,
    tc.constraint_type
FROM information_schema.table_constraints AS tc
WHERE tc.table_schema NOT IN (
    'pg_catalog',
    'information_schema'
)
ORDER BY
    tc.table_schema,
    tc.table_name,
    tc.constraint_type,
    tc.constraint_name;


-- ==========================================
-- 6. CLES ETRANGERES
-- ==========================================

-- Utilisation des catalogues PostgreSQL.
-- Suppression des conversions ::regclass.

SELECT
    con.conname AS constraint_name,
    source_ns.nspname AS source_schema,
    source_table.relname AS source_table,
    target_ns.nspname AS referenced_schema,
    target_table.relname AS referenced_table
FROM pg_constraint AS con

INNER JOIN pg_class AS source_table
    ON source_table.oid = con.conrelid

INNER JOIN pg_namespace AS source_ns
    ON source_ns.oid = source_table.relnamespace

INNER JOIN pg_class AS target_table
    ON target_table.oid = con.confrelid

INNER JOIN pg_namespace AS target_ns
    ON target_ns.oid = target_table.relnamespace

WHERE con.contype = 'f'
AND source_ns.nspname NOT IN (
    'pg_catalog',
    'information_schema'
)
ORDER BY
    source_ns.nspname,
    source_table.relname,
    con.conname;


-- ==========================================
-- 7. INDEX DES TABLES
-- ==========================================

SELECT
    schemaname,
    tablename,
    indexname,
    indexdef
FROM pg_indexes
WHERE schemaname NOT IN (
    'pg_catalog',
    'information_schema'
)
ORDER BY
    schemaname,
    tablename,
    indexname;


-- ==========================================
-- 8. PERMISSIONS DES TABLES
-- ==========================================

-- Ces permissions concernent le compte
-- actuellement connecte a PostgreSQL.

SELECT
    table_schema,
    table_name,

    has_table_privilege(
        format('%I.%I', table_schema, table_name),
        'SELECT'
    ) AS can_select,

    has_table_privilege(
        format('%I.%I', table_schema, table_name),
        'INSERT'
    ) AS can_insert,

    has_table_privilege(
        format('%I.%I', table_schema, table_name),
        'UPDATE'
    ) AS can_update,

    has_table_privilege(
        format('%I.%I', table_schema, table_name),
        'DELETE'
    ) AS can_delete

FROM information_schema.tables

WHERE table_type = 'BASE TABLE'

AND table_schema NOT IN (
    'pg_catalog',
    'information_schema'
)

ORDER BY
    table_schema,
    table_name;


-- ==========================================
-- 9. PERMISSIONS DU SCHEMA PUBLIC
-- ==========================================

SELECT
    current_user AS connected_role,

    has_schema_privilege(
        current_user,
        'public',
        'USAGE'
    ) AS public_usage,

    has_schema_privilege(
        current_user,
        'public',
        'CREATE'
    ) AS public_create;


-- ==========================================
-- 10. VERIFICATION DES TABLES METIER
-- ==========================================

-- Remplacement de VALUES par UNION ALL.
-- Verification des noms de tables attendus.
-- Attention : cette verification ne detecte
-- que les correspondances exactes, sans
-- tenir compte de la casse.

SELECT
    expected.expected_name,

    CASE
        WHEN COUNT(t.table_name) > 0
        THEN 'FOUND'
        ELSE 'MISSING'
    END AS verification_result

FROM (

    SELECT
        'Tournaments' AS expected_name

    UNION ALL

    SELECT
        'TournamentRegistrations'

    UNION ALL

    SELECT
        'AspNetUsers'

) AS expected

LEFT JOIN information_schema.tables AS t
    ON LOWER(t.table_name) =
       LOWER(expected.expected_name)

    AND t.table_schema NOT IN (
        'pg_catalog',
        'information_schema'
    )

    AND t.table_type = 'BASE TABLE'

GROUP BY
    expected.expected_name

ORDER BY
    expected.expected_name;


-- ==========================================
-- FIN DES VERIFICATIONS
-- ==========================================

-- Ce script ne modifie aucune donnee.
-- Il utilise uniquement des requetes SELECT.
--
-- PostgreSQL :
-- Tables, colonnes, migrations et permissions.
--
-- LiteDB :
-- Les notes documentaires sont verifiees
-- separement par ProjectNotesTests.
--
-- ESPORTIFY+ BACKEND
-- ==========================================
