IF DB_ID('MarketDB') IS NULL
    CREATE DATABASE MarketDB;
GO
USE MarketDB;
GO

DROP VIEW IF EXISTS vw_KategoriSatisOzeti, vw_EnCokSatanUrun, vw_EnCokUrunAlanMusteri,
                    vw_EnPahaliUrun, vw_SatisListesi, vw_MusteriListesi,
                    vw_UrunListesi, vw_KategoriListesi;
DROP TABLE IF EXISTS Satislar, Urunler, Musteriler, Kategoriler;
GO

CREATE TABLE Kategoriler (
    KategoriID   INT IDENTITY(1,1) PRIMARY KEY,
    KategoriAdi  NVARCHAR(50) NOT NULL UNIQUE
);

CREATE TABLE Urunler (
    UrunID      INT IDENTITY(1,1) PRIMARY KEY,
    UrunAdi     NVARCHAR(100) NOT NULL,
    KategoriID  INT NOT NULL,
    Fiyat       DECIMAL(10,2) NOT NULL CHECK (Fiyat >= 0),
    Stok        INT NOT NULL DEFAULT 0,
    CONSTRAINT FK_Urunler_Kategoriler FOREIGN KEY (KategoriID)
        REFERENCES Kategoriler(KategoriID)
);

CREATE TABLE Musteriler (
    MusteriID  INT IDENTITY(1,1) PRIMARY KEY,
    Ad         NVARCHAR(50) NOT NULL,
    Soyad      NVARCHAR(50) NOT NULL,
    Telefon    NVARCHAR(20) NULL,
    Sehir      NVARCHAR(50) NULL
);

CREATE TABLE Satislar (
    SatisID     INT IDENTITY(1,1) PRIMARY KEY,
    MusteriID   INT NOT NULL,
    UrunID      INT NOT NULL,
    Adet        INT NOT NULL CHECK (Adet > 0),
    BirimFiyat  DECIMAL(10,2) NOT NULL,
    Toplam      AS (Adet * BirimFiyat) PERSISTED,
    SatisTarihi DATETIME NOT NULL DEFAULT GETDATE(),
    CONSTRAINT FK_Satislar_Musteriler FOREIGN KEY (MusteriID) REFERENCES Musteriler(MusteriID),
    CONSTRAINT FK_Satislar_Urunler    FOREIGN KEY (UrunID)    REFERENCES Urunler(UrunID)
);
GO

CREATE NONCLUSTERED INDEX IX_Urunler_UrunAdi    ON Urunler(UrunAdi);
CREATE NONCLUSTERED INDEX IX_Urunler_KategoriID ON Urunler(KategoriID);
CREATE NONCLUSTERED INDEX IX_Musteriler_AdSoyad ON Musteriler(Ad, Soyad);
CREATE NONCLUSTERED INDEX IX_Satislar_MusteriID ON Satislar(MusteriID);
CREATE NONCLUSTERED INDEX IX_Satislar_UrunID    ON Satislar(UrunID);
GO

CREATE OR ALTER TRIGGER trg_Satislar_StokGuncelle
ON Satislar
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE u SET u.Stok = u.Stok + d.Adet
    FROM Urunler u
    JOIN (SELECT UrunID, SUM(Adet) AS Adet FROM deleted GROUP BY UrunID) d
      ON u.UrunID = d.UrunID;

    UPDATE u SET u.Stok = u.Stok - i.Adet
    FROM Urunler u
    JOIN (SELECT UrunID, SUM(Adet) AS Adet FROM inserted GROUP BY UrunID) i
      ON u.UrunID = i.UrunID;

    IF EXISTS (SELECT 1 FROM Urunler u JOIN inserted i ON u.UrunID = i.UrunID WHERE u.Stok < 0)
        THROW 50001, N'Yetersiz stok! Satış yapılamadı.', 1;
END
GO

CREATE OR ALTER VIEW vw_KategoriListesi AS
SELECT k.KategoriID, k.KategoriAdi, COUNT(u.UrunID) AS UrunSayisi
FROM Kategoriler k
LEFT JOIN Urunler u ON u.KategoriID = k.KategoriID
GROUP BY k.KategoriID, k.KategoriAdi;
GO

CREATE OR ALTER VIEW vw_UrunListesi AS
SELECT u.UrunID, u.UrunAdi, u.KategoriID, k.KategoriAdi, u.Fiyat, u.Stok
FROM Urunler u
JOIN Kategoriler k ON k.KategoriID = u.KategoriID;
GO

CREATE OR ALTER VIEW vw_MusteriListesi AS
SELECT MusteriID, Ad, Soyad, Ad + ' ' + Soyad AS AdSoyad, Telefon, Sehir
FROM Musteriler;
GO

CREATE OR ALTER VIEW vw_SatisListesi AS
SELECT s.SatisID, s.MusteriID, m.Ad + ' ' + m.Soyad AS Musteri,
       s.UrunID, u.UrunAdi, s.Adet, s.BirimFiyat, s.Toplam, s.SatisTarihi
