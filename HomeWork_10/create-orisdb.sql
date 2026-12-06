CREATE DATABASE OrisDb;
GO

USE OrisDb;
GO

CREATE TABLE Users
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL,
    Email NVARCHAR(255) NOT NULL,
    Age INT NOT NULL
);

INSERT INTO Users (Name, Email, Age)
VALUES
    (N'Alex', N'alex@example.com', 20),
    (N'Maria', N'maria@example.com', 21),
    (N'Ivan', N'ivan@example.com', 19);

CREATE TABLE Products
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL,
    Price DECIMAL(18, 2) NOT NULL
);

INSERT INTO Products (Name, Price)
VALUES
    (N'Хлеб', 39.90),
    (N'Молоко', 89.50),
    (N'Сыр', 450.00);
GO

SELECT * FROM Users;
SELECT * FROM Products;
