-- Pavyzdiniai Paieškos ir Administravimo posistemių duomenys. Skirta tuščioms lentelėms.
-- Dalių Id sutampa su Frontend/src/data/mockData.js, kad veiktų krepšelio ir atsiliepimų prototipai.

SET NAMES utf8mb4;
START TRANSACTION;

INSERT INTO `Paskyra` (`Id`, `Slapyvardis`, `Vardas`, `Pavarde`, `El_Pastas`, `Slaptazodzio_hash_kodas`, `Role`, `Uzblokuota`, `Registracijos_data`, `Paskutinio_prisijungimo_data`) VALUES
(1, 'komponentai_lt', 'Rasa', 'Petrauskienė', 'rasa@example.lt', 'SEED-NEPRISIJUNGIAMA', 'Pardavėjas', 0, NOW() - INTERVAL 14 MONTH, NOW() - INTERVAL 1 DAY),
(2, 'tomas_j', 'Tomas', 'Jonaitis', 'tomas@example.lt', 'SEED-NEPRISIJUNGIAMA', 'Pirkėjas', 0, NOW() - INTERVAL 10 MONTH, NOW() - INTERVAL 2 DAY),
(3, 'admin', 'Aistė', 'Kazlauskaitė', 'admin@example.lt', 'SEED-NEPRISIJUNGIAMA', 'Administratorius', 0, NOW() - INTERVAL 18 MONTH, NOW()),
(4, 'zygis', 'Žygimantas', 'Šimkus', 'zygimantas@example.lt', 'SEED-NEPRISIJUNGIAMA', 'Pirkėjas', 0, NOW() - INTERVAL 8 MONTH, NOW() - INTERVAL 5 DAY),
(5, 'ieva_k', 'Ieva', 'Kairytė', 'ieva@example.lt', 'SEED-NEPRISIJUNGIAMA', 'Pirkėjas', 1, NOW() - INTERVAL 7 MONTH, NULL);

INSERT INTO `Blokavimas` (`Pradzios_data`, `Pabaigos_data`, `Priezastis`, `FK_Paskyra`) VALUES
(NOW() - INTERVAL 3 DAY, NOW() + INTERVAL 30 DAY, 'Įžeidžiantys komentarai', 5);

