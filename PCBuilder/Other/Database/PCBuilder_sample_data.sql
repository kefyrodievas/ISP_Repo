-- Sample data for PCBuilder_db.sql.
-- Run against an empty database after creating the schema.
-- Re-running this file will fail on duplicate primary keys.
-- Account hashes, URLs, and all other records are synthetic demo data.
-- Sample account password: the account's first name followed by 123* (for example, Tomas123*).
-- These credentials are for local testing only.

SET NAMES utf8mb4;

INSERT INTO `Paskyra`
    (`Id`, `Slapyvardis`, `Vardas`, `Pavarde`, `El_Pastas`,
     `Slaptazodzio_hash_kodas`, `Role`, `Uzblokuota`,
     `Registracijos_data`, `Paskutinio_prisijungimo_data`)
VALUES
    (1, 'tomas', 'Tomas', 'Jankauskas', 'tomas.jankauskas@example.test', 'AQAAAAIAAYagAAAAENgo5IyjGpNMEfLUqivD/O+RD1WBZU7hHugMAbcT545wg+iQsMxM4nYLToQ8J0HeJQ==', 'Pirkėjas', 0, '2025-01-14 09:20:00', '2026-11-20 18:12:00'),
    (2, 'ruta', 'Rūta', 'Petrauskaitė', 'ruta.petrauskaite@example.test', 'AQAAAAIAAYagAAAAEPmPn7PVP9eAh+W7wGqSZkhgDBh3GKcyL3lo4vzQiHkAWPM/4Wr2aA91ctqtQZhiiQ==', 'Pirkėjas', 0, '2025-02-02 12:05:00', '2026-11-18 10:30:00'),
    (3, 'mantas', 'Mantas', 'Kazlauskas', 'mantas.kazlauskas@example.test', 'AQAAAAIAAYagAAAAEDV9Tc+cCsiSqtHRsXh5/6KEj2BDoRy87XEekExBZ5WF6pFU33raOWDYdAmfr1Ltxw==', 'Pardavėjas', 0, '2024-09-10 08:15:00', '2026-11-21 14:25:00'),
    (4, 'ieva', 'Ieva', 'Stankevičiūtė', 'ieva.stankeviciute@example.test', 'AQAAAAIAAYagAAAAEIGIYt4wxpTb8dlxSP6zee6cs4F09WQprWx16M6uFPIrtkY7cXtM4h2vM+W8WnO0HQ==', 'Pirkėjas', 0, '2025-04-22 16:40:00', '2026-11-18 10:30:00'),
    (5, 'lukas', 'Lukas', 'Vaitkus', 'lukas.vaitkus@example.test', 'AQAAAAIAAYagAAAAEE8cTkPxwysVgM3YSwqG2o5od23BXnRg9r7zrjfY7byuITUaCEH2Gu+SHTeWTy+eeA==', 'Pardavėjas', 0, '2024-12-03 11:10:00', '2026-11-19 20:05:00'),
    (6, 'agne', 'Agnė', 'Mikalauskienė', 'agne.mikalauskiene@example.test', 'AQAAAAIAAYagAAAAEB+7tpcsttydK4XQOospB0LU86lU2tyRIdRm5J+h5Q5cCGIlc/RpgXj/PQbx/ihl9g==', 'Pirkėjas', 0, '2025-06-17 13:35:00', '2026-11-22 08:45:00'),
    (7, 'darius', 'Darius', 'Rimkus', 'darius.rimkus@example.test', 'AQAAAAIAAYagAAAAELjsBOlIeqwgMjRt2P3wz3/m4AyMxnHyiDnacmhN0Pidm1SpVUb8lPwztqosVccv7w==', 'Administratorius', 0, '2024-03-01 07:55:00', '2026-11-23 09:10:00'),
    (8, 'monika', 'Monika', 'Balčiūnaitė', 'monika.balciunaite@example.test', 'AQAAAAIAAYagAAAAEDdPDy4jeD6YvWvVWx2Yr5EKHRo+vn2z5wYFkX7iA7PlLM+fNxqw75ofWwbDJz2OOw==', 'Pirkėjas', 0, '2025-08-29 17:20:00', NULL),
    (9, 'paulius', 'Paulius', 'Žukauskas', 'paulius.zukauskas@example.test', 'AQAAAAIAAYagAAAAECCFe1Jz8zbIvqqEuhfte/mbhZEV9DOxSLQ6Tk0Nhkju0arwo6vrCJ5ijsODmNnreg==', 'Pardavėjas', 0, '2024-07-12 10:00:00', '2026-11-17 15:40:00'),
    (10, 'emilija', 'Emilija', 'Laurinavičiūtė', 'emilija.laurinaviciute@example.test', 'AQAAAAIAAYagAAAAEGF1MPLTyNtnJzGglGxO95uc80njB41Vh2o8c9c+VwyYW6e7/moSvkOfabbiYAwVzw==', 'Pirkėjas', 0, '2026-01-05 14:50:00', '2026-11-15 12:00:00');