FROM Satislar s
JOIN Musteriler m ON m.MusteriID = s.MusteriID
JOIN Urunler    u ON u.UrunID    = s.UrunID;
GO

CREATE OR ALTER VIEW vw_EnPahaliUrun AS
SELECT TOP 1 WITH TIES u.UrunAdi, k.KategoriAdi, u.Fiyat
FROM Urunler u JOIN Kategoriler k ON k.KategoriID = u.KategoriID
ORDER BY u.Fiyat DESC;
GO

CREATE OR ALTER VIEW vw_EnCokUrunAlanMusteri AS
SELECT TOP 1 WITH TIES m.Ad + ' ' + m.Soyad AS Musteri,
       SUM(s.Adet) AS ToplamAdet, SUM(s.Toplam) AS ToplamHarcama
FROM Satislar s JOIN Musteriler m ON m.MusteriID = s.MusteriID
GROUP BY m.MusteriID, m.Ad, m.Soyad
ORDER BY SUM(s.Adet) DESC;
GO

CREATE OR ALTER VIEW vw_EnCokSatanUrun AS
SELECT TOP 1 WITH TIES u.UrunAdi, SUM(s.Adet) AS SatilanAdet, SUM(s.Toplam) AS Ciro
FROM Satislar s JOIN Urunler u ON u.UrunID = s.UrunID
GROUP BY u.UrunID, u.UrunAdi
ORDER BY SUM(s.Adet) DESC;
GO

CREATE OR ALTER VIEW vw_KategoriSatisOzeti AS
SELECT k.KategoriAdi,
       ISNULL(SUM(s.Adet), 0)   AS SatilanAdet,
       ISNULL(SUM(s.Toplam), 0) AS Ciro
FROM Kategoriler k
LEFT JOIN Urunler  u ON u.KategoriID = k.KategoriID
LEFT JOIN Satislar s ON s.UrunID     = u.UrunID
GROUP BY k.KategoriAdi;
GO

CREATE OR ALTER PROCEDURE sp_KategoriEkle @KategoriAdi NVARCHAR(50) AS
BEGIN SET NOCOUNT ON;
    INSERT INTO Kategoriler (KategoriAdi) VALUES (@KategoriAdi);
END
GO
CREATE OR ALTER PROCEDURE sp_KategoriListele AS
BEGIN SET NOCOUNT ON;
    SELECT * FROM vw_KategoriListesi ORDER BY KategoriAdi;
END
GO
CREATE OR ALTER PROCEDURE sp_KategoriGuncelle @KategoriID INT, @KategoriAdi NVARCHAR(50) AS
BEGIN SET NOCOUNT ON;
    UPDATE Kategoriler SET KategoriAdi = @KategoriAdi WHERE KategoriID = @KategoriID;
END
GO
CREATE OR ALTER PROCEDURE sp_KategoriSil @KategoriID INT AS
BEGIN SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM Urunler WHERE KategoriID = @KategoriID)
        THROW 50002, N'Bu kategoride ürün var, önce ürünleri silin.', 1;
    DELETE FROM Kategoriler WHERE KategoriID = @KategoriID;
END
GO

CREATE OR ALTER PROCEDURE sp_UrunEkle
    @UrunAdi NVARCHAR(100), @KategoriID INT, @Fiyat DECIMAL(10,2), @Stok INT AS
BEGIN SET NOCOUNT ON;
    INSERT INTO Urunler (UrunAdi, KategoriID, Fiyat, Stok)
    VALUES (@UrunAdi, @KategoriID, @Fiyat, @Stok);
END
GO
CREATE OR ALTER PROCEDURE sp_UrunListele AS
BEGIN SET NOCOUNT ON;
    SELECT * FROM vw_UrunListesi ORDER BY UrunAdi;
END
GO
CREATE OR ALTER PROCEDURE sp_UrunGuncelle
    @UrunID INT, @UrunAdi NVARCHAR(100), @KategoriID INT, @Fiyat DECIMAL(10,2), @Stok INT AS
BEGIN SET NOCOUNT ON;
    UPDATE Urunler
    SET UrunAdi = @UrunAdi, KategoriID = @KategoriID, Fiyat = @Fiyat, Stok = @Stok
    WHERE UrunID = @UrunID;
END
GO
CREATE OR ALTER PROCEDURE sp_UrunSil @UrunID INT AS
BEGIN SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM Satislar WHERE UrunID = @UrunID)
        THROW 50003, N'Bu ürünün satışı var, silinemez.', 1;
    DELETE FROM Urunler WHERE UrunID = @UrunID;
END
GO

CREATE OR ALTER PROCEDURE sp_MusteriEkle
    @Ad NVARCHAR(50), @Soyad NVARCHAR(50), @Telefon NVARCHAR(20), @Sehir NVARCHAR(50) AS
BEGIN SET NOCOUNT ON;
    INSERT INTO Musteriler (Ad, Soyad, Telefon, Sehir) VALUES (@Ad, @Soyad, @Telefon, @Sehir);
