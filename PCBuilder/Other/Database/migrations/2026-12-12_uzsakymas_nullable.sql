-- Align Uzsakymas with PCBuilder_db.sql: a new order is created as 'Nesumokėtas'
-- without a bank, payment/delivery date or address, so these columns must allow NULL.
-- Run this if creating an order fails with "Column 'Bankas' cannot be null"
-- (i.e. your local DB was created before the 2026-12-11 schema update).
-- Safe to run more than once.
ALTER TABLE `Uzsakymas`
    MODIFY `Apmokejimo_data` datetime NULL DEFAULT NULL,
    MODIFY `Pristatymo_data` datetime NULL DEFAULT NULL,
    MODIFY `Bankas` enum('SEB','Swedbank','Luminor','Artea','Citadele','Urbo bankas') NULL DEFAULT NULL,
    MODIFY `Siuntos_kodas` varchar(100) NULL DEFAULT NULL,
    MODIFY `FK_Adresas` int NULL DEFAULT NULL;