INSERT INTO `Kompiuterio_dalis` (`Id`, `Pavadinimas`, `Aprasymas`, `Gamintojas`, `Modelis`, `Svoris`, `Plotis`, `Ilgis`, `Gylis`, `Sandelio_kiekis`, `Paskelbimo_data`, `Kategorija`, `Reitingas`, `FK_Paskyra`) VALUES
(1, 'AMD Ryzen 7 7800X3D', 'Žaidimams optimizuotas procesorius su 3D V-Cache technologija.', 'AMD', '7800X3D', 0.04, 40, 40, 5, 18, NOW() - INTERVAL 25 DAY, 'Procesorius', 0, 1),
(2, 'Intel Core i7-14700K', 'Galingas 20 branduolių procesorius darbui ir žaidimams.', 'Intel', 'i7-14700K', 0.05, 37.5, 37.5, 4.5, 22, NOW() - INTERVAL 7 MONTH, 'Procesorius', 0, 1),
(3, 'AMD Ryzen 5 7600', 'Subalansuotas procesorius vidutinio biudžeto kompiuteriams.', 'AMD', '7600', 0.04, 40, 40, 5, 31, NOW() - INTERVAL 8 MONTH, 'Procesorius', 0, 1),
(4, 'ASUS GeForce RTX 4070 Dual', 'Vaizdo plokštė 1440p žaidimams su ray tracing palaikymu.', 'ASUS', 'GeForce RTX 4070 Dual', 1.15, 128, 267, 50, 9, NOW() - INTERVAL 9 MONTH, 'Vaizdo plokštė', 0, 1),
(5, 'MSI GeForce RTX 4060 Ti Gaming X', 'Efektyvi vaizdo plokštė populiariausiems žaidimams.', 'MSI', 'GeForce RTX 4060 Ti Gaming X', 1.05, 125, 262, 50, 14, NOW() - INTERVAL 10 MONTH, 'Vaizdo plokštė', 0, 1),
(6, 'Gigabyte Radeon RX 7700 XT Gaming OC', 'AMD vaizdo plokštė su gera kainos ir našumo santykiu.', 'Gigabyte', 'Radeon RX 7700 XT Gaming OC', 1.2, 130, 280, 52, 11, NOW() - INTERVAL 7 MONTH, 'Vaizdo plokštė', 0, 1),
(7, 'Corsair Vengeance DDR5 32GB (2x16GB) 6000MHz', 'Sparti DDR5 atmintis naujos kartos platformoms.', 'Corsair', 'Vengeance DDR5 32GB 6000MHz', 0.07, 34, 133, 7, 26, NOW() - INTERVAL 6 MONTH, 'Operatyvioji atmintis', 0, 1),
(8, 'Kingston Fury Beast DDR5 16GB (2x8GB) 5600MHz', 'Patikima DDR5 atmintis kasdieniam naudojimui ir žaidimams.', 'Kingston', 'Fury Beast DDR5 16GB 5600MHz', 0.05, 34, 133, 7, 34, NOW() - INTERVAL 11 MONTH, 'Operatyvioji atmintis', 0, 1),
(9, 'Corsair Vengeance LPX DDR4 16GB (2x8GB) 3200MHz', 'Populiari DDR4 atmintis senesnėms platformoms.', 'Corsair', 'Vengeance LPX DDR4 16GB 3200MHz', 0.05, 34, 133, 7, 40, NOW() - INTERVAL 12 MONTH, 'Operatyvioji atmintis', 0, 1),
(10, 'ASUS ROG Strix B650-A Gaming WiFi', 'Motininė plokštė AM5 platformai su WiFi 6 ir PCIe 4.0.', 'ASUS', 'ROG Strix B650-A Gaming WiFi', 1.1, 244, 305, 40, 13, NOW() - INTERVAL 8 MONTH, 'Motininė plokštė', 0, 1),
(11, 'MSI PRO Z790-A WiFi', 'Patikima Intel platformos plokštė entuziastams.', 'MSI', 'PRO Z790-A WiFi', 1.15, 244, 305, 40, 10, NOW() - INTERVAL 9 MONTH, 'Motininė plokštė', 0, 1),
(12, 'Gigabyte B760M DS3H', 'Kompaktiška mATX plokštė biudžetiniams kompiuteriams.', 'Gigabyte', 'B760M DS3H', 0.85, 244, 244, 40, 19, NOW() - INTERVAL 10 MONTH, 'Motininė plokštė', 0, 1),
(13, 'Corsair RM850x 850W', 'Tylus, pilnai moduliarus maitinimo blokas su 80+ Gold sertifikatu.', 'Corsair', 'RM850x', 1.8, 150, 160, 86, 17, NOW() - INTERVAL 11 MONTH, 'Maitinimo blokas', 0, 1),
(14, 'be quiet! Pure Power 12 M 750W', 'Patikimas moduliarus maitinimo blokas.', 'be quiet!', 'Pure Power 12 M 750W', 1.7, 150, 160, 86, 21, NOW() - INTERVAL 10 MONTH, 'Maitinimo blokas', 0, 1),
(15, 'SeaSonic Focus GX-650 650W', 'Kompaktiškas maitinimo blokas kasdieniam naudojimui.', 'SeaSonic', 'Focus GX-650', 1.6, 150, 140, 86, 24, NOW() - INTERVAL 12 MONTH, 'Maitinimo blokas', 0, 1),
(19, 'Noctua NH-D15', 'Vienas geriausių oru aušinamų aušintuvų.', 'Noctua', 'NH-D15', 1.32, 150, 165, 161, 20, NOW() - INTERVAL 12 MONTH, 'Procesoriaus aušintuvas', 0, 1),
(20, 'Cooler Master Hyper 212 Black Edition', 'Biudžetinis aušintuvas su geru kainos ir kokybės santykiu.', 'Cooler Master', 'Hyper 212 Black Edition', 0.62, 120, 81, 159, 35, NOW() - INTERVAL 13 MONTH, 'Procesoriaus aušintuvas', 0, 1);

