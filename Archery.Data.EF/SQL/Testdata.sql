-- ============================================================
-- Archery: Testdaten
-- Schema (EF Core / Pomelo, snake_case):
--   player(id, email, first_name, last_name, nick_name)
--   archery_trail(id, animal_count, location, name, postal_code)
--   event(id, archery_trail_id, date, name)
--   player_event(id, event_id, player_id)
--   rating(id, arrow_number, points)
--   score(id, animal_number, player_event_id, rating_id)
-- ============================================================

USE archery;
SET NAMES utf8mb4;

-- ------------------------------------------------------------
-- Optional: vorhandene Daten loeschen
-- ------------------------------------------------------------
SET FOREIGN_KEY_CHECKS = 0;
TRUNCATE TABLE score;
TRUNCATE TABLE rating;
TRUNCATE TABLE player_event;
TRUNCATE TABLE event;
TRUNCATE TABLE archery_trail;
TRUNCATE TABLE player;
SET FOREIGN_KEY_CHECKS = 1;

-- ------------------------------------------------------------
-- 1) Spieler (7 Stueck)
--    Id 6: hat noch an keinem Event teilgenommen
--    Id 7: geloeschter Spieler (anonymisiert, ohne E-Mail)
-- ------------------------------------------------------------
INSERT INTO player (id, email, first_name, last_name, nick_name) VALUES
(1, 'anna.huber@example.com',     'Anna',   'Huber',   'RobinH'),
(2, 'max.mayer@example.com',      'Max',    'Mayer',   'Eagle'),
(3, 'lisa.gruber@example.com',    'Lisa',   'Gruber',  'Lisl'),
(4, 'tobias.wagner@example.com',  'Tobias', 'Wagner',  'Hawkeye'),
(5, 'sophie.bauer@example.com',   'Sophie', 'Bauer',   'Sniper'),
(6, NULL,                         'Jonas',  'Pichler', 'Jo'),
(7, NULL,                         'Erich',  'Hauser',  'ArcheryHunter');

-- ------------------------------------------------------------
-- 2) Bogenparcours (10 Stueck)
-- ------------------------------------------------------------
INSERT INTO archery_trail (id, animal_count, location, name, postal_code) VALUES
(1,  30, 'Linz',            'Wildpark-Parcours',       '4020'),
(2,  24, 'Freistadt',       'Muehlviertler Bogenwald', '4240'),
(3,  28, 'Wels',            'Traun-Auen Parcours',     '4600'),
(4,  20, 'Steyr',           'Ennsleiten Trail',        '4400'),
(5,  30, 'Salzburg',        'Gaisberg Parcours',       '5020'),
(6,  26, 'Graz',            'Schlossberg Trail',       '8010'),
(7,  22, 'Innsbruck',       'Nordkette Bogenpfad',     '6020'),
(8,  30, 'Klagenfurt',      'Woerthersee Parcours',    '9020'),
(9,  18, 'Wiener Neustadt', 'Steinfeld Trail',         '2700'),
(10, 25, 'St. Poelten',     'Traisental Parcours',     '3100');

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
-- 5) Bewertungen (rating)
--    Pfeil 1: 20/18/16, Pfeil 2: 14/12/10, Pfeil 3: 8/6/4/0
-- ------------------------------------------------------------
INSERT INTO rating (id, arrow_number, points) VALUES
(1,  1, 20),
(2,  1, 18),
(3,  1, 16),
(4,  2, 14),
(5,  2, 12),
(6,  2, 10),
(7,  3, 8),
(8,  3, 6),
(9,  3, 4),
(10, 3, 0);

