-- MySQL dump 10.13  Distrib 8.4.10, for Linux (x86_64)
--
-- Host: 127.0.0.1    Database: test
-- ------------------------------------------------------
-- Server version	8.4.10

/*!40101 SET @OLD_CHARACTER_SET_CLIENT=@@CHARACTER_SET_CLIENT */;
/*!40101 SET @OLD_CHARACTER_SET_RESULTS=@@CHARACTER_SET_RESULTS */;
/*!40101 SET @OLD_COLLATION_CONNECTION=@@COLLATION_CONNECTION */;
/*!50503 SET NAMES utf8mb4 */;
/*!40103 SET @OLD_TIME_ZONE=@@TIME_ZONE */;
/*!40103 SET TIME_ZONE='+00:00' */;
/*!40014 SET @OLD_UNIQUE_CHECKS=@@UNIQUE_CHECKS, UNIQUE_CHECKS=0 */;
/*!40014 SET @OLD_FOREIGN_KEY_CHECKS=@@FOREIGN_KEY_CHECKS, FOREIGN_KEY_CHECKS=0 */;
/*!40101 SET @OLD_SQL_MODE=@@SQL_MODE, SQL_MODE='NO_AUTO_VALUE_ON_ZERO' */;
/*!40111 SET @OLD_SQL_NOTES=@@SQL_NOTES, SQL_NOTES=0 */;

--
-- Table structure for table `Adresas`
--

