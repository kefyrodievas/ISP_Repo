-- Paskyra no longer has an address (the address is entered only when ordering).
-- Run this ONLY if you ran 2026-12-09_paskyra_adresas.sql (i.e. Paskyra has the FK_Adresas column).
-- Check: SHOW COLUMNS FROM Paskyra LIKE 'FK_Adresas';
ALTER TABLE `Paskyra`
    DROP FOREIGN KEY `priskirtas`,
    DROP INDEX `priskirtas`,
    DROP COLUMN `FK_Adresas`;
