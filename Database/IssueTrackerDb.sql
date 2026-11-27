/* Community Bug/Issue Tracker - database script for SQL Server.
   Safe to run more than once: it only creates what is missing. */

IF DB_ID(N'IssueTrackerDb') IS NULL
    CREATE DATABASE IssueTrackerDb;
GO

USE IssueTrackerDb;
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
CREATE TABLE dbo.Users
(
    UserId       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    FullName     NVARCHAR(100) NOT NULL,
    Email        NVARCHAR(256) NOT NULL CONSTRAINT UQ_Users_Email UNIQUE,
    PasswordHash NVARCHAR(500) NOT NULL,
    Role         NVARCHAR(20)  NOT NULL CONSTRAINT DF_Users_Role DEFAULT N'Member'
                 CONSTRAINT CK_Users_Role CHECK (Role IN (N'Member', N'Admin')),
    CreatedAt    DATETIME2(0)  NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT SYSDATETIME()
);
GO

IF OBJECT_ID(N'dbo.Categories', N'U') IS NULL
CREATE TABLE dbo.Categories
(
    CategoryId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Categories PRIMARY KEY,
    Name       NVARCHAR(50) NOT NULL CONSTRAINT UQ_Categories_Name UNIQUE,
    IsActive   BIT NOT NULL CONSTRAINT DF_Categories_IsActive DEFAULT 1
);
GO

IF OBJECT_ID(N'dbo.Issues', N'U') IS NULL
CREATE TABLE dbo.Issues
(
    IssueId     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Issues PRIMARY KEY,
    Title       NVARCHAR(150)  NOT NULL,
    Description NVARCHAR(4000) NOT NULL,
    CategoryId  INT NOT NULL CONSTRAINT FK_Issues_Categories REFERENCES dbo.Categories(CategoryId),
    Priority    NVARCHAR(20) NOT NULL
                CONSTRAINT CK_Issues_Priority CHECK (Priority IN (N'Low', N'Medium', N'High', N'Critical')),
    Status      NVARCHAR(20) NOT NULL CONSTRAINT DF_Issues_Status DEFAULT N'Open'
                CONSTRAINT CK_Issues_Status CHECK (Status IN (N'Open', N'In Progress', N'Resolved', N'Closed')),
    ReportedBy  INT NOT NULL CONSTRAINT FK_Issues_Users REFERENCES dbo.Users(UserId),
    CreatedAt   DATETIME2(0) NOT NULL CONSTRAINT DF_Issues_CreatedAt DEFAULT SYSDATETIME(),
    UpdatedAt   DATETIME2(0) NULL
);
GO

IF OBJECT_ID(N'dbo.Comments', N'U') IS NULL
CREATE TABLE dbo.Comments
(
    CommentId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Comments PRIMARY KEY,
    IssueId   INT NOT NULL CONSTRAINT FK_Comments_Issues REFERENCES dbo.Issues(IssueId) ON DELETE CASCADE,
    UserId    INT NOT NULL CONSTRAINT FK_Comments_Users REFERENCES dbo.Users(UserId),
    Body      NVARCHAR(1000) NOT NULL,
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Comments_CreatedAt DEFAULT SYSDATETIME()
);
GO

IF OBJECT_ID(N'dbo.Votes', N'U') IS NULL
CREATE TABLE dbo.Votes
(
    IssueId INT NOT NULL CONSTRAINT FK_Votes_Issues REFERENCES dbo.Issues(IssueId) ON DELETE CASCADE,
    UserId  INT NOT NULL CONSTRAINT FK_Votes_Users REFERENCES dbo.Users(UserId),
    VotedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Votes_VotedAt DEFAULT SYSDATETIME(),
    CONSTRAINT PK_Votes PRIMARY KEY (IssueId, UserId)
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Issues_Status' AND object_id = OBJECT_ID(N'dbo.Issues'))
    CREATE INDEX IX_Issues_Status ON dbo.Issues(Status);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Comments_IssueId' AND object_id = OBJECT_ID(N'dbo.Comments'))
    CREATE INDEX IX_Comments_IssueId ON dbo.Comments(IssueId);
GO

/* Used by the Web Forms report page */
CREATE OR ALTER PROCEDURE dbo.usp_CategorySummary
AS
BEGIN
    SET NOCOUNT ON;

    SELECT c.Name AS Category,
           SUM(CASE WHEN i.Status = N'Open' THEN 1 ELSE 0 END)        AS OpenCount,
           SUM(CASE WHEN i.Status = N'In Progress' THEN 1 ELSE 0 END) AS InProgressCount,
           SUM(CASE WHEN i.Status = N'Resolved' THEN 1 ELSE 0 END)    AS ResolvedCount,
           SUM(CASE WHEN i.Status = N'Closed' THEN 1 ELSE 0 END)      AS ClosedCount,
           COUNT(i.IssueId) AS TotalCount
    FROM dbo.Categories AS c
    LEFT JOIN dbo.Issues AS i ON i.CategoryId = c.CategoryId
    GROUP BY c.Name
    ORDER BY c.Name;
END
GO

INSERT INTO dbo.Categories (Name)
SELECT v.Name
FROM (VALUES (N'Software Bug'), (N'Website'), (N'Infrastructure'), (N'Safety'), (N'Other')) AS v(Name)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Categories AS c WHERE c.Name = v.Name);
GO

/* To make an administrator: register in the web app first, then run this
   with your own email address, and log out and log in again.

UPDATE dbo.Users SET Role = N'Admin' WHERE Email = N'you@example.com';
*/