INSERT INTO `Adresas`
    (`Id`, `Salis`, `Miestas`, `Gatve`, `Namo_numeris`, `Buto_numeris`, `Pasto_kodas`)
VALUES
    (1, 'Lietuva', 'Vilnius', 'Gedimino prospektas', '12', '4', 'LT-01103'),
    (2, 'Lietuva', 'Kaunas', 'Laisvės alėja', '45', NULL, 'LT-44309'),
    (3, 'Lietuva', 'Klaipėda', 'H. Manto gatvė', '8', '21', 'LT-92130'),
    (4, 'Lietuva', 'Šiauliai', 'Tilžės gatvė', '101', '7', 'LT-77159'),
    (5, 'Lietuva', 'Panevėžys', 'Respublikos gatvė', '19', NULL, 'LT-35185'),
    (6, 'Lietuva', 'Alytus', 'Rotušės aikštė', '3', '2', 'LT-62141'),
    (7, 'Lietuva', 'Marijampolė', 'Vytauto gatvė', '27', NULL, 'LT-68295'),
    (8, 'Lietuva', 'Utena', 'Aušros gatvė', '14', '6', 'LT-28144'),
    (9, 'Lietuva', 'Telšiai', 'Respublikos gatvė', '6', '11', 'LT-87130'),
    (10, 'Lietuva', 'Druskininkai', 'M. K. Čiurlionio gatvė', '33', NULL, 'LT-66141');

INSERT INTO `Kompiuterio_dalis`
    (`Id`, `Pavadinimas`, `Aprasymas`, `Gamintojas`, `Modelis`,
     `Svoris`, `Plotis`, `Ilgis`, `Gylis`, `Sandelio_kiekis`,
     `Paskelbimo_data`, `Kategorija`, `Reitingas`, `FK_Paskyra`)
