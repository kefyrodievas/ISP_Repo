-- Bandomosios paskyros, po vieną kiekvienai rolei. Tik vietiniam naudojimui.
--   pirkejas@pcbuilder.lt / Pirkejas123 (Pirkėjas)
--   pardavejas@pcbuilder.lt / Pardavejas123 (Pardavėjas)
--   administratorius@pcbuilder.lt / Administratorius123 (Administratorius)
SET NAMES utf8mb4;

INSERT INTO `Paskyra` (`Slapyvardis`, `Vardas`, `Pavarde`, `El_Pastas`, `Slaptazodzio_hash_kodas`, `Role`, `Uzblokuota`, `Registracijos_data`)
SELECT 'pirkejas', 'Bandomasis', 'Pirkėjas', 'pirkejas@pcbuilder.lt', 'AQAAAAIAAYagAAAAELZXt0F5W7Va1DJU5hJK+zvf7bcffLqlPfj/NFXUv2Tnv2ZOM4pe9u2/HV9+LCasaQ==', 'Pirkėjas', 0, NOW()
WHERE NOT EXISTS (SELECT 1 FROM `Paskyra` WHERE `El_Pastas` = 'pirkejas@pcbuilder.lt');

INSERT INTO `Paskyra` (`Slapyvardis`, `Vardas`, `Pavarde`, `El_Pastas`, `Slaptazodzio_hash_kodas`, `Role`, `Uzblokuota`, `Registracijos_data`)
SELECT 'pardavejas', 'Bandomasis', 'Pardavėjas', 'pardavejas@pcbuilder.lt', 'AQAAAAIAAYagAAAAEA9bptOI2tlOP2lXGY9la+wh4xyGHVtsRAEklF3HOyCO8K4kuiFM8qd5v7pJosLIuw==', 'Pardavėjas', 0, NOW()
WHERE NOT EXISTS (SELECT 1 FROM `Paskyra` WHERE `El_Pastas` = 'pardavejas@pcbuilder.lt');

INSERT INTO `Paskyra` (`Slapyvardis`, `Vardas`, `Pavarde`, `El_Pastas`, `Slaptazodzio_hash_kodas`, `Role`, `Uzblokuota`, `Registracijos_data`)
SELECT 'administratorius', 'Bandomasis', 'Administratorius', 'administratorius@pcbuilder.lt', 'AQAAAAIAAYagAAAAEMl1cJEhjWeWVEkAQo9NbAAoiJlzxxmL94ORseoHxdkZWKfLmt0yPA9zOyGgwo2d0A==', 'Administratorius', 0, NOW()
WHERE NOT EXISTS (SELECT 1 FROM `Paskyra` WHERE `El_Pastas` = 'administratorius@pcbuilder.lt');