END
GO
CREATE OR ALTER PROCEDURE sp_MusteriListele AS
BEGIN SET NOCOUNT ON;
    SELECT * FROM vw_MusteriListesi ORDER BY Ad, Soyad;
END
GO
CREATE OR ALTER PROCEDURE sp_MusteriGuncelle
    @MusteriID INT, @Ad NVARCHAR(50), @Soyad NVARCHAR(50), @Telefon NVARCHAR(20), @Sehir NVARCHAR(50) AS
BEGIN SET NOCOUNT ON;
    UPDATE Musteriler SET Ad = @Ad, Soyad = @Soyad, Telefon = @Telefon, Sehir = @Sehir
    WHERE MusteriID = @MusteriID;
END
GO
CREATE OR ALTER PROCEDURE sp_MusteriSil @MusteriID INT AS
BEGIN SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM Satislar WHERE MusteriID = @MusteriID)
        THROW 50004, N'Bu müşterinin satışı var, silinemez.', 1;
    DELETE FROM Musteriler WHERE MusteriID = @MusteriID;
END
GO

CREATE OR ALTER PROCEDURE sp_SatisEkle @MusteriID INT, @UrunID INT, @Adet INT AS
BEGIN SET NOCOUNT ON;
    DECLARE @Fiyat DECIMAL(10,2) = (SELECT Fiyat FROM Urunler WHERE UrunID = @UrunID);
    INSERT INTO Satislar (MusteriID, UrunID, Adet, BirimFiyat)
    VALUES (@MusteriID, @UrunID, @Adet, @Fiyat);
END
GO
CREATE OR ALTER PROCEDURE sp_SatisListele AS
BEGIN SET NOCOUNT ON;
    SELECT * FROM vw_SatisListesi ORDER BY SatisTarihi DESC;
END
GO
CREATE OR ALTER PROCEDURE sp_SatisGuncelle @SatisID INT, @MusteriID INT, @UrunID INT, @Adet INT AS
BEGIN SET NOCOUNT ON;
    DECLARE @Fiyat DECIMAL(10,2) = (SELECT Fiyat FROM Urunler WHERE UrunID = @UrunID);
    UPDATE Satislar
    SET MusteriID = @MusteriID, UrunID = @UrunID, Adet = @Adet, BirimFiyat = @Fiyat
    WHERE SatisID = @SatisID;
END
GO
CREATE OR ALTER PROCEDURE sp_SatisSil @SatisID INT AS
BEGIN SET NOCOUNT ON;
    DELETE FROM Satislar WHERE SatisID = @SatisID;
END
GO

CREATE OR ALTER PROCEDURE sp_RaporEnPahaliUrun AS
BEGIN SET NOCOUNT ON; SELECT * FROM vw_EnPahaliUrun; END
GO
CREATE OR ALTER PROCEDURE sp_RaporEnCokUrunAlanMusteri AS
BEGIN SET NOCOUNT ON; SELECT * FROM vw_EnCokUrunAlanMusteri; END
GO
CREATE OR ALTER PROCEDURE sp_RaporEnCokSatanUrun AS
BEGIN SET NOCOUNT ON; SELECT * FROM vw_EnCokSatanUrun; END
GO
CREATE OR ALTER PROCEDURE sp_RaporKategoriSatisOzeti AS
BEGIN SET NOCOUNT ON; SELECT * FROM vw_KategoriSatisOzeti ORDER BY Ciro DESC; END
GO

EXEC sp_KategoriEkle N'İçecek';
EXEC sp_KategoriEkle N'Atıştırmalık';
EXEC sp_KategoriEkle N'Temizlik';
EXEC sp_KategoriEkle N'Süt Ürünleri';

EXEC sp_UrunEkle N'Kola 1L',          1, 45.00, 100;
EXEC sp_UrunEkle N'Maden Suyu',       1, 12.50, 200;
EXEC sp_UrunEkle N'Cips',             2, 35.00,  80;
EXEC sp_UrunEkle N'Çikolata',         2, 25.00, 150;
EXEC sp_UrunEkle N'Çamaşır Deterjanı',3, 320.00, 30;
EXEC sp_UrunEkle N'Bulaşık Deterjanı',3, 95.00,  40;
EXEC sp_UrunEkle N'Süt 1L',           4, 38.00,  60;
EXEC sp_UrunEkle N'Beyaz Peynir',     4, 180.00, 25;

EXEC sp_MusteriEkle N'Ahmet', N'Yılmaz', N'05551112233', N'İstanbul';
EXEC sp_MusteriEkle N'Ayşe',  N'Kaya',   N'05552223344', N'Ankara';
EXEC sp_MusteriEkle N'Mehmet',N'Demir',  N'05553334455', N'İzmir';

EXEC sp_SatisEkle 1, 1, 3;
EXEC sp_SatisEkle 1, 3, 2;
EXEC sp_SatisEkle 2, 5, 1;
EXEC sp_SatisEkle 2, 4, 6;
EXEC sp_SatisEkle 3, 7, 2;
EXEC sp_SatisEkle 3, 8, 1;
GO