VALUES
    (1, '8 branduolių procesorius', 'Spartus procesorius žaidimams ir darbui.', 'AMD', 'Ryzen 7 9700X', 0.08, 4.0, 4.0, 0.5, 18, '2026-01-15 10:00:00', 'Procesorius', 4.8, 3),
    (2, 'Žaidimų procesorius', 'Didelė spartinančioji atmintis ir aukštas dažnis.', 'AMD', 'Ryzen 7 7800X3D', 0.09, 4.0, 4.0, 0.5, 7, '2026-02-03 11:30:00', 'Procesorius', 4.9, 3),
    (3, 'ATX pagrindinė plokštė', 'Plokštė su Wi-Fi ir PCIe 5.0 palaikymu.', 'ASUS', 'TUF Gaming B850-Plus WiFi', 1.65, 30.5, 24.4, 5.0, 12, '2026-02-12 09:15:00', 'Motininė plokštė', 4.6, 5),
    (4, 'DDR5 atminties rinkinys', 'Du 16 GB moduliai su žemu profiliu.', 'Kingston', 'Fury Beast 32GB DDR5-6000', 0.07, 13.3, 0.5, 3.4, 25, '2026-03-01 13:00:00', 'Operatyvioji atmintis', 4.7, 5),
    (5, 'Vaizdo plokštė 16 GB', 'Vaizdo plokštė didelės raiškos žaidimams.', 'MSI', 'GeForce RTX 5070 Ti Ventus', 1.35, 12.0, 30.0, 5.0, 5, '2026-03-16 15:20:00', 'Vaizdo plokštė', 4.5, 9),
    (6, 'Vaizdo plokštė 16 GB', 'Energiją taupantis modelis su trimis ventiliatoriais.', 'Sapphire', 'Radeon RX 9070 XT Pulse', 1.42, 13.0, 32.0, 5.5, 9, '2026-04-05 12:45:00', 'Vaizdo plokštė', 4.4, 9),
    (7, 'Modulinis maitinimo blokas', 'Auksinio efektyvumo 850 W maitinimo šaltinis.', 'be quiet!', 'Pure Power 12 M 850W', 1.75, 15.0, 16.0, 8.6, 14, '2026-04-18 08:30:00', 'Maitinimo blokas', 4.8, 3),
    (8, 'Procesoriaus aušintuvas', 'Dviejų bokštų aušintuvas su dviem ventiliatoriais.', 'DeepCool', 'AK620 Digital', 1.48, 13.8, 12.9, 16.2, 11, '2026-05-02 14:10:00', 'Procesoriaus aušintuvas', 4.6, 5),
    (9, 'Skysčio aušintuvas', '240 mm radiatoriaus uždaro ciklo aušinimas.', 'Arctic', 'Liquid Freezer III 240', 1.85, 27.7, 12.0, 3.8, 8, '2026-05-22 16:25:00', 'Procesoriaus aušintuvas', 4.3, 3),
    (10, 'Vaizdo plokštė 12 GB', 'Kompaktiška vaizdo plokštė mažesniems korpusams.', 'Gigabyte', 'GeForce RTX 5070 Eagle', 1.05, 11.0, 26.0, 4.5, 16, '2026-06-10 10:50:00', 'Vaizdo plokštė', 4.2, 9);

INSERT INTO `Komplektacija`
    (`Id`, `Pavadinimas`, `Aprasymas`, `Kaina`, `FK_Paskyra`)
VALUES
    (1, 'Subalansuotas žaidimų kompiuteris', 'Vidutinės klasės žaidimų sistema.', 1499.99, 1),
    (2, 'Kompaktiškas darbo kompiuteris', 'Mažai vietos užimanti darbo stotis.', 899.50, 2),
    (3, 'Aukštos klasės žaidimų sistema', 'Galinga sistema aukštos raiškos žaidimams.', 2899.00, 6),
    (4, 'Tylus kūrėjo kompiuteris', 'Komponentai parinkti tyliam darbui.', 1849.75, 8),
    (5, 'Pradinio lygio kompiuteris', 'Įperkama sistema kasdienėms užduotims.', 649.00, 1),
    (6, 'Vaizdo apdorojimo sistema', 'Komplektacija skirta grafikos darbams.', 2399.90, 2),
    (7, 'Atnaujinimo rinkinys', 'Procesoriaus, plokštės ir atminties atnaujinimas.', 799.99, 6),
    (8, 'Energiją taupantis kompiuteris', 'Efektyvūs komponentai kasdieniam naudojimui.', 1099.00, 8),
    (9, 'Mėlynas žaidimų kompiuteris', 'Ryškus dizainas ir našūs komponentai.', 1699.49, 1),
    (10, 'Kūrėjo darbo stotis', 'Komplektacija programavimui ir turinio kūrimui.', 1999.00, 2);

INSERT INTO `Standartas`
    (`Id`, `Pavadinimas`)
VALUES
    (1, 'USB 2.0'),
    (2, 'USB 3.2 Gen 1'),
    (3, 'USB 3.2 Gen 2'),
    (4, 'USB Type-C'),
    (5, 'PCI Express 4.0'),
    (6, 'PCI Express 5.0'),
    (7, 'SATA III'),
    (8, '3 kontaktų ventiliatoriaus jungtis'),
    (9, '4 kontaktų PWM jungtis'),
    (10, 'ARGB 5 V jungtis');

