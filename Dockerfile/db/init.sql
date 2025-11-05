CREATE DATABASE IF NOT EXISTS cinema_db;
USE cinema_db;

-- 1. Users
CREATE TABLE IF NOT EXISTS Users (
    Id          INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    Username    VARCHAR(50)  NOT NULL UNIQUE,
    Password    VARCHAR(100) NOT NULL,
    FirstName   VARCHAR(100) NOT NULL,
    LastName    VARCHAR(100) NOT NULL,
    Email       VARCHAR(255) NOT NULL UNIQUE,
    PhoneNumber VARCHAR(30)  NOT NULL,
    -- Concurrency token expected by EF Core ([Timestamp] on byte[] RowVersion)
    RowVersion  BINARY(8)    NULL,
    IsAdmin     TINYINT(1)   NOT NULL DEFAULT 0
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;


-- 2. Cinemas (fixed list with room size n x m)
CREATE TABLE IF NOT EXISTS Cinemas (
    Id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    Name        VARCHAR(100) NOT NULL,
    RoomNumber  VARCHAR(50) NOT NULL,
    TotalRows   INT NOT NULL,
    SeatsPerRow INT NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- 3. Screenings (each assigned to a cinema)
CREATE TABLE IF NOT EXISTS Screenings (
    Id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    CinemaId    INT NOT NULL,
    MovieTitle   VARCHAR(200) NOT NULL,
    StartTime   DATETIME NOT NULL,
    EndTime     DATETIME NOT NULL,
    CONSTRAINT fk_screenings_cinema
        FOREIGN KEY (CinemaId) REFERENCES Cinemas(Id)
        ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- 4. Reservations
CREATE TABLE IF NOT EXISTS Reservations (
    Id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    UserId      INT NOT NULL,
    ScreeningId INT NOT NULL,
    -- SeatNumber stores the seat identifier (eg. 'A5') as string to match the model
    SeatNumber  VARCHAR(10) NOT NULL,
    CONSTRAINT fk_reservations_user
        FOREIGN KEY (UserId) REFERENCES Users(Id)
        ON DELETE CASCADE,
    CONSTRAINT fk_reservations_screening
        FOREIGN KEY (ScreeningId) REFERENCES Screenings(Id)
        ON DELETE CASCADE,
    CONSTRAINT uc_seat_reservation UNIQUE (ScreeningId, SeatNumber)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Sample Data Insertion
INSERT INTO Cinemas (Name, RoomNumber, TotalRows, SeatsPerRow) VALUES
    ('Cinema Hall 1', 'Room 1', 10, 15),
    ('Cinema Hall 2', 'Hall A', 8, 12);

-- Sample Users (passwords are plaintext placeholders; replace with hashes in production)
INSERT INTO Users (Username, Password, FirstName, LastName, Email, PhoneNumber, IsAdmin) VALUES
    ('admin', 'admin', 'Admin', 'User', 'admin@cinema.com', '1234567890', 1),
    ('admin123', 'admin123', 'admin123', 'User', 'admin123@cinema.com', '12345678', 1),
    ('john', '123', 'John', 'Doe', 'john.doe@email.com', '0987654321', 0),
    ('jane', '123', 'Jane', 'Smith', 'jane.smith@email.com', '5555555555', 0);

-- Sample screenings with start and end times
INSERT INTO Screenings (CinemaId, MovieTitle, StartTime, EndTime) VALUES
    (1, 'Inception', '2024-07-01 18:00:00', '2024-07-01 20:30:00'),
    (1, 'The Matrix', '2024-07-01 21:00:00', '2024-07-01 23:00:00'),
    (2, 'Interstellar', '2024-07-01 19:00:00', '2024-07-01 21:45:00');

-- Demo screening within the next 7 days (adjust date as needed). This ensures the "Upcoming Movies" card shows at least one item on a fresh DB.
INSERT INTO Screenings (CinemaId, MovieTitle, StartTime, EndTime) VALUES
    (1, 'Demo: Coming Soon', '2025-11-07 19:00:00', '2025-11-07 21:30:00');

-- Dynamic demo for Cinema Hall 2: schedule a screening 3 days from current date at 19:00 so Hall 2 shows sample data on fresh DBs.
-- Uses CURDATE() so it always lands within the next 7 days when the DB is created.
INSERT INTO Screenings (CinemaId, MovieTitle, StartTime, EndTime)
VALUES (
    2,
    'Demo: Hall 2 - Coming Soon',
    CONCAT(DATE_ADD(CURDATE(), INTERVAL 3 DAY), ' 19:00:00'),
    CONCAT(DATE_ADD(CURDATE(), INTERVAL 3 DAY), ' 21:30:00')
);

-- SeatNumber values use a human-friendly format (RowLetter+SeatNumber)
INSERT INTO Reservations (UserId, ScreeningId, SeatNumber) VALUES
    (2, 1, 'C5'),
    (3, 2, 'D7'),
    (2, 3, 'B10');

-- Seed a reservation for the Demo: Coming Soon screening (static demo)
INSERT INTO Reservations (UserId, ScreeningId, SeatNumber)
VALUES ( 2, (SELECT Id FROM Screenings WHERE MovieTitle = 'Demo: Coming Soon' ORDER BY Id DESC LIMIT 1), 'A1');

-- Seed a reservation for the dynamic Hall 2 demo screening
INSERT INTO Reservations (UserId, ScreeningId, SeatNumber)
VALUES ( 2, (SELECT Id FROM Screenings WHERE MovieTitle = 'Demo: Hall 2 - Coming Soon' ORDER BY Id DESC LIMIT 1), 'B2');




-- Helpful commands (adjust container name/credentials as needed):
-- docker compose down -v
-- docker compose up -d
-- docker exec -it <container_id> mysql -u cinema_user -p cinema_db
-- password: cinema_pass



-- docker exec -i cinema-mysql mysql -u root cinema_db -e "SHOW TABLES; DESC Cinemas; 
-- SELECT * FROM Users WHERE Username='admin';"



-- docker exec -i cinema-mysql mysql -u root -prootpassword cinema_db -e 
-- "SHOW TABLES; DESC Cinemas; SELECT Username, IsAdmin FROM Users;"
