DROP TABLE IF EXISTS `Adresas`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `Adresas` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `Salis` varchar(150) COLLATE utf16_lithuanian_ci NOT NULL,
  `Miestas` varchar(150) COLLATE utf16_lithuanian_ci NOT NULL,
  `Gatve` varchar(100) COLLATE utf16_lithuanian_ci NOT NULL,
  `Namo_numeris` varchar(10) COLLATE utf16_lithuanian_ci DEFAULT NULL,
  `Buto_numeris` varchar(10) COLLATE utf16_lithuanian_ci DEFAULT NULL,
  `Pasto_kodas` varchar(50) COLLATE utf16_lithuanian_ci NOT NULL,
  PRIMARY KEY (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf16 COLLATE=utf16_lithuanian_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `Adresas`
--

LOCK TABLES `Adresas` WRITE;
/*!40000 ALTER TABLE `Adresas` DISABLE KEYS */;
/*!40000 ALTER TABLE `Adresas` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `Akcija`
--

DROP TABLE IF EXISTS `Akcija`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `Akcija` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `Pradzios_data` datetime NOT NULL,
  `Pabaigos_data` datetime NOT NULL,
  `Procentai` double NOT NULL,
  `FK_Kompiuterio_dalis` int NOT NULL,
  PRIMARY KEY (`Id`),
  KEY `dalyvauja` (`FK_Kompiuterio_dalis`),
  CONSTRAINT `dalyvauja` FOREIGN KEY (`FK_Kompiuterio_dalis`) REFERENCES `Kompiuterio_dalis` (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf16 COLLATE=utf16_lithuanian_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `Akcija`
--

LOCK TABLES `Akcija` WRITE;
/*!40000 ALTER TABLE `Akcija` DISABLE KEYS */;
/*!40000 ALTER TABLE `Akcija` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `Atsiliepimas`
--

DROP TABLE IF EXISTS `Atsiliepimas`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `Atsiliepimas` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `Paskelbimo_data` datetime NOT NULL,
  `Keitimo_data` datetime DEFAULT NULL,
  `Tekstas` varchar(2000) COLLATE utf16_lithuanian_ci NOT NULL,
  `Ivertinimas` int NOT NULL,
  `Atsiliepimo_busena` enum('Aktyvus','Redaguotas','Trintas_vartotojo','Trintas_administratoriaus') COLLATE utf16_lithuanian_ci NOT NULL DEFAULT 'Aktyvus',
  `FK_Paskyra` int NOT NULL,
  `FK_Kompiuterio_dalis` int NOT NULL,
  PRIMARY KEY (`Id`),
  KEY `paraso` (`FK_Paskyra`),
  KEY `vertina` (`FK_Kompiuterio_dalis`),
  CONSTRAINT `paraso` FOREIGN KEY (`FK_Paskyra`) REFERENCES `Paskyra` (`Id`),
  CONSTRAINT `vertina` FOREIGN KEY (`FK_Kompiuterio_dalis`) REFERENCES `Kompiuterio_dalis` (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf16 COLLATE=utf16_lithuanian_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `Atsiliepimas`
--

LOCK TABLES `Atsiliepimas` WRITE;
/*!40000 ALTER TABLE `Atsiliepimas` DISABLE KEYS */;
/*!40000 ALTER TABLE `Atsiliepimas` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `Blokavimas`
--

DROP TABLE IF EXISTS `Blokavimas`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `Blokavimas` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `Pradzios_data` datetime NOT NULL,
  `Pabaigos_data` datetime NOT NULL,
  `Priezastis` varchar(200) COLLATE utf16_lithuanian_ci NOT NULL,
  `FK_Paskyra` int NOT NULL,
  PRIMARY KEY (`Id`),
  KEY `blokuoja` (`FK_Paskyra`),
  CONSTRAINT `blokuoja` FOREIGN KEY (`FK_Paskyra`) REFERENCES `Paskyra` (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf16 COLLATE=utf16_lithuanian_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `Blokavimas`
--

LOCK TABLES `Blokavimas` WRITE;
/*!40000 ALTER TABLE `Blokavimas` DISABLE KEYS */;
/*!40000 ALTER TABLE `Blokavimas` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `Fizine_jungtis`
--

DROP TABLE IF EXISTS `Fizine_jungtis`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `Fizine_jungtis` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `Kiekis` int NOT NULL,
  `FK_Kompiuterio_dalis` int NOT NULL,
  `FK_Jungties_tipas` int NOT NULL,
  PRIMARY KEY (`Id`),
  KEY `turi` (`FK_Kompiuterio_dalis`),
  KEY `yra_tipo` (`FK_Jungties_tipas`),
  CONSTRAINT `turi` FOREIGN KEY (`FK_Kompiuterio_dalis`) REFERENCES `Kompiuterio_dalis` (`Id`),
  CONSTRAINT `yra_tipo` FOREIGN KEY (`FK_Jungties_tipas`) REFERENCES `Jungties_tipas` (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf16 COLLATE=utf16_lithuanian_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `Fizine_jungtis`
--

LOCK TABLES `Fizine_jungtis` WRITE;
/*!40000 ALTER TABLE `Fizine_jungtis` DISABLE KEYS */;
/*!40000 ALTER TABLE `Fizine_jungtis` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `Jungties_tipas`
--

DROP TABLE IF EXISTS `Jungties_tipas`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `Jungties_tipas` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `Pavadinimas` varchar(500) COLLATE utf16_lithuanian_ci NOT NULL,
  `FK_Jungties_tipo_standartas` int DEFAULT NULL,
  PRIMARY KEY (`Id`),
  KEY `palaiko4` (`FK_Jungties_tipo_standartas`),
  CONSTRAINT `palaiko4` FOREIGN KEY (`FK_Jungties_tipo_standartas`) REFERENCES `Jungties_tipo_standartas` (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf16 COLLATE=utf16_lithuanian_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `Jungties_tipas`
--

LOCK TABLES `Jungties_tipas` WRITE;
/*!40000 ALTER TABLE `Jungties_tipas` DISABLE KEYS */;
/*!40000 ALTER TABLE `Jungties_tipas` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `Jungties_tipo_standartas`
--

DROP TABLE IF EXISTS `Jungties_tipo_standartas`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `Jungties_tipo_standartas` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `FK_Fizine_jungtis` int NOT NULL,
  `FK_Standartas` int NOT NULL,
  PRIMARY KEY (`Id`),
  KEY `palaiko` (`FK_Fizine_jungtis`),
  KEY `palaiko2` (`FK_Standartas`),
  CONSTRAINT `palaiko` FOREIGN KEY (`FK_Fizine_jungtis`) REFERENCES `Fizine_jungtis` (`Id`),
  CONSTRAINT `palaiko2` FOREIGN KEY (`FK_Standartas`) REFERENCES `Standartas` (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf16 COLLATE=utf16_lithuanian_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `Jungties_tipo_standartas`
--

LOCK TABLES `Jungties_tipo_standartas` WRITE;
/*!40000 ALTER TABLE `Jungties_tipo_standartas` DISABLE KEYS */;
/*!40000 ALTER TABLE `Jungties_tipo_standartas` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `Kaina`
--

DROP TABLE IF EXISTS `Kaina`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `Kaina` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `Kaina` double NOT NULL,
  `Nustatymo_data` datetime NOT NULL,
  `FK_Kompiuterio_dalis` int NOT NULL,
  PRIMARY KEY (`Id`),
  KEY `ikainoja` (`FK_Kompiuterio_dalis`),
  CONSTRAINT `ikainoja` FOREIGN KEY (`FK_Kompiuterio_dalis`) REFERENCES `Kompiuterio_dalis` (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf16 COLLATE=utf16_lithuanian_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `Kaina`
--

LOCK TABLES `Kaina` WRITE;
/*!40000 ALTER TABLE `Kaina` DISABLE KEYS */;
/*!40000 ALTER TABLE `Kaina` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `Kompiuterio_dalis`
--

DROP TABLE IF EXISTS `Kompiuterio_dalis`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `Kompiuterio_dalis` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `Pavadinimas` varchar(300) COLLATE utf16_lithuanian_ci NOT NULL,
  `Aprasymas` varchar(1000) COLLATE utf16_lithuanian_ci NOT NULL,
  `Gamintojas` varchar(500) COLLATE utf16_lithuanian_ci NOT NULL,
  `Modelis` varchar(500) COLLATE utf16_lithuanian_ci NOT NULL,
  `Svoris` double NOT NULL,
  `Plotis` double NOT NULL,
  `Ilgis` double NOT NULL,
  `Gylis` double NOT NULL,
  `Sandelio_kiekis` int NOT NULL,
  `Paskelbimo_data` datetime NOT NULL,
  `Kategorija` enum('Procesorius','Motininė plokštė','Operatyvioji atmintis','Vaizdo plokštė','Maitinimo blokas','Procesoriaus aušintuvas') COLLATE utf16_lithuanian_ci NOT NULL,
  `Reitingas` float NOT NULL DEFAULT '0',
  `FK_Paskyra` int NOT NULL,
  PRIMARY KEY (`Id`),
  KEY `parduoda` (`FK_Paskyra`),
  CONSTRAINT `parduoda` FOREIGN KEY (`FK_Paskyra`) REFERENCES `Paskyra` (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf16 COLLATE=utf16_lithuanian_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `Kompiuterio_dalis`
--

LOCK TABLES `Kompiuterio_dalis` WRITE;
/*!40000 ALTER TABLE `Kompiuterio_dalis` DISABLE KEYS */;
/*!40000 ALTER TABLE `Kompiuterio_dalis` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `Komplektacija`
--

DROP TABLE IF EXISTS `Komplektacija`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `Komplektacija` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `Pavadinimas` varchar(200) COLLATE utf16_lithuanian_ci NOT NULL,
  `Aprasymas` varchar(500) COLLATE utf16_lithuanian_ci NOT NULL,
  `Kaina` double NOT NULL,
  `FK_Paskyra` int NOT NULL,
  PRIMARY KEY (`Id`),
  KEY `sukuria` (`FK_Paskyra`),
  CONSTRAINT `sukuria` FOREIGN KEY (`FK_Paskyra`) REFERENCES `Paskyra` (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf16 COLLATE=utf16_lithuanian_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `Komplektacija`
--

LOCK TABLES `Komplektacija` WRITE;
/*!40000 ALTER TABLE `Komplektacija` DISABLE KEYS */;
/*!40000 ALTER TABLE `Komplektacija` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `Komplektacijos_dalis`
--

DROP TABLE IF EXISTS `Komplektacijos_dalis`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `Komplektacijos_dalis` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `Kiekis` int NOT NULL,
  `FK_Kompiuterio_dalis` int NOT NULL,
  `FK_Komplektacija` int NOT NULL,
  PRIMARY KEY (`Id`),
  KEY `sudaryta_is` (`FK_Komplektacija`),
  KEY `nurodo3` (`FK_Kompiuterio_dalis`),
  CONSTRAINT `nurodo3` FOREIGN KEY (`FK_Kompiuterio_dalis`) REFERENCES `Kompiuterio_dalis` (`Id`),
  CONSTRAINT `sudaryta_is` FOREIGN KEY (`FK_Komplektacija`) REFERENCES `Komplektacija` (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf16 COLLATE=utf16_lithuanian_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `Komplektacijos_dalis`
--

LOCK TABLES `Komplektacijos_dalis` WRITE;
/*!40000 ALTER TABLE `Komplektacijos_dalis` DISABLE KEYS */;
/*!40000 ALTER TABLE `Komplektacijos_dalis` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `Nuotrauka`
--

DROP TABLE IF EXISTS `Nuotrauka`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `Nuotrauka` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `URL` varchar(500) COLLATE utf16_lithuanian_ci NOT NULL,
  `Pavadinimas` varchar(150) COLLATE utf16_lithuanian_ci NOT NULL,
  `Eiles_numeris` int NOT NULL,
  `FK_Kompiuterio_dalis` int NOT NULL,
  PRIMARY KEY (`Id`),
  KEY `vaizduoja` (`FK_Kompiuterio_dalis`),
  CONSTRAINT `vaizduoja` FOREIGN KEY (`FK_Kompiuterio_dalis`) REFERENCES `Kompiuterio_dalis` (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf16 COLLATE=utf16_lithuanian_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `Nuotrauka`
--

LOCK TABLES `Nuotrauka` WRITE;
/*!40000 ALTER TABLE `Nuotrauka` DISABLE KEYS */;
/*!40000 ALTER TABLE `Nuotrauka` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `Paskyra`
--

DROP TABLE IF EXISTS `Paskyra`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `Paskyra` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `Slapyvardis` varchar(200) COLLATE utf16_lithuanian_ci NOT NULL,
  `Vardas` varchar(150) COLLATE utf16_lithuanian_ci NOT NULL,
  `Pavarde` varchar(150) COLLATE utf16_lithuanian_ci NOT NULL,
  `El_Pastas` varchar(300) COLLATE utf16_lithuanian_ci NOT NULL,
  `Slaptazodzio_hash_kodas` varchar(500) COLLATE utf16_lithuanian_ci NOT NULL,
  `Role` enum('Pirkėjas','Pardavėjas','Administratorius') COLLATE utf16_lithuanian_ci NOT NULL,
  `Uzblokuota` tinyint(1) NOT NULL DEFAULT '0',
  `Registracijos_data` datetime NOT NULL,
  `Paskutinio_prisijungimo_data` datetime DEFAULT NULL,
  `FK_Adresas` int DEFAULT NULL,
  PRIMARY KEY (`Id`),
  KEY `priskirtas` (`FK_Adresas`),
  CONSTRAINT `priskirtas` FOREIGN KEY (`FK_Adresas`) REFERENCES `Adresas` (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf16 COLLATE=utf16_lithuanian_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `Paskyra`
--

LOCK TABLES `Paskyra` WRITE;
/*!40000 ALTER TABLE `Paskyra` DISABLE KEYS */;
/*!40000 ALTER TABLE `Paskyra` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `Standartas`
--

DROP TABLE IF EXISTS `Standartas`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `Standartas` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `Pavadinimas` varchar(200) COLLATE utf16_lithuanian_ci NOT NULL,
  `FK_Jungties_tipo_standartas` int DEFAULT NULL,
  PRIMARY KEY (`Id`),
  KEY `palaiko3` (`FK_Jungties_tipo_standartas`),
  CONSTRAINT `palaiko3` FOREIGN KEY (`FK_Jungties_tipo_standartas`) REFERENCES `Jungties_tipo_standartas` (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf16 COLLATE=utf16_lithuanian_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `Standartas`
--

LOCK TABLES `Standartas` WRITE;
/*!40000 ALTER TABLE `Standartas` DISABLE KEYS */;
/*!40000 ALTER TABLE `Standartas` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `Uzsakymas`
--

DROP TABLE IF EXISTS `Uzsakymas`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `Uzsakymas` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `Sukurimo_data` datetime NOT NULL,
  `Apmokejimo_data` datetime DEFAULT NULL,
  `Pristatymo_data` datetime DEFAULT NULL,
  `Busena` enum('Krepšelis','Nesumokėtas','Sumokėtas','Pristatytas','Atšauktas') COLLATE utf16_lithuanian_ci NOT NULL,
  `Prekiu_suma` double NOT NULL,
  `Nuolaida` double NOT NULL,
  `Bankas` enum('SEB','Swedbank','Luminor','Artea','Citadele','Urbo bankas') COLLATE utf16_lithuanian_ci DEFAULT NULL,
  `Siuntos_kodas` varchar(100) COLLATE utf16_lithuanian_ci DEFAULT NULL,
  `FK_Paskyra` int NOT NULL,
  `FK_Adresas` int DEFAULT NULL,
  PRIMARY KEY (`Id`),
  KEY `pateikia` (`FK_Paskyra`),
  KEY `pristatomas` (`FK_Adresas`),
  CONSTRAINT `pateikia` FOREIGN KEY (`FK_Paskyra`) REFERENCES `Paskyra` (`Id`),
  CONSTRAINT `pristatomas` FOREIGN KEY (`FK_Adresas`) REFERENCES `Adresas` (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf16 COLLATE=utf16_lithuanian_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `Uzsakymas`
--

LOCK TABLES `Uzsakymas` WRITE;
/*!40000 ALTER TABLE `Uzsakymas` DISABLE KEYS */;
/*!40000 ALTER TABLE `Uzsakymas` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `Uzsakyta_dalis`
--

DROP TABLE IF EXISTS `Uzsakyta_dalis`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `Uzsakyta_dalis` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `Kiekis` int NOT NULL,
  `FK_Uzsakymas` int NOT NULL,
  `FK_Kompiuterio_dalis` int NOT NULL,
  PRIMARY KEY (`Id`),
  KEY `nurodo` (`FK_Kompiuterio_dalis`),
  KEY `uzsako` (`FK_Uzsakymas`),
  CONSTRAINT `nurodo` FOREIGN KEY (`FK_Kompiuterio_dalis`) REFERENCES `Kompiuterio_dalis` (`Id`),
  CONSTRAINT `uzsako` FOREIGN KEY (`FK_Uzsakymas`) REFERENCES `Uzsakymas` (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf16 COLLATE=utf16_lithuanian_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `Uzsakyta_dalis`
--

LOCK TABLES `Uzsakyta_dalis` WRITE;
/*!40000 ALTER TABLE `Uzsakyta_dalis` DISABLE KEYS */;
/*!40000 ALTER TABLE `Uzsakyta_dalis` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `Uzsakyta_komplektacija`
--

DROP TABLE IF EXISTS `Uzsakyta_komplektacija`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `Uzsakyta_komplektacija` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `Kiekis` int NOT NULL,
  `FK_Uzsakymas` int NOT NULL,
  `FK_Komplektacija` int NOT NULL,
  PRIMARY KEY (`Id`),
  KEY `nurodo2` (`FK_Komplektacija`),
  KEY `uzsako2` (`FK_Uzsakymas`),
  CONSTRAINT `nurodo2` FOREIGN KEY (`FK_Komplektacija`) REFERENCES `Komplektacija` (`Id`),
  CONSTRAINT `uzsako2` FOREIGN KEY (`FK_Uzsakymas`) REFERENCES `Uzsakymas` (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf16 COLLATE=utf16_lithuanian_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `Uzsakyta_komplektacija`
--

LOCK TABLES `Uzsakyta_komplektacija` WRITE;
/*!40000 ALTER TABLE `Uzsakyta_komplektacija` DISABLE KEYS */;
/*!40000 ALTER TABLE `Uzsakyta_komplektacija` ENABLE KEYS */;
UNLOCK TABLES;
/*!40103 SET TIME_ZONE=@OLD_TIME_ZONE */;

/*!40101 SET SQL_MODE=@OLD_SQL_MODE */;
/*!40014 SET FOREIGN_KEY_CHECKS=@OLD_FOREIGN_KEY_CHECKS */;
/*!40014 SET UNIQUE_CHECKS=@OLD_UNIQUE_CHECKS */;
/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
/*!40101 SET CHARACTER_SET_RESULTS=@OLD_CHARACTER_SET_RESULTS */;
/*!40101 SET COLLATION_CONNECTION=@OLD_COLLATION_CONNECTION */;
/*!40111 SET SQL_NOTES=@OLD_SQL_NOTES */;

-- Dump completed on 2026-11-29 19:48:34