INSERT INTO `Jungties_tipas`
    (`Id`, `Pavadinimas`)
VALUES
    (1, 'USB Type-A vidinė jungtis'),
    (2, 'USB 3.0 priekinio skydelio jungtis'),
    (3, 'USB Type-C priekinio skydelio jungtis'),
    (4, 'PCIe x16 lizdas'),
    (5, 'PCIe x1 lizdas'),
    (6, 'SATA duomenų lizdas'),
    (7, '4 kontaktų CPU_FAN lizdas'),
    (8, '4 kontaktų SYS_FAN lizdas'),
    (9, '5 V ARGB apšvietimo lizdas'),
    (10, '8 kontaktų EPS maitinimo jungtis');

INSERT INTO `Fizine_jungtis`
    (`Id`, `Kiekis`, `FK_Kompiuterio_dalis`, `FK_Jungties_tipas`)
VALUES
    (1, 2, 3, 1),
    (2, 1, 3, 2),
    (3, 1, 3, 3),
    (4, 2, 3, 4),
    (5, 2, 3, 5),
    (6, 4, 3, 6),
    (7, 1, 3, 7),
    (8, 4, 3, 8),
    (9, 2, 3, 9),
    (10, 2, 3, 10);

INSERT INTO `Jungties_tipo_standartas`
    (`Id`, `FK_Jungties_tipas`, `FK_Standartas`)
VALUES
    (1, 1, 1),
    (2, 2, 2),
    (3, 3, 4),
    (4, 4, 6),
    (5, 5, 5),
    (6, 6, 7),
    (7, 7, 9),
    (8, 8, 9),
    (9, 9, 10),
    (10, 10, 6);

INSERT INTO `Kaina`
    (`Id`, `Kaina`, `Nustatymo_data`, `FK_Kompiuterio_dalis`)
VALUES
    (1, 389.99, '2026-10-01 09:00:00', 1),
    (2, 429.00, '2026-10-15 09:00:00', 1),
    (3, 359.50, '2026-11-01 09:00:00', 2),
    (4, 219.99, '2026-10-01 09:10:00', 3),
    (5, 104.90, '2026-10-01 09:20:00', 4),
    (6, 899.00, '2026-10-01 09:30:00', 5),
    (7, 829.99, '2026-11-01 09:30:00', 5),
    (8, 749.00, '2026-10-01 09:40:00', 6),
    (9, 139.99, '2026-10-01 09:50:00', 7),
    (10, 74.50, '2026-10-01 10:00:00', 8);

INSERT INTO `Akcija`
    (`Id`, `Pradzios_data`, `Pabaigos_data`, `Procentai`, `FK_Kompiuterio_dalis`)
VALUES
    (1, '2026-11-01 00:00:00', '2026-11-30 23:59:59', 10, 1),
    (2, '2026-11-05 00:00:00', '2026-11-15 23:59:59', 15, 2),
    (3, '2026-11-10 00:00:00', '2026-12-10 23:59:59', 8, 3),
    (4, '2026-10-20 00:00:00', '2026-11-20 23:59:59', 12.5, 4),
    (5, '2026-11-20 00:00:00', '2026-12-20 23:59:59', 7, 5),
    (6, '2026-10-01 00:00:00', '2026-10-31 23:59:59', 18, 6),
    (7, '2026-11-12 00:00:00', '2026-12-12 23:59:59', 5, 7),
    (8, '2026-11-01 00:00:00', '2026-11-21 23:59:59', 20, 8),
    (9, '2026-11-18 00:00:00', '2026-12-18 23:59:59', 11, 9),
    (10, '2026-11-22 00:00:00', '2026-12-22 23:59:59', 9.5, 10);

