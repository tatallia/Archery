USE archery;
SET FOREIGN_KEY_CHECKS = 0;

TRUNCATE Targets;
TRUNCATE UserEvents;
TRUNCATE Users;
TRUNCATE Events;
TRUNCATE ArcheryTrails;

SET FOREIGN_KEY_CHECKS = 1;



-- User
INSERT INTO Users (Id, Nickname, Email, Firstname, Lastname) VALUES
(1, 'ArrowMaster', 'arrowmaster@gmail.com', 'Elias', 'Leonhartsberger'),
(2, 'Bullseye', 'bullseye@gmail.com', 'Nataliia', 'Bureiko'),
(3, 'RobinHood', 'robin@gmail.com', 'Emilio', 'Klein');

-- ArcheryTrail
INSERT INTO ArcheryTrails (Id, Name, PostalCode, AnimalCount, Location) VALUES
(1, 'Muehlviertel Trail', '4232', 10, 'Hagenberg'),
(2, 'Waldparcours Linz', '4040', 15, 'Linz');

-- Event
INSERT INTO Events (Id, Date, ArcheryTrailId) VALUES
(1, '2026-12-01 09:00:00', 1),
(2, '2026-12-02 10:00:00', 2);

-- User_Event
INSERT INTO UserEvents (Id, UserId, EventId) VALUES
(1, 1, 1),
(2, 2, 1),
(3, 3, 1),
(4, 1, 2);

-- Target
INSERT INTO Targets (Id, Number, Points, UserEventId) VALUES
-- Elias beim Event 1
(1, 1, 20, 1),
(2, 2, 18, 1),
(3, 3, 16, 1),
(4, 4, 20, 1),
(5, 5, 14, 1),

-- Nataliia beim Event 1
(6, 1, 18, 2),
(7, 2, 20, 2),
(8, 3, 20, 2),
(9, 4, 16, 2),
(10, 5, 18, 2),

-- Emilio beim Event 1
(11, 1, 14, 3),
(12, 2, 18, 3),
(13, 3, 20, 3),
(14, 4, 20, 3),
(15, 5, 20, 3),

-- Elias beim Event 2
(16, 1, 20, 4),
(17, 2, 20, 4),
(18, 3, 18, 4),
(19, 4, 16, 4),
(20, 5, 20, 4);