INSERT INTO `Kaina` (`Kaina`, `Nustatymo_data`, `FK_Kompiuterio_dalis`) VALUES
(549, NOW() - INTERVAL 25 DAY, 1),
(479, NOW() - INTERVAL 175 DAY, 2), (469, NOW() - INTERVAL 130 DAY, 2), (459, NOW() - INTERVAL 70 DAY, 2), (449, NOW() - INTERVAL 15 DAY, 2),
(229, NOW() - INTERVAL 170 DAY, 3), (219, NOW() - INTERVAL 100 DAY, 3), (209, NOW() - INTERVAL 40 DAY, 3),
(749, NOW() - INTERVAL 178 DAY, 4), (739, NOW() - INTERVAL 145 DAY, 4), (729, NOW() - INTERVAL 110 DAY, 4), (759, NOW() - INTERVAL 75 DAY, 4), (709, NOW() - INTERVAL 45 DAY, 4), (699, NOW() - INTERVAL 12 DAY, 4),
(589, NOW() - INTERVAL 172 DAY, 5), (569, NOW() - INTERVAL 120 DAY, 5), (559, NOW() - INTERVAL 60 DAY, 5), (549, NOW() - INTERVAL 20 DAY, 5),
(599, NOW() - INTERVAL 160 DAY, 6), (579, NOW() - INTERVAL 50 DAY, 6),
(149, NOW() - INTERVAL 165 DAY, 7), (145, NOW() - INTERVAL 110 DAY, 7), (139, NOW() - INTERVAL 18 DAY, 7),
(75, NOW() - INTERVAL 150 DAY, 8), (69, NOW() - INTERVAL 30 DAY, 8),
(55, NOW() - INTERVAL 155 DAY, 9), (52, NOW() - INTERVAL 80 DAY, 9), (49, NOW() - INTERVAL 22 DAY, 9),
(229, NOW() - INTERVAL 168 DAY, 10), (219, NOW() - INTERVAL 55 DAY, 10),
(269, NOW() - INTERVAL 140 DAY, 11), (259, NOW() - INTERVAL 35 DAY, 11),
(115, NOW() - INTERVAL 150 DAY, 12), (109, NOW() - INTERVAL 48 DAY, 12),
(145, NOW() - INTERVAL 162 DAY, 13), (139, NOW() - INTERVAL 52 DAY, 13),
(95, NOW() - INTERVAL 135 DAY, 14), (89, NOW() - INTERVAL 28 DAY, 14),
(79, NOW() - INTERVAL 158 DAY, 15), (75, NOW() - INTERVAL 33 DAY, 15),
(115, NOW() - INTERVAL 148 DAY, 19), (109, NOW() - INTERVAL 38 DAY, 19),
(32, NOW() - INTERVAL 90 DAY, 20);

INSERT INTO `Nuotrauka` (`URL`, `Pavadinimas`, `Eiles_numeris`, `FK_Kompiuterio_dalis`)
SELECT CONCAT('https://placehold.co/600x400?text=', REPLACE(REPLACE(`Modelis`, ' ', '+'), '&', '%26')), 'Pagrindinė nuotrauka', 1, `Id` FROM `Kompiuterio_dalis`;

INSERT INTO `Nuotrauka` (`URL`, `Pavadinimas`, `Eiles_numeris`, `FK_Kompiuterio_dalis`)
SELECT CONCAT('https://placehold.co/600x400/e8ecf2/202938?text=', REPLACE(`Gamintojas`, ' ', '+')), 'Vaizdas iš šono', 2, `Id` FROM `Kompiuterio_dalis` WHERE `Id` <= 12;

INSERT INTO `Nuotrauka` (`URL`, `Pavadinimas`, `Eiles_numeris`, `FK_Kompiuterio_dalis`)
SELECT 'https://placehold.co/600x400/202938/ffffff?text=Pakuote', 'Pakuotė', 3, `Id` FROM `Kompiuterio_dalis` WHERE `Id` <= 6;