INSERT INTO `Atsiliepimas`
    (`Id`, `Paskelbimo_data`, `Keitimo_data`, `Tekstas`, `Ivertinimas`,
     `Atsiliepimo_busena`, `FK_Paskyra`, `FK_Kompiuterio_dalis`)
VALUES
    (1, '2026-08-01 10:00:00', NULL, 'Veikia greitai ir temperatūros išlieka žemos.', 5, 'Aktyvus', 1, 1),
    (2, '2026-08-04 12:15:00', '2026-08-05 09:30:00', 'Geras našumas, bet norėtųsi mažesnės kainos.', 4, 'Redaguotas', 2, 2),
    (3, '2026-08-09 15:40:00', NULL, 'Tvirta pagrindinė plokštė su daug jungčių.', 5, 'Aktyvus', 6, 3),
    (4, '2026-08-12 08:20:00', NULL, 'Atmintis lengvai įsijungė ir veikia stabiliai.', 5, 'Aktyvus', 8, 4),
    (5, '2026-08-17 17:05:00', NULL, 'Puikus vaizdas, korta gana didelė.', 4, 'Aktyvus', 10, 5),
    (6, '2026-08-22 11:45:00', NULL, 'Geras kainos ir spartos santykis.', 4, 'Aktyvus', 1, 6),
    (7, '2026-09-01 13:10:00', '2026-09-03 14:00:00', 'Tylus maitinimo šaltinis ir tvarkingi laidai.', 5, 'Redaguotas', 2, 7),
    (8, '2026-09-07 09:55:00', NULL, 'Aušintuvas telpa korpuse ir gerai atlieka darbą.', 4, 'Aktyvus', 6, 8),
    (9, '2026-09-15 16:30:00', NULL, 'Montavimas paprastas, tačiau instrukcija galėtų būti aiškesnė.', 3, 'Trintas_vartotojo', 8, 9),
    (10, '2026-09-23 18:25:00', NULL, 'Kompaktiškas ir pakankamai spartus modelis.', 4, 'Trintas_administratoriaus', 10, 10);

INSERT INTO `Blokavimas`
    (`Id`, `Pradzios_data`, `Pabaigos_data`, `Priezastis`, `FK_Paskyra`)
VALUES
    (1, '2026-01-10 09:00:00', '2026-01-17 09:00:00', 'Pakartotinai paskelbta reklama atsiliepime.', 4),
    (2, '2026-02-03 12:00:00', '2026-02-10 12:00:00', 'Laikinas paskyros sustabdymas dėl netinkamo turinio.', 2),
    (3, '2026-03-15 08:30:00', '2026-03-18 08:30:00', 'Per dažnai pateikti neteisingi skelbimai.', 8),
    (4, '2026-04-01 10:15:00', '2026-04-08 10:15:00', 'Paskyra laikinai sustabdyta po pirkėjo skundo.', 6),
    (5, '2026-05-06 14:00:00', '2026-05-13 14:00:00', 'Pakartotinis bendravimo taisyklių pažeidimas.', 1),
    (6, '2026-06-11 11:20:00', '2026-06-14 11:20:00', 'Neteisingai pateikta prekės informacija.', 3),
    (7, '2026-07-02 16:45:00', '2026-07-09 16:45:00', 'Paskyra sustabdyta patikrai.', 5),
    (8, '2026-08-19 09:35:00', '2026-08-26 09:35:00', 'Pasikartojantis netinkamas komentaras.', 7),
    (9, '2026-09-04 13:25:00', '2026-09-11 13:25:00', 'Laikinas apribojimas po taisyklių pažeidimo.', 9),
    (10, '2026-10-12 07:50:00', '2026-10-19 07:50:00', 'Pateikti klaidinantys skelbimo duomenys.', 10);

INSERT INTO `Nuotrauka`
    (`Id`, `URL`, `Pavadinimas`, `Eiles_numeris`, `FK_Kompiuterio_dalis`)
