USE master;
GO

DROP DATABASE IF EXISTS RaceDayDB;
GO

CREATE DATABASE RaceDayDB;
GO

USE RaceDayDB;
GO

-- 1. Users Table (Handles both Organisers and Participants)
CREATE TABLE Users (
    UserID INT IDENTITY(1,1) PRIMARY KEY,
    FirstName NVARCHAR(50) NOT NULL,
    LastName NVARCHAR(50) NOT NULL,
    Email NVARCHAR(100) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(255) NOT NULL,
    UserRole NVARCHAR(20) NOT NULL CHECK (UserRole IN ('Organiser', 'Participant'))
);

-- 2. Event Types Table (Lookup table for Run, Walk, Cycle)
CREATE TABLE EventTypes (
    EventTypeID INT IDENTITY(1,1) PRIMARY KEY,
    TypeName NVARCHAR(20) NOT NULL UNIQUE CHECK (TypeName IN ('Run', 'Walk', 'Cycle'))
);

-- 3. Events Table
CREATE TABLE Events (
    EventID INT IDENTITY(1,1) PRIMARY KEY,
    OrganiserID INT NOT NULL,
    Name NVARCHAR(100) NOT NULL,
    Description NVARCHAR(255) NOT NULL,
    EventDate DATETIME NOT NULL,
    Location NVARCHAR(100) NOT NULL,
    Distance DECIMAL(5,2) NOT NULL CHECK (Distance > 0),
    EventTypeID INT NOT NULL,
    CONSTRAINT FK_Events_Users FOREIGN KEY (OrganiserID) REFERENCES Users(UserID),
    CONSTRAINT FK_Events_EventTypes FOREIGN KEY (EventTypeID) REFERENCES EventTypes(EventTypeID)
);

-- 4. Categories Table (e.g., Under 20, Senior, 10km, 21km)
CREATE TABLE Categories (
    CategoryID INT IDENTITY(1,1) PRIMARY KEY,
    EventID INT NOT NULL,
    CategoryName NVARCHAR(50) NOT NULL,
    CONSTRAINT FK_Categories_Events FOREIGN KEY (EventID) REFERENCES Events(EventID) ON DELETE CASCADE
);

-- 5. Enrolments Table
CREATE TABLE Enrolments (
    EnrolmentID INT IDENTITY(1,1) PRIMARY KEY,
    ParticipantID INT NOT NULL,
    CategoryID INT NOT NULL,
    Status NVARCHAR(20) NOT NULL DEFAULT 'Confirmed' CHECK (Status IN ('Pending', 'Confirmed', 'Cancelled')),
    CONSTRAINT UQ_Participant_Category UNIQUE (ParticipantID, CategoryID),
    CONSTRAINT FK_Enrolments_Users FOREIGN KEY (ParticipantID) REFERENCES Users(UserID),
    CONSTRAINT FK_Enrolments_Categories FOREIGN KEY (CategoryID) REFERENCES Categories(CategoryID)
);

-- 6. Results Table
CREATE TABLE Results (
    ResultID INT IDENTITY(1,1) PRIMARY KEY,
    EnrolmentID INT NOT NULL UNIQUE,
    FinishTime TIME NOT NULL,
    FinishingPosition INT NOT NULL CHECK (FinishingPosition > 0),
    CONSTRAINT FK_Results_Enrolments FOREIGN KEY (EnrolmentID) REFERENCES Enrolments(EnrolmentID) ON DELETE CASCADE
);
GO

-- SEED DATA (Passwords correspond to SHA-256 hash of 'Password123')
INSERT INTO Users (FirstName, LastName, Email, PasswordHash, UserRole) VALUES 
('Stacey', 'Byrne', 'stacey@raceday.com', 'ef92b778bafe771e89245b89ecbc08a44a4e166c06659911881f383d4473e94f', 'Organiser'),
('John', 'Doe', 'john@raceday.com', 'ef92b778bafe771e89245b89ecbc08a44a4e166c06659911881f383d4473e94f', 'Organiser'),
('Alice', 'Smith', 'alice@gmail.com', 'ef92b778bafe771e89245b89ecbc08a44a4e166c06659911881f383d4473e94f', 'Participant'),
('Bob', 'Jones', 'bob@gmail.com', 'ef92b778bafe771e89245b89ecbc08a44a4e166c06659911881f383d4473e94f', 'Participant');

INSERT INTO EventTypes (TypeName) VALUES ('Run'), ('Walk'), ('Cycle');

INSERT INTO Events (OrganiserID, Name, Description, EventDate, Location, Distance, EventTypeID) VALUES 
(1, 'Soweto Marathon', 'Annual road race across Soweto heritage landmarks', '2026-11-01 06:00:00', 'Soweto', 42.20, 1),
(1, 'Cape Town Cycle Tour', 'Scenic coastal cycling event around the peninsula', '2026-11-15 06:00:00', 'Cape Town', 109.00, 3),
(2, 'Pretoria Charity Walk', 'Community 5km family charity walk', '2026-10-25 08:00:00', 'Pretoria', 5.00, 2);

INSERT INTO Categories (EventID, CategoryName) VALUES 
(1, 'Open Marathon 42.2km'), (1, 'Veterans 21km'),
(2, 'Elite Cyclists 109km'), (2, 'Under 20 Amateur'),
(3, 'Senior 5km Walk');

INSERT INTO Enrolments (ParticipantID, CategoryID, Status) VALUES 
(3, 1, 'Confirmed'),
(4, 3, 'Confirmed'),
(3, 5, 'Confirmed');

INSERT INTO Results (EnrolmentID, FinishTime, FinishingPosition) VALUES 
(1, '03:15:22', 45),
(2, '02:45:10', 12);
GO