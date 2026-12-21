-- Teszt fiókok: admin@techrent.hu / Admin123!  és  dolgozo@techrent.hu / Dolgozo123!

SET NAMES utf8mb4;
SET time_zone = "+00:00";
START TRANSACTION;

CREATE DATABASE IF NOT EXISTS `techrent` DEFAULT CHARACTER SET utf8mb4 COLLATE utf8mb4_hungarian_ci;
USE `techrent`;

DROP TABLE IF EXISTS `naplo`;
DROP TABLE IF EXISTS `reservations`;
DROP TABLE IF EXISTS `rentals`;
DROP TABLE IF EXISTS `payment_methods`;
DROP TABLE IF EXISTS `devices`;
DROP TABLE IF EXISTS `users`;

CREATE TABLE `devices` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `Megnevezes` varchar(100) NOT NULL,
  `Kategoria` varchar(50) NOT NULL,
  `NapiDij` int NOT NULL,
  `Allapot` enum('Elérhető','Kölcsönözve','Szervizben') NOT NULL DEFAULT 'Elérhető',
  PRIMARY KEY (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_hungarian_ci;

CREATE TABLE `users` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `Nev` varchar(100) NOT NULL,
  `Email` varchar(100) NOT NULL,
  `JelszoHash` varchar(255) NOT NULL,
  `Jogosultsag` enum('Admin','Dolgozo') NOT NULL DEFAULT 'Dolgozo',
  `JelszoTokenHash` varchar(64) NULL,   -- elfelejtett jelszó: a token SHA-256 hash-e
  `JelszoTokenLejar` datetime NULL,
  `UtolsoAktivitas` datetime NULL,      -- utolsó használat; kijelentkezéskor NULL
  PRIMARY KEY (`Id`),
  UNIQUE KEY `IX_users_Email` (`Email`),
  KEY `IX_users_JelszoTokenHash` (`JelszoTokenHash`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_hungarian_ci;

-- VegDatum NULL = a kölcsönzés még aktív
CREATE TABLE `rentals` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `DeviceId` int NOT NULL,
  `UserId` int NOT NULL,
  `KezdoDatum` datetime NOT NULL,
  `VegDatum` datetime NULL,
  `Napok` int NOT NULL,
  `Osszeg` int NOT NULL,
  `FizetesiMod` varchar(20) NOT NULL,
  `FizetesiAdat` varchar(60) NOT NULL,
  `Fizetve` tinyint(1) NOT NULL,                -- az alapdíj ki van-e fizetve
  `KesedelmiDij` int NOT NULL DEFAULT 0,        -- visszahozáskor: napi díj x megkezdett késési nap x 150%
  `KesedelmiFizetve` tinyint(1) NOT NULL DEFAULT 0,
  `EmlekeztetoKuldve` tinyint(1) NOT NULL DEFAULT 0,
  `OnlineFizetesId` varchar(255) NULL,          -- az utoljára elszámolt Stripe fizetés azonosítója
  PRIMARY KEY (`Id`),
  KEY `IX_rentals_DeviceId` (`DeviceId`),
  KEY `IX_rentals_UserId` (`UserId`),
  CONSTRAINT `FK_rentals_devices_DeviceId` FOREIGN KEY (`DeviceId`) REFERENCES `devices` (`Id`) ON DELETE CASCADE,
  CONSTRAINT `FK_rentals_users_UserId` FOREIGN KEY (`UserId`) REFERENCES `users` (`Id`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_hungarian_ci;

-- előfoglalás: [KezdoDatum, VegDatum) időszak, a vég kizáró
CREATE TABLE `reservations` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `DeviceId` int NOT NULL,
  `UserId` int NOT NULL,
  `KezdoDatum` datetime NOT NULL,
  `VegDatum` datetime NOT NULL,
  `Letrehozva` datetime NOT NULL,
  PRIMARY KEY (`Id`),
  KEY `IX_reservations_DeviceId_VegDatum` (`DeviceId`, `VegDatum`),
  KEY `IX_reservations_UserId` (`UserId`),
  CONSTRAINT `FK_reservations_devices_DeviceId` FOREIGN KEY (`DeviceId`) REFERENCES `devices` (`Id`) ON DELETE CASCADE,
  CONSTRAINT `FK_reservations_users_UserId` FOREIGN KEY (`UserId`) REFERENCES `users` (`Id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_hungarian_ci;

-- napló: UserId-re nincs idegen kulcs, hogy a bejegyzés a felhasználó törlése után is megmaradjon
CREATE TABLE `naplo` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `Idopont` datetime NOT NULL,
  `UserId` int NULL,
  `Nev` varchar(100) NOT NULL,
  `Muvelet` varchar(40) NOT NULL,
  `Leiras` varchar(300) NOT NULL,
  PRIMARY KEY (`Id`),
  KEY `IX_naplo_Idopont` (`Idopont`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_hungarian_ci;

CREATE TABLE `payment_methods` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `UserId` int NOT NULL,
  `Birtokos` varchar(100) NOT NULL,
  `Marka` varchar(20) NOT NULL,
  `Utolso4` varchar(4) NOT NULL,
  `Lejarat` varchar(5) NOT NULL,
  PRIMARY KEY (`Id`),
  KEY `IX_payment_methods_UserId` (`UserId`),
  CONSTRAINT `FK_payment_methods_users_UserId` FOREIGN KEY (`UserId`) REFERENCES `users` (`Id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_hungarian_ci;

INSERT INTO `devices` (`Id`, `Megnevezes`, `Kategoria`, `NapiDij`, `Allapot`) VALUES
(1, 'MacBook Pro 14', 'Laptop', 5990, 'Elérhető'),
(2, 'Lenovo ThinkPad X1', 'Laptop', 3990, 'Kölcsönözve'),
(3, 'Dell Inspiron 15', 'Laptop', 2490, 'Elérhető'),
(4, 'HP Spectre x360', 'Laptop', 4790, 'Elérhető'),
(5, 'Apple iPhone 15', 'Telefon', 3990, 'Kölcsönözve'),
(6, 'Samsung Galaxy S24', 'Telefon', 3490, 'Elérhető'),
(7, 'iPad Air', 'Tablet', 2990, 'Elérhető'),
(8, 'Sony A7 III', 'Kamera', 9900, 'Elérhető'),
(9, 'Canon EOS R6', 'Kamera', 8900, 'Szervizben'),
(10, 'GoPro Hero 12', 'Kamera', 2990, 'Elérhető'),
(11, 'Epson EB-2270 projektor', 'Projektor', 4990, 'Elérhető'),
(12, 'LG 55" 4K TV', 'TV', 6990, 'Kölcsönözve'),
(13, 'DJI Mavic 3', 'Drón', 12900, 'Kölcsönözve'),
(14, 'Garmin Forerunner 965', 'Okosóra', 1990, 'Elérhető'),
(15, 'Logitech MX Master 3S', 'Kiegészítő', 490, 'Elérhető'),
(16, 'AirPods Pro', 'Kiegészítő', 990, 'Szervizben');

INSERT INTO `users` (`Id`, `Nev`, `Email`, `JelszoHash`, `Jogosultsag`) VALUES
(1, 'Dolgozó Dóra', 'dolgozo@techrent.hu', 'AQAAAAIAAYagAAAAEPF0qMlFiZ6og935jtzyTD9uboZCGoFmaukDh4KBnqyl2xPQuE1jL+/JCp/B5Jdspg==', 'Dolgozo'),
(2, 'Rendszergazda', 'admin@techrent.hu', 'AQAAAAIAAYagAAAAEEePsZL8E9AIC2lUnJX7sftwKOIrlvQTShGKkXDkPGJdofUQNbZbdArJzipugS4brg==', 'Admin');

INSERT INTO `payment_methods` (`UserId`, `Birtokos`, `Marka`, `Utolso4`, `Lejarat`) VALUES
(1, 'Dolgozó Dóra', 'Visa', '4242', '12/29');

INSERT INTO `rentals` (`DeviceId`, `UserId`, `KezdoDatum`, `VegDatum`, `Napok`, `Osszeg`, `FizetesiMod`, `FizetesiAdat`, `Fizetve`) VALUES
(2, 1, UTC_TIMESTAMP() - INTERVAL 3 DAY, NULL, 7, 27930, 'Bankkártya', 'Visa •••• 4242', 1),
(5, 1, UTC_TIMESTAMP() - INTERVAL 1 DAY, NULL, 5, 19950, 'Átutalás', 'Átutalás', 0),
(12, 2, UTC_TIMESTAMP() - INTERVAL 5 DAY, NULL, 3, 20970, 'Készpénz', 'Készpénz', 0),
(13, 1, UTC_TIMESTAMP() - INTERVAL 2 DAY, NULL, 2, 25800, 'Készpénz', 'Készpénz', 0),
(1, 1, UTC_TIMESTAMP() - INTERVAL 20 DAY, UTC_TIMESTAMP() - INTERVAL 15 DAY, 5, 29950, 'Bankkártya', 'Visa •••• 4242', 1),
(8, 1, UTC_TIMESTAMP() - INTERVAL 12 DAY, UTC_TIMESTAMP() - INTERVAL 10 DAY, 2, 19800, 'Átutalás', 'Átutalás', 1),
(1, 2, UTC_TIMESTAMP() - INTERVAL 9 DAY, UTC_TIMESTAMP() - INTERVAL 8 DAY, 1, 5990, 'Készpénz', 'Készpénz', 1);

COMMIT;
