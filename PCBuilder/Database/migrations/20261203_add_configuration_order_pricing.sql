-- Run once on databases created before configuration order pricing was added.
ALTER TABLE `Uzsakyta_komplektacija`
    ADD COLUMN `Kaina_vnt` double DEFAULT NULL,
    ADD COLUMN `Akcija_procentais` double DEFAULT NULL;
