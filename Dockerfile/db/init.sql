CREATE DATABASE IF NOT EXISTS cinema_db;
USE cinema_db;

-- 1. Users (TIMESTAMP for optimistic locking)
CREATE TABLE IF NOT EXISTS Users (
    Id          INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    Username    VARCHAR(50)  NOT NULL UNIQUE,
    Password    VARCHAR(100) NOT NULL,
    FirstName   VARCHAR(100) NOT NULL,
    LastName    VARCHAR(100) NOT NULL,
    Email       VARCHAR(255) NOT NULL UNIQUE,
    PhoneNumber VARCHAR(30)  NOT NULL,
    IsAdmin     TINYINT(1)   NOT NULL DEFAULT 0,
    -- Optimistic locking: TIMESTAMP auto-updates on every row change
    RowVersion  TIMESTAMP DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- 2. Cinemas (TIMESTAMP for optimistic locking)
CREATE TABLE IF NOT EXISTS Cinemas (
    Id          INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    Name        VARCHAR(150) NOT NULL UNIQUE,
    RoomNumber  VARCHAR(50)  NOT NULL,
    TotalRows   INT NOT NULL,
    SeatsPerRow INT NOT NULL,
    -- Optimistic locking timestamp
    RowVersion  TIMESTAMP DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- 3. Screenings (TIMESTAMP for optimistic locking)
CREATE TABLE IF NOT EXISTS Screenings (
    Id          INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    CinemaId    INT NOT NULL,
    MovieTitle  VARCHAR(200) NOT NULL,
    StartTime   DATETIME NOT NULL,
    EndTime     DATETIME NOT NULL,
    -- Optimistic locking timestamp
    RowVersion  TIMESTAMP DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    CONSTRAINT fk_screenings_cinema
        FOREIGN KEY (CinemaId) REFERENCES Cinemas(Id)
        ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- 4. Reservations (TIMESTAMP for optimistic locking)
CREATE TABLE IF NOT EXISTS Reservations (
    Id          INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    UserId      INT NOT NULL,
    ScreeningId INT NOT NULL,
    SeatNumber  VARCHAR(10) NOT NULL,
    -- Optimistic locking timestamp
    RowVersion  TIMESTAMP DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    CONSTRAINT fk_reservations_user
        FOREIGN KEY (UserId) REFERENCES Users(Id)
        ON DELETE CASCADE,
    CONSTRAINT fk_reservations_screening
        FOREIGN KEY (ScreeningId) REFERENCES Screenings(Id)
        ON DELETE CASCADE,
    CONSTRAINT uc_seat_reservation UNIQUE (ScreeningId, SeatNumber)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ========================================
-- SAMPLE DATA: CINEMAS
-- ========================================
INSERT INTO Cinemas (Name, RoomNumber, TotalRows, SeatsPerRow) VALUES
    ('Cinema Hall 1', 'Room 1', 10, 15),
    ('Cinema Hall 2', 'Hall A', 8, 12),
    ('Cinema Hall 3', 'Room 2', 12, 20),
    ('IMAX Theater', 'IMAX 1', 15, 25),
    ('VIP Lounge', 'VIP Suite', 5, 8);

-- ========================================
-- SAMPLE DATA: USERS (3 Admins + 6 Regular Users)
-- ========================================
INSERT INTO Users (Username, Password, FirstName, LastName, Email, PhoneNumber, IsAdmin) VALUES
    -- ADMINS (IsAdmin = 1)
    ('admin', 'admin', 'Admin', 'User', 'admin@cinema.com', '1234567890', 1),
    ('admin2', 'admin123', 'Sarah', 'Johnson', 'sarah.admin@cinema.com', '2345678901', 1),
    ('admin3', 'admin456', 'Michael', 'Brown', 'michael.admin@cinema.com', '3456789012', 1),
    
    -- REGULAR USERS (IsAdmin = 0)
    ('jane', '123', 'Jane', 'Smith', 'jane.smith@email.com', '5555555555', 0),
    ('john', 'pass123', 'John', 'Doe', 'john.doe@email.com', '6666666666', 0),
    ('alice', 'alice2024', 'Alice', 'Williams', 'alice.williams@email.com', '7777777777', 0),
    ('bob', 'bob2024', 'Bob', 'Taylor', 'bob.taylor@email.com', '8888888888', 0),
    ('charlie', 'charlie123', 'Charlie', 'Davis', 'charlie.davis@email.com', '9999999999', 0),
    ('emma', 'emma2024', 'Emma', 'Wilson', 'emma.wilson@email.com', '1010101010', 0);

-- ========================================
-- SAMPLE DATA: SCREENINGS (Past, Current, Future)
-- ========================================
INSERT INTO Screenings (CinemaId, MovieTitle, StartTime, EndTime) VALUES
    -- Past screenings (for history)
    (1, 'Inception', '2024-07-01 18:00:00', '2024-07-01 20:30:00'),
    (2, 'Interstellar', '2024-07-01 19:00:00', '2024-07-01 21:45:00'),
    (3, 'The Dark Knight', '2024-08-15 17:00:00', '2024-08-15 19:30:00'),
    (4, 'Avatar', '2024-09-10 20:00:00', '2024-09-10 23:00:00'),
    
    -- Current/Recent screenings (within last 30 days)
    (1, 'Dune: Part Two', '2024-10-25 18:30:00', '2024-10-25 21:15:00'),
    (2, 'Oppenheimer', '2024-10-28 19:00:00', '2024-10-28 22:00:00'),
    (3, 'Barbie', '2024-11-01 16:00:00', '2024-11-01 18:00:00'),
    
    -- Upcoming screenings (future dates from today onwards)
    (1, 'The Matrix Resurrections', '2024-11-28 18:00:00', '2024-11-28 20:30:00'),
    (2, 'John Wick: Chapter 4', '2024-11-29 19:30:00', '2024-11-29 22:00:00'),
    (3, 'Guardians of the Galaxy Vol. 3', '2024-11-30 17:00:00', '2024-11-30 19:30:00'),
    (4, 'Spider-Man: Across the Spider-Verse', '2024-12-01 20:00:00', '2024-12-01 22:30:00'),
    (5, 'Mission: Impossible - Dead Reckoning', '2024-12-02 18:30:00', '2024-12-02 21:15:00'),
    (1, 'Top Gun: Maverick', '2024-12-05 19:00:00', '2024-12-05 21:30:00'),
    (2, 'Everything Everywhere All at Once', '2024-12-07 17:30:00', '2024-12-07 20:00:00'),
    (3, 'The Batman', '2024-12-10 20:30:00', '2024-12-10 23:30:00'),
    (4, 'Avengers: Endgame (Re-release)', '2024-12-15 18:00:00', '2024-12-15 21:00:00'),
    (5, 'Parasite', '2024-12-20 19:30:00', '2024-12-20 21:45:00'),
    (1, 'Joker', '2024-12-25 20:00:00', '2024-12-25 22:30:00'),
    (2, 'Tenet', '2024-12-28 18:30:00', '2024-12-28 21:00:00'),
    (3, 'Blade Runner 2049', '2025-01-01 17:00:00', '2025-01-01 19:45:00');

-- ========================================
-- SAMPLE DATA: RESERVATIONS
-- ========================================

-- Jane's reservations (User ID: 4)
-- Past movie: Inception (Screening ID: 1)
INSERT INTO Reservations (UserId, ScreeningId, SeatNumber) VALUES
    (4, 1, 'A5'),
    (4, 1, 'A6'),  -- Jane booked 2 seats for Inception
    
-- Current movie: Dune: Part Two (Screening ID: 5)
    (4, 5, 'C8'),
    
-- Future movie: The Matrix Resurrections (Screening ID: 8)
    (4, 8, 'D10'),
    (4, 8, 'D11'), -- Jane booked 2 seats for Matrix
    
-- Future movie: Spider-Man (Screening ID: 11)
    (4, 11, 'E12'),
    
-- Future movie: Everything Everywhere All at Once (Screening ID: 14)
    (4, 14, 'B7');

-- John's reservations (User ID: 5)
INSERT INTO Reservations (UserId, ScreeningId, SeatNumber) VALUES
    (5, 2, 'B3'),   -- Interstellar (past)
    (5, 6, 'F5'),   -- Oppenheimer (current)
    (5, 9, 'G8'),   -- John Wick (future)
    (5, 13, 'H10'); -- Top Gun: Maverick (future)

-- Alice's reservations (User ID: 6)
INSERT INTO Reservations (UserId, ScreeningId, SeatNumber) VALUES
    (6, 3, 'C7'),   -- The Dark Knight (past)
    (6, 7, 'D9'),   -- Barbie (current)
    (6, 10, 'E11'), -- Guardians of the Galaxy (future)
    (6, 15, 'F14'), -- The Batman (future)
    (6, 18, 'G16'); -- Joker (future)

-- Bob's reservations (User ID: 7)
INSERT INTO Reservations (UserId, ScreeningId, SeatNumber) VALUES
    (7, 4, 'A1'),   -- Avatar (past)
    (7, 11, 'B2'),  -- Spider-Man (future)
    (7, 12, 'C3');  -- Mission: Impossible (future)

-- Charlie's reservations (User ID: 8)
INSERT INTO Reservations (UserId, ScreeningId, SeatNumber) VALUES
    (8, 8, 'D4'),   -- The Matrix Resurrections (future)
    (8, 16, 'E5'),  -- Avengers: Endgame (future)
    (8, 19, 'F6');  -- Tenet (future)

-- Emma's reservations (User ID: 9)
INSERT INTO Reservations (UserId, ScreeningId, SeatNumber) VALUES
    (9, 5, 'G7'),   -- Dune: Part Two (current)
    (9, 14, 'H8'),  -- Everything Everywhere All at Once (future)
    (9, 17, 'A9'),  -- Parasite (future)
    (9, 20, 'B10'); -- Blade Runner 2049 (future)

-- Additional mixed reservations (simulate busy screenings)
INSERT INTO Reservations (UserId, ScreeningId, SeatNumber) VALUES
    -- The Matrix Resurrections (Screening ID: 8) - popular screening
    (5, 8, 'A1'),
    (6, 8, 'A2'),
    (7, 8, 'A3'),
    (9, 8, 'B5'),
    
    -- Spider-Man (Screening ID: 11) - popular screening
    (5, 11, 'D5'),
    (6, 11, 'D6'),
    (8, 11, 'D7'),
    (9, 11, 'D8'),
    
    -- Top Gun: Maverick (Screening ID: 13)
    (4, 13, 'E3'),
    (6, 13, 'E4'),
    (7, 13, 'E5'),
    
    -- Avengers: Endgame (Screening ID: 16) - blockbuster
    (4, 16, 'F8'),
    (5, 16, 'F9'),
    (6, 16, 'F10'),
    (7, 16, 'F11'),
    (9, 16, 'F12');