INSERT INTO `Akcija` (`Pradzios_data`, `Pabaigos_data`, `Procentai`, `FK_Kompiuterio_dalis`) VALUES
(NOW() - INTERVAL 5 DAY, NOW() + INTERVAL 60 DAY, 15, 4),
(NOW() - INTERVAL 10 DAY, NOW() + INTERVAL 60 DAY, 10, 7),
(NOW() - INTERVAL 100 DAY, NOW() - INTERVAL 80 DAY, 12, 2);

INSERT INTO `Jungties_tipas` (`Id`, `Pavadinimas`) VALUES
(1, 'AM5'), (2, 'LGA1700'), (3, 'DDR5'), (4, 'PCIe 4.0 x16'), (5, 'ATX'), (6, 'DDR4');

INSERT INTO `Fizine_jungtis` (`Kiekis`, `FK_Kompiuterio_dalis`, `FK_Jungties_tipas`) VALUES
(1, 1, 1), (1, 2, 2), (1, 3, 1),
(1, 4, 4), (1, 5, 4), (1, 6, 4),
(2, 7, 3), (2, 8, 3), (2, 9, 6),
(1, 10, 1), (4, 10, 3), (1, 10, 4),
(1, 11, 2), (4, 11, 3), (1, 11, 4),
(1, 12, 2), (2, 12, 6), (1, 12, 4),
(1, 13, 5), (1, 14, 5), (1, 15, 5),
(1, 19, 1), (1, 19, 2), (1, 20, 1), (1, 20, 2);

INSERT INTO `Atsiliepimas` (`Paskelbimo_data`, `Keitimo_data`, `Tekstas`, `Ivertinimas`, `Atsiliepimo_busena`, `FK_Paskyra`, `FK_Kompiuterio_dalis`) VALUES
(NOW() - INTERVAL 20 DAY, NULL, 'Puikus procesorius žaidimams, temperatūros žemos.', 5, 'Aktyvus', 2, 1),
(NOW() - INTERVAL 14 DAY, NULL, 'Geras našumas, tačiau kaina kiek aukšta.', 4, 'Aktyvus', 4, 1),
(NOW() - INTERVAL 70 DAY, NOW() - INTERVAL 65 DAY, 'Greitas ir patikimas procesorius, rekomenduoju.', 5, 'Redaguotas', 4, 2),
(NOW() - INTERVAL 40 DAY, NULL, 'Vaizdo plokštė tyliai veikia, žaidimai atrodo puikiai.', 5, 'Aktyvus', 2, 4),
(NOW() - INTERVAL 8 DAY, NULL, 'Kaina per akciją labai gera.', 4, 'Aktyvus', 4, 4),
(NOW() - INTERVAL 6 DAY, NULL, 'Visiškas šlamštas, pardavėjas apgavikas!', 1, 'Aktyvus', 5, 4),
(NOW() - INTERVAL 60 DAY, NULL, 'Atmintis veikia stabiliai.', 5, 'Aktyvus', 2, 7),
(NOW() - INTERVAL 90 DAY, NULL, 'Netiko mano plokštei, nepatikrinau suderinamumo.', 2, 'Trintas_vartotojo', 4, 9),
(NOW() - INTERVAL 30 DAY, NULL, 'Geros galimybės ir patogus BIOS.', 5, 'Aktyvus', 4, 10),
(NOW() - INTERVAL 50 DAY, NULL, 'Reklaminė nuoroda į kitą parduotuvę.', 1, 'Trintas_administratoriaus', 5, 13);

UPDATE `Kompiuterio_dalis` d
JOIN (
  SELECT `FK_Kompiuterio_dalis` AS dalis, AVG(`Ivertinimas`) AS vidurkis
  FROM `Atsiliepimas`
  WHERE `Atsiliepimo_busena` IN ('Aktyvus', 'Redaguotas')
  GROUP BY `FK_Kompiuterio_dalis`
) a ON a.dalis = d.`Id`
SET d.`Reitingas` = a.vidurkis;

COMMIT;
