-- Links an account to its (optional) address, as in the class diagram
-- association Paskyra 1 -- 0..1 Adresas ("Priskirtas").
-- Run once on an existing database created from an older PCBuilder_db.sql.
-- New databases created from the current PCBuilder_db.sql already have it.

ALTER TABLE `Paskyra`
    ADD COLUMN `FK_Adresas` int DEFAULT NULL,
    ADD KEY `priskirtas` (`FK_Adresas`),
    ADD CONSTRAINT `priskirtas` FOREIGN KEY (`FK_Adresas`) REFERENCES `Adresas` (`Id`);