VALUES
    (1, 'https://example.test/images/ryzen-9700x-front.jpg', 'Procesoriaus priekis', 1, 1),
    (2, 'https://example.test/images/ryzen-7800x3d-box.jpg', 'Pakuotė', 1, 2),
    (3, 'https://example.test/images/asus-b850-board.jpg', 'Pagrindinė plokštė', 1, 3),
    (4, 'https://example.test/images/kingston-ddr5-kit.jpg', 'Atminties rinkinys', 1, 4),
    (5, 'https://example.test/images/msi-5070ti-front.jpg', 'Vaizdo plokštės priekis', 1, 5),
    (6, 'https://example.test/images/sapphire-9070xt-side.jpg', 'Vaizdo plokštės šonas', 1, 6),
    (7, 'https://example.test/images/bequiet-850w.jpg', 'Maitinimo blokas', 1, 7),
    (8, 'https://example.test/images/deepcool-ak620.jpg', 'Oro aušintuvas', 1, 8),
    (9, 'https://example.test/images/arctic-liquid-240.jpg', 'Skysčio aušintuvas', 1, 9),
    (10, 'https://example.test/images/gigabyte-5070-eagle.jpg', 'Kompaktiška vaizdo plokštė', 1, 10);

INSERT INTO `Uzsakymas`
    (`Id`, `Sukurimo_data`, `Apmokejimo_data`, `Pristatymo_data`, `Busena`,
     `Prekiu_suma`, `Nuolaida`, `Bankas`, `Siuntos_kodas`, `FK_Paskyra`, `FK_Adresas`)
VALUES
    (1, '2026-11-20 09:00:00', NULL, NULL, 'Krepšelis', 389.99, 0.00, NULL, NULL, 1, 1),
    (2, '2026-11-18 13:25:00', NULL, NULL, 'Nesumokėtas', 534.90, 25.00, NULL, NULL, 2, 2),
    (3, '2026-11-10 16:40:00', '2026-11-10 16:45:00', NULL, 'Sumokėtas', 1023.99, 50.00, 'SEB', 'DEMO-SHIP-0003', 4, 3),
    (4, '2026-11-08 11:15:00', '2026-11-08 11:18:00', NULL, 'Sumokėtas', 749.00, 74.90, 'Swedbank', NULL, 6, 4),
    (5, '2026-10-29 10:05:00', '2026-10-29 10:10:00', '2026-11-02 14:30:00', 'Pristatytas', 139.99, 0.00, 'Luminor', 'DEMO-SHIP-0005', 8, 5),
    (6, '2026-10-21 14:20:00', '2026-10-21 14:24:00', '2026-10-25 12:00:00', 'Pristatytas', 104.90, 10.49, 'Artea', 'DEMO-SHIP-0006', 10, 6),
    (7, '2026-10-15 08:45:00', '2026-10-15 08:50:00', NULL, 'Atšauktas', 899.00, 89.90, 'Citadele', NULL, 1, 7),
    (8, '2026-11-22 17:35:00', NULL, NULL, 'Krepšelis', 219.99, 0.00, NULL, NULL, 2, 8),
    (9, '2026-11-12 12:10:00', NULL, NULL, 'Nesumokėtas', 749.00, 37.45, NULL, NULL, 4, 9),
    (10, '2026-11-05 09:55:00', '2026-11-05 10:02:00', NULL, 'Sumokėtas', 139.99, 7.00, 'Urbo bankas', 'DEMO-SHIP-0010', 6, 10);

INSERT INTO `Uzsakyta_dalis`
    (`Id`, `Kiekis`, `FK_Uzsakymas`, `FK_Kompiuterio_dalis`)
VALUES
    (1, 1, 1, 1),
    (2, 1, 2, 2),
    (3, 1, 3, 3),
    (4, 2, 4, 4),
    (5, 1, 5, 5),
    (6, 1, 6, 6),
    (7, 1, 7, 7),
    (8, 1, 8, 8),
    (9, 2, 9, 9),
    (10, 1, 10, 10);

INSERT INTO `Uzsakyta_komplektacija`
    (`Id`, `Kiekis`, `FK_Uzsakymas`, `FK_Komplektacija`)