-- ------------------------------------------------------------
-- 6) Ergebnisse (score): 246 Zeilen, Verweis auf rating via rating_id
--    Event 1: 5 Teilnehmer x 30 Tiere, Event 2: 4 Teilnehmer x 24 Tiere
--    rating_id -> Punkte (laut EF HasData):
--      1=20, 2=18, 3=16 (Pfeil 1) | 4=14, 5=12, 6=10 (Pfeil 2)
--      7=8, 8=6, 9=4, 10=0 (Pfeil 3, 0 = Fehlschuss)
-- ------------------------------------------------------------
INSERT INTO score (id, animal_number, player_event_id, rating_id) VALUES
-- player_event 1 (30 Tiere)
(1, 1, 1, 3),  -- 16 Punkte
(2, 2, 1, 6),  -- 10 Punkte
(3, 3, 1, 6),  -- 10 Punkte
(4, 4, 1, 8),  -- 6 Punkte
(5, 5, 1, 2),  -- 18 Punkte
(6, 6, 1, 4),  -- 14 Punkte
(7, 7, 1, 6),  -- 10 Punkte
(8, 8, 1, 6),  -- 10 Punkte
(9, 9, 1, 8),  -- 6 Punkte
(10, 10, 1, 6),  -- 10 Punkte
(11, 11, 1, 7),  -- 8 Punkte
(12, 12, 1, 7),  -- 8 Punkte
(13, 13, 1, 7),  -- 8 Punkte
(14, 14, 1, 6),  -- 10 Punkte
(15, 15, 1, 4),  -- 14 Punkte
(16, 16, 1, 6),  -- 10 Punkte
(17, 17, 1, 3),  -- 16 Punkte
(18, 18, 1, 8),  -- 6 Punkte
(19, 19, 1, 5),  -- 12 Punkte
(20, 20, 1, 8),  -- 6 Punkte
(21, 21, 1, 7),  -- 8 Punkte
(22, 22, 1, 7),  -- 8 Punkte
(23, 23, 1, 4),  -- 14 Punkte
(24, 24, 1, 4),  -- 14 Punkte
(25, 25, 1, 10),  -- 0 Punkte
(26, 26, 1, 9),  -- 4 Punkte
(27, 27, 1, 8),  -- 6 Punkte
(28, 28, 1, 10),  -- 0 Punkte
(29, 29, 1, 6),  -- 10 Punkte
(30, 30, 1, 2),  -- 18 Punkte
-- player_event 2 (30 Tiere)
(31, 1, 2, 4),  -- 14 Punkte
(32, 2, 2, 6),  -- 10 Punkte
(33, 3, 2, 4),  -- 14 Punkte
(34, 4, 2, 5),  -- 12 Punkte
(35, 5, 2, 8),  -- 6 Punkte
(36, 6, 2, 7),  -- 8 Punkte
(37, 7, 2, 6),  -- 10 Punkte
(38, 8, 2, 1),  -- 20 Punkte
(39, 9, 2, 7),  -- 8 Punkte
(40, 10, 2, 5),  -- 12 Punkte
(41, 11, 2, 5),  -- 12 Punkte
(42, 12, 2, 5),  -- 12 Punkte
(43, 13, 2, 6),  -- 10 Punkte
(44, 14, 2, 6),  -- 10 Punkte
(45, 15, 2, 3),  -- 16 Punkte
(46, 16, 2, 6),  -- 10 Punkte
(47, 17, 2, 7),  -- 8 Punkte
(48, 18, 2, 6),  -- 10 Punkte
(49, 19, 2, 5),  -- 12 Punkte
(50, 20, 2, 9),  -- 4 Punkte
(51, 21, 2, 4),  -- 14 Punkte
(52, 22, 2, 5),  -- 12 Punkte
(53, 23, 2, 9),  -- 4 Punkte
(54, 24, 2, 5),  -- 12 Punkte
(55, 25, 2, 6),  -- 10 Punkte
(56, 26, 2, 1),  -- 20 Punkte
(57, 27, 2, 4),  -- 14 Punkte
(58, 28, 2, 3),  -- 16 Punkte
(59, 29, 2, 2),  -- 18 Punkte
(60, 30, 2, 7),  -- 8 Punkte
-- player_event 3 (30 Tiere)
(61, 1, 3, 9),  -- 4 Punkte
(62, 2, 3, 2),  -- 18 Punkte
(63, 3, 3, 6),  -- 10 Punkte
(64, 4, 3, 5),  -- 12 Punkte
(65, 5, 3, 5),  -- 12 Punkte
(66, 6, 3, 4),  -- 14 Punkte
(67, 7, 3, 9),  -- 4 Punkte
(68, 8, 3, 6),  -- 10 Punkte
(69, 9, 3, 5),  -- 12 Punkte
(70, 10, 3, 5),  -- 12 Punkte
(71, 11, 3, 9),  -- 4 Punkte
(72, 12, 3, 10),  -- 0 Punkte
(73, 13, 3, 6),  -- 10 Punkte
(74, 14, 3, 6),  -- 10 Punkte
(75, 15, 3, 7),  -- 8 Punkte
(76, 16, 3, 4),  -- 14 Punkte
(77, 17, 3, 8),  -- 6 Punkte
(78, 18, 3, 6),  -- 10 Punkte
(79, 19, 3, 5),  -- 12 Punkte
(80, 20, 3, 9),  -- 4 Punkte
(81, 21, 3, 5),  -- 12 Punkte
(82, 22, 3, 4),  -- 14 Punkte
(83, 23, 3, 4),  -- 14 Punkte
(84, 24, 3, 1),  -- 20 Punkte
(85, 25, 3, 7),  -- 8 Punkte
(86, 26, 3, 6),  -- 10 Punkte
(87, 27, 3, 5),  -- 12 Punkte
(88, 28, 3, 6),  -- 10 Punkte
(89, 29, 3, 5),  -- 12 Punkte
(90, 30, 3, 9),  -- 4 Punkte
-- player_event 4 (30 Tiere)
(91, 1, 4, 4),  -- 14 Punkte
(92, 2, 4, 5),  -- 12 Punkte
(93, 3, 4, 6),  -- 10 Punkte
(94, 4, 4, 8),  -- 6 Punkte
(95, 5, 4, 8),  -- 6 Punkte
(96, 6, 4, 6),  -- 10 Punkte
(97, 7, 4, 9),  -- 4 Punkte
(98, 8, 4, 8),  -- 6 Punkte
(99, 9, 4, 4),  -- 14 Punkte
(100, 10, 4, 9),  -- 4 Punkte
(101, 11, 4, 2),  -- 18 Punkte
(102, 12, 4, 7),  -- 8 Punkte
(103, 13, 4, 8),  -- 6 Punkte
(104, 14, 4, 6),  -- 10 Punkte
(105, 15, 4, 5),  -- 12 Punkte
(106, 16, 4, 10),  -- 0 Punkte
(107, 17, 4, 10),  -- 0 Punkte
(108, 18, 4, 8),  -- 6 Punkte
(109, 19, 4, 5),  -- 12 Punkte
(110, 20, 4, 2),  -- 18 Punkte
(111, 21, 4, 4),  -- 14 Punkte
(112, 22, 4, 6),  -- 10 Punkte
(113, 23, 4, 2),  -- 18 Punkte
(114, 24, 4, 7),  -- 8 Punkte
(115, 25, 4, 5),  -- 12 Punkte
(116, 26, 4, 5),  -- 12 Punkte
(117, 27, 4, 1),  -- 20 Punkte
(118, 28, 4, 1),  -- 20 Punkte
(119, 29, 4, 6),  -- 10 Punkte
(120, 30, 4, 9),  -- 4 Punkte
-- player_event 5 (30 Tiere)
(121, 1, 5, 2),  -- 18 Punkte
(122, 2, 5, 8),  -- 6 Punkte
(123, 3, 5, 4),  -- 14 Punkte
(124, 4, 5, 6),  -- 10 Punkte
(125, 5, 5, 7),  -- 8 Punkte
(126, 6, 5, 10),  -- 0 Punkte
(127, 7, 5, 7),  -- 8 Punkte
(128, 8, 5, 6),  -- 10 Punkte
(129, 9, 5, 3),  -- 16 Punkte
(130, 10, 5, 4),  -- 14 Punkte
(131, 11, 5, 6),  -- 10 Punkte
(132, 12, 5, 7),  -- 8 Punkte
(133, 13, 5, 10),  -- 0 Punkte
(134, 14, 5, 5),  -- 12 Punkte
(135, 15, 5, 7),  -- 8 Punkte
(136, 16, 5, 3),  -- 16 Punkte
(137, 17, 5, 4),  -- 14 Punkte
(138, 18, 5, 6),  -- 10 Punkte
(139, 19, 5, 10),  -- 0 Punkte
(140, 20, 5, 8),  -- 6 Punkte
(141, 21, 5, 6),  -- 10 Punkte
(142, 22, 5, 2),  -- 18 Punkte
(143, 23, 5, 7),  -- 8 Punkte
(144, 24, 5, 9),  -- 4 Punkte
(145, 25, 5, 8),  -- 6 Punkte
(146, 26, 5, 9),  -- 4 Punkte
(147, 27, 5, 4),  -- 14 Punkte
(148, 28, 5, 5),  -- 12 Punkte
(149, 29, 5, 8),  -- 6 Punkte
(150, 30, 5, 6),  -- 10 Punkte
-- player_event 6 (24 Tiere)
(151, 1, 6, 3),  -- 16 Punkte
(152, 2, 6, 1),  -- 20 Punkte
(153, 3, 6, 2),  -- 18 Punkte
(154, 4, 6, 9),  -- 4 Punkte
(155, 5, 6, 2),  -- 18 Punkte
(156, 6, 6, 5),  -- 12 Punkte
(157, 7, 6, 5),  -- 12 Punkte
(158, 8, 6, 7),  -- 8 Punkte
(159, 9, 6, 1),  -- 20 Punkte
(160, 10, 6, 6),  -- 10 Punkte
(161, 11, 6, 4),  -- 14 Punkte
(162, 12, 6, 4),  -- 14 Punkte
(163, 13, 6, 4),  -- 14 Punkte
(164, 14, 6, 3),  -- 16 Punkte
(165, 15, 6, 10),  -- 0 Punkte
(166, 16, 6, 6),  -- 10 Punkte
(167, 17, 6, 8),  -- 6 Punkte
(168, 18, 6, 3),  -- 16 Punkte
(169, 19, 6, 6),  -- 10 Punkte
(170, 20, 6, 5),  -- 12 Punkte
(171, 21, 6, 4),  -- 14 Punkte
(172, 22, 6, 6),  -- 10 Punkte
(173, 23, 6, 7),  -- 8 Punkte
(174, 24, 6, 2),  -- 18 Punkte
-- player_event 7 (24 Tiere)
(175, 1, 7, 5),  -- 12 Punkte
(176, 2, 7, 3),  -- 16 Punkte
(177, 3, 7, 9),  -- 4 Punkte
(178, 4, 7, 2),  -- 18 Punkte
(179, 5, 7, 6),  -- 10 Punkte
(180, 6, 7, 8),  -- 6 Punkte
(181, 7, 7, 5),  -- 12 Punkte
(182, 8, 7, 7),  -- 8 Punkte
(183, 9, 7, 3),  -- 16 Punkte
(184, 10, 7, 7),  -- 8 Punkte
(185, 11, 7, 8),  -- 6 Punkte
(186, 12, 7, 3),  -- 16 Punkte
(187, 13, 7, 6),  -- 10 Punkte
(188, 14, 7, 8),  -- 6 Punkte
(189, 15, 7, 6),  -- 10 Punkte
(190, 16, 7, 10),  -- 0 Punkte
(191, 17, 7, 3),  -- 16 Punkte
(192, 18, 7, 8),  -- 6 Punkte
(193, 19, 7, 5),  -- 12 Punkte
(194, 20, 7, 5),  -- 12 Punkte
(195, 21, 7, 5),  -- 12 Punkte
(196, 22, 7, 2),  -- 18 Punkte
(197, 23, 7, 4),  -- 14 Punkte
(198, 24, 7, 5),  -- 12 Punkte
-- player_event 8 (24 Tiere)
(199, 1, 8, 4),  -- 14 Punkte
(200, 2, 8, 6),  -- 10 Punkte
(201, 3, 8, 8),  -- 6 Punkte
(202, 4, 8, 5),  -- 12 Punkte
(203, 5, 8, 5),  -- 12 Punkte
(204, 6, 8, 4),  -- 14 Punkte
(205, 7, 8, 5),  -- 12 Punkte
(206, 8, 8, 3),  -- 16 Punkte
(207, 9, 8, 8),  -- 6 Punkte
(208, 10, 8, 8),  -- 6 Punkte
(209, 11, 8, 8),  -- 6 Punkte
(210, 12, 8, 8),  -- 6 Punkte
(211, 13, 8, 4),  -- 14 Punkte
(212, 14, 8, 10),  -- 0 Punkte
(213, 15, 8, 8),  -- 6 Punkte
(214, 16, 8, 6),  -- 10 Punkte
(215, 17, 8, 5),  -- 12 Punkte
(216, 18, 8, 8),  -- 6 Punkte
(217, 19, 8, 8),  -- 6 Punkte
(218, 20, 8, 7),  -- 8 Punkte
(219, 21, 8, 10),  -- 0 Punkte
(220, 22, 8, 5),  -- 12 Punkte
(221, 23, 8, 3),  -- 16 Punkte
(222, 24, 8, 6),  -- 10 Punkte
-- player_event 9 (24 Tiere)
(223, 1, 9, 6),  -- 10 Punkte
(224, 2, 9, 6),  -- 10 Punkte
(225, 3, 9, 2),  -- 18 Punkte
(226, 4, 9, 7),  -- 8 Punkte
(227, 5, 9, 6),  -- 10 Punkte
(228, 6, 9, 6),  -- 10 Punkte
(229, 7, 9, 4),  -- 14 Punkte
(230, 8, 9, 4),  -- 14 Punkte
(231, 9, 9, 4),  -- 14 Punkte
(232, 10, 9, 6),  -- 10 Punkte
(233, 11, 9, 2),  -- 18 Punkte
(234, 12, 9, 4),  -- 14 Punkte
(235, 13, 9, 10),  -- 0 Punkte
(236, 14, 9, 3),  -- 16 Punkte
(237, 15, 9, 7),  -- 8 Punkte
(238, 16, 9, 7),  -- 8 Punkte
(239, 17, 9, 7),  -- 8 Punkte
(240, 18, 9, 3),  -- 16 Punkte
(241, 19, 9, 6),  -- 10 Punkte
(242, 20, 9, 6),  -- 10 Punkte
(243, 21, 9, 4),  -- 14 Punkte
(244, 22, 9, 8),  -- 6 Punkte
(245, 23, 9, 4),  -- 14 Punkte
(246, 24, 9, 4);  -- 14 Punkte
