IF DB_ID(N'ChudoObuvDiagram') IS NULL
    EXEC(N'CREATE DATABASE [ChudoObuvDiagram]');
GO

USE [ChudoObuvDiagram];
GO

CREATE TABLE dbo.Role
(
    RoleId int IDENTITY(1, 1) NOT NULL,
    [Name] nvarchar(100) NOT NULL,
    CONSTRAINT PK_Role PRIMARY KEY (RoleId),
    CONSTRAINT UQ_Role_Name UNIQUE ([Name])
);
GO

CREATE TABLE dbo.[User]
(
    UserId int IDENTITY(1, 1) NOT NULL,
    RoleId int NOT NULL,
    Login nvarchar(50) NOT NULL,
    Surname nvarchar(100) NOT NULL,
    [Name] nvarchar(100) NOT NULL,
    Patronymic nvarchar(100) NOT NULL,
    CONSTRAINT PK_User PRIMARY KEY (UserId),
    CONSTRAINT UQ_User_Login UNIQUE (Login),
    CONSTRAINT FK_User_Role FOREIGN KEY (RoleId)
        REFERENCES dbo.Role (RoleId)
        ON UPDATE CASCADE
        ON DELETE NO ACTION
);
GO

CREATE TABLE dbo.Product
(
    ProductId int IDENTITY(1, 1) NOT NULL,
    Category nvarchar(100) NOT NULL,
    Subcategory nvarchar(100) NOT NULL,
    Manufacturer nvarchar(200) NOT NULL,
    Title nvarchar(300) NOT NULL,
    Picture nvarchar(260) NULL,
    Material nvarchar(max) NOT NULL,
    Description nvarchar(max) NOT NULL,
    Price decimal(10, 2) NOT NULL,
    CONSTRAINT PK_Product PRIMARY KEY (ProductId),
    CONSTRAINT CK_Product_Price CHECK (Price >= 0)
);
GO

CREATE TABLE dbo.[Size]
(
    [Size] decimal(4, 2) NOT NULL,
    CONSTRAINT PK_Size PRIMARY KEY ([Size]),
    CONSTRAINT CK_Size_Positive CHECK ([Size] > 0)
);
GO

CREATE TABLE dbo.StockItem
(
    ProductId int NOT NULL,
    [Size] decimal(4, 2) NOT NULL,
    AvailableAmount int NOT NULL,
    CONSTRAINT PK_StockItem PRIMARY KEY (ProductId, [Size]),
    CONSTRAINT CK_StockItem_AvailableAmount CHECK (AvailableAmount >= 0),
    CONSTRAINT FK_StockItem_Product FOREIGN KEY (ProductId)
        REFERENCES dbo.Product (ProductId)
        ON UPDATE CASCADE
        ON DELETE NO ACTION,
    CONSTRAINT FK_StockItem_Size FOREIGN KEY ([Size])
        REFERENCES dbo.[Size] ([Size])
        ON UPDATE CASCADE
        ON DELETE NO ACTION
);
GO

CREATE TABLE dbo.[Order]
(
    OrderId int IDENTITY(1, 1) NOT NULL,
    UserId int NOT NULL,
    OrderDate datetime2(0) NOT NULL,
    CONSTRAINT PK_Order PRIMARY KEY (OrderId),
    CONSTRAINT FK_Order_User FOREIGN KEY (UserId)
        REFERENCES dbo.[User] (UserId)
        ON UPDATE CASCADE
        ON DELETE NO ACTION
);
GO

CREATE TABLE dbo.OrderItem
(
    OrderId int NOT NULL,
    ProductId int NOT NULL,
    [Size] decimal(4, 2) NOT NULL,
    Amount int NOT NULL,
    CONSTRAINT PK_OrderItem PRIMARY KEY (OrderId, ProductId, [Size]),
    CONSTRAINT CK_OrderItem_Amount CHECK (Amount > 0),
    CONSTRAINT FK_OrderItem_Order FOREIGN KEY (OrderId)
        REFERENCES dbo.[Order] (OrderId)
        ON UPDATE CASCADE
        ON DELETE CASCADE,
    CONSTRAINT FK_OrderItem_Product FOREIGN KEY (ProductId)
        REFERENCES dbo.Product (ProductId)
        ON UPDATE CASCADE
        ON DELETE NO ACTION,
    CONSTRAINT FK_OrderItem_Size FOREIGN KEY ([Size])
        REFERENCES dbo.[Size] ([Size])
        ON UPDATE CASCADE
        ON DELETE NO ACTION
);
GO