VALUES
    (1, 1, 1, 1),
    (2, 1, 2, 2),
    (3, 1, 3, 3),
    (4, 1, 4, 4),
    (5, 1, 5, 5),
    (6, 1, 6, 6),
    (7, 2, 7, 7),
    (8, 1, 8, 8),
    (9, 1, 9, 9),
    (10, 1, 10, 10);

INSERT INTO `Komplektacijos_dalis`
    (`Id`, `Kiekis`, `FK_Kompiuterio_dalis`, `FK_Komplektacija`)
VALUES
    (1, 1, 1, 1),
    (2, 1, 2, 2),
    (3, 1, 3, 3),
    (4, 2, 4, 4),
    (5, 1, 5, 5),
    (6, 1, 6, 6),
    (7, 1, 7, 7),
    (8, 1, 8, 8),
    (9, 1, 9, 9),
    (10, 1, 10, 10);

-- papildoma iš append.sql: penki tomo (Paskyra 1) užsakymai.
-- Prekiu_suma = užsakytų dalių (naujausia Kaina) + užsakytų komplektacijų kainų suma.
-- 11 Pristatytas:  d.1 429.00 + d.5 829.99 + d.4 104.90 + kompl.1 1499.99 = 2863.88
-- 12 Sumokėtas:    d.3 219.99 + d.1 429.00 + kompl.1 1499.99 = 2148.98
-- 13 Nesumokėtas:  d.4 104.90 + d.7 139.99 = 244.89
-- 14 Atšauktas:    d.5 829.99 + d.3 219.99 + d.1 429.00 = 1478.97
-- 15 Krepšelis:    d.8 74.50 + d.7 139.99 = 214.49 (adresas dar nenurodytas)

INSERT INTO `Uzsakymas`
    (`Id`, `Sukurimo_data`, `Apmokejimo_data`, `Pristatymo_data`, `Busena`,
     `Prekiu_suma`, `Nuolaida`, `Bankas`, `Siuntos_kodas`, `FK_Paskyra`, `FK_Adresas`)
VALUES
    (11, '2026-11-08 10:00:00', '2026-11-09 11:00:00', '2026-11-13 15:00:00', 'Pristatytas', 2863.88, 0.00, 'Swedbank', 'LT100001', 1, 1),
    (12, '2026-11-13 12:00:00', '2026-11-14 09:30:00', NULL, 'Sumokėtas', 2148.98, 0.00, 'SEB', 'LT100002', 1, 1),
    (13, '2026-11-18 14:00:00', NULL, NULL, 'Nesumokėtas', 244.89, 0.00, NULL, NULL, 1, 1),
    (14, '2026-11-20 16:00:00', NULL, NULL, 'Atšauktas', 1478.97, 0.00, NULL, NULL, 1, 1),
    (15, '2026-11-23 09:00:00', NULL, NULL, 'Krepšelis', 214.49, 0.00, NULL, NULL, 1, NULL);

INSERT INTO `Uzsakyta_dalis`
    (`Id`, `Kiekis`, `FK_Uzsakymas`, `FK_Kompiuterio_dalis`)
VALUES
    (11, 1, 11, 1),
    (12, 1, 11, 5),
    (13, 1, 11, 4),
    (14, 1, 12, 3),
    (15, 1, 12, 1),
    (16, 1, 13, 4),
    (17, 1, 13, 7),
    (18, 1, 14, 5),
    (19, 1, 14, 3),
    (20, 1, 14, 1),
    (21, 1, 15, 8),
    (22, 1, 15, 7);

INSERT INTO `Uzsakyta_komplektacija`
    (`Id`, `Kiekis`, `FK_Uzsakymas`, `FK_Komplektacija`)
VALUES
    (11, 1, 11, 1),
    (12, 1, 12, 1);

-- Every table in PCBuilder_db.sql now has at least 10 sample rows.
-- Uzsakymas, Uzsakyta_dalis and Uzsakyta_komplektacija additionally contain
-- tomas orders 11-15 (with parts 11-22 and configurations 11-12) from append.sql.
