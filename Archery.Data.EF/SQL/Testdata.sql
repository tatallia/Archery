-- ============================================================
-- Archery: Testdaten
-- Schema (EF Core / Pomelo, snake_case):
--   player(id, email, first_name, is_deleted, last_name, nick_name)
--   archery_trail(id, animal_count, location, name, postal_code)
--   event(id, archery_trail_id, date, name)
--   player_event(id, event_id, player_id)
--   score(id, animal_number, player_event_id, points)
-- ============================================================

USE archery;
SET NAMES utf8mb4;

-- ------------------------------------------------------------
-- Optional: vorhandene Daten loeschen
-- ------------------------------------------------------------
SET FOREIGN_KEY_CHECKS = 0;
TRUNCATE TABLE score;
TRUNCATE TABLE player_event;
TRUNCATE TABLE event;
TRUNCATE TABLE archery_trail;
TRUNCATE TABLE player;
SET FOREIGN_KEY_CHECKS = 1;

-- ------------------------------------------------------------
-- 1) Spieler (7 Stueck)
--    Id 6: hat noch an keinem Event teilgenommen
--    Id 7: geloeschter Spieler (anonymisiert, is_deleted = 1)
-- ------------------------------------------------------------
INSERT INTO player (id, email, first_name, is_deleted, last_name, nick_name) VALUES
(1, 'anna.huber@example.com',     'Anna',    0, 'Huber',   'RobinH'),
(2, 'max.mayer@example.com',      'Max',     0, 'Mayer',   'Eagle'),
(3, 'lisa.gruber@example.com',    'Lisa',    0, 'Gruber',  'Lisl'),
(4, 'tobias.wagner@example.com',  'Tobias',  0, 'Wagner',  'Hawkeye'),
(5, 'sophie.bauer@example.com',   'Sophie',  0, 'Bauer',   'Sniper'),
(6, NULL,                         'Jonas',   0, 'Pichler', 'Jo'),
(7, NULL,                         'unknown', 1, 'unknown', 'unknown-7');

-- ------------------------------------------------------------
-- 2) Bogenparcours (10 Stueck)
-- ------------------------------------------------------------
INSERT INTO archery_trail (id, animal_count, location, name, postal_code) VALUES
(1,  30, 'Linz',           'Wildpark-Parcours',       '4020'),
(2,  24, 'Freistadt',      'Muehlviertler Bogenwald', '4240'),
(3,  28, 'Wels',           'Traun-Auen Parcours',     '4600'),
(4,  20, 'Steyr',          'Ennsleiten Trail',        '4400'),
(5,  30, 'Salzburg',       'Gaisberg Parcours',       '5020'),
(6,  26, 'Graz',           'Schlossberg Trail',       '8010'),
(7,  22, 'Innsbruck',      'Nordkette Bogenpfad',     '6020'),
(8,  30, 'Klagenfurt',     'Woerthersee Parcours',    '9020'),
(9,  18, 'Wiener Neustadt','Steinfeld Trail',         '2700'),
(10, 25, 'St. Poelten',    'Traisental Parcours',     '3100');

-- ------------------------------------------------------------
-- 3) Events (2 Stueck)
-- ------------------------------------------------------------
INSERT INTO event (id, archery_trail_id, date, name) VALUES
(1, 1, '2026-11-28 14:00:00', 'Novemberturnier Linz'),
(2, 2, '2026-12-04 10:00:00', 'Adventschiessen Freistadt');

-- ------------------------------------------------------------
-- 4) Teilnahmen (player_event)
--    Event 1: Anna, Max, Lisa, Tobias und der geloeschte Spieler (7)
--    Event 2: Anna, Max, Lisa, Sophie
-- ------------------------------------------------------------
INSERT INTO player_event (id, event_id, player_id) VALUES
(1, 1, 1),
(2, 1, 2),
(3, 1, 3),
(4, 1, 4),
(5, 1, 7),
(6, 2, 1),
(7, 2, 2),
(8, 2, 3),
(9, 2, 5);

-- ------------------------------------------------------------
-- 5) Ergebnisse (score)
--    Fuer jede Teilnahme wird pro Tier des Parcours ein Ergebnis erzeugt
--    (Event 1: 30 Tiere x 5 Teilnehmer, Event 2: 24 Tiere x 4 Teilnehmer).
--    Die Punkte sind deterministisch "zufaellig" und stammen aus der
--    3-Pfeil-Wertung: 20/18/16, 14/12/10, 8/6/4 sowie 0 (Fehlschuss).
-- ------------------------------------------------------------
INSERT INTO score (animal_number, player_event_id, points)
SELECT
    n.n,
    pe.id,
    ELT(1 + MOD(pe.id * 5 + n.n * 11 + FLOOR(n.n / 4) * 3, 14),
        0, 4, 6, 8, 8, 10, 10, 12, 12, 14, 14, 16, 18, 20)
FROM player_event pe
JOIN event e          ON e.id = pe.event_id
JOIN archery_trail t  ON t.id = e.archery_trail_id
JOIN (
    -- Zahlenreihe 1..100
    SELECT a.d + b.d * 10 + 1 AS n
    FROM (SELECT 0 AS d UNION ALL SELECT 1 UNION ALL SELECT 2 UNION ALL SELECT 3 UNION ALL SELECT 4
          UNION ALL SELECT 5 UNION ALL SELECT 6 UNION ALL SELECT 7 UNION ALL SELECT 8 UNION ALL SELECT 9) a
    CROSS JOIN
         (SELECT 0 AS d UNION ALL SELECT 1 UNION ALL SELECT 2 UNION ALL SELECT 3 UNION ALL SELECT 4
          UNION ALL SELECT 5 UNION ALL SELECT 6 UNION ALL SELECT 7 UNION ALL SELECT 8 UNION ALL SELECT 9) b
) n ON n.n <= t.animal_count
ORDER BY pe.id, n.n;