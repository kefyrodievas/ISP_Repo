USE pcbuilder;

SET @paskyra_id = (
    SELECT Id
    FROM Paskyra
    WHERE Slapyvardis = 'tomas'
    LIMIT 1
);

SET @adresas_id = (
    SELECT Id
    FROM Adresas
    LIMIT 1
);

-- 1. Create five orders
INSERT INTO Uzsakymas
(Sukurimo_data, Apmokejimo_data, Pristatymo_data, Busena,
 Prekiu_suma, Nuolaida, Bankas, Siuntos_kodas, FK_Paskyra, FK_Adresas)
VALUES
(NOW() - INTERVAL 15 DAY, NOW() - INTERVAL 14 DAY, NOW() - INTERVAL 10 DAY,
 'Pristatytas', 1299.99, 10, 'Swedbank', 'LT100001', @paskyra_id, @adresas_id),

(NOW() - INTERVAL 10 DAY, NOW() - INTERVAL 9 DAY, NULL,
 'Sumokėtas', 899.99, 0, 'SEB', 'LT100002', @paskyra_id, @adresas_id),

(NOW() - INTERVAL 5 DAY, NULL, NULL,
 'Nesumokėtas', 549.99, 5, NULL, NULL, @paskyra_id, @adresas_id),

(NOW() - INTERVAL 3 DAY, NULL, NULL,
 'Atšauktas', 2199.99, 15, NULL, NULL, @paskyra_id, @adresas_id),

(NOW(), NULL, NULL,
 'Krepšelis', 349.99, 0, NULL, NULL, @paskyra_id, NULL);


-- 2. Add different computer parts to each order
INSERT INTO Uzsakyta_dalis
(Kiekis, FK_Uzsakymas, FK_Kompiuterio_dalis)

SELECT
    1 + MOD(k.Id, 2),
    u.Id,
    k.Id
FROM Uzsakymas u
JOIN Kompiuterio_dalis k
WHERE u.FK_Paskyra = @paskyra_id
AND u.Sukurimo_data >= NOW() - INTERVAL 16 DAY
AND (
    (u.Busena = 'Pristatytas' AND k.Kategorija IN ('Procesorius', 'Vaizdo plokštė', 'Operatyvioji atmintis'))
    OR
    (u.Busena = 'Sumokėtas' AND k.Kategorija IN ('Motininė plokštė', 'Procesorius'))
    OR
    (u.Busena = 'Nesumokėtas' AND k.Kategorija IN ('Operatyvioji atmintis', 'Maitinimo blokas'))
    OR
    (u.Busena = 'Atšauktas' AND k.Kategorija IN ('Vaizdo plokštė', 'Motininė plokštė', 'Procesorius'))
    OR
    (u.Busena = 'Krepšelis' AND k.Kategorija IN ('Procesoriaus aušintuvas', 'Maitinimo blokas'))
);


-- 3. Add existing PC configurations to selected orders
INSERT INTO Uzsakyta_komplektacija
(Kiekis, FK_Uzsakymas, FK_Komplektacija)

SELECT
    1,
    u.Id,
    k.Id
FROM Uzsakymas u
JOIN Komplektacija k ON k.FK_Paskyra = @paskyra_id
WHERE u.FK_Paskyra = @paskyra_id
AND u.Sukurimo_data >= NOW() - INTERVAL 16 DAY
AND u.Busena IN ('Pristatytas', 'Sumokėtas')
AND k.Id = (
    SELECT MIN(k2.Id)
    FROM Komplektacija k2
    WHERE k2.FK_Paskyra = @paskyra_id
);


-- 4. Check created orders and their contents
SELECT
    u.Id AS Uzsakymo_ID,
    u.Busena,
    u.Prekiu_suma,
    COUNT(DISTINCT ud.Id) AS Prekiu_kiekis,
    COUNT(DISTINCT uk.Id) AS Komplektaciju_kiekis
FROM Uzsakymas u
LEFT JOIN Uzsakyta_dalis ud ON ud.FK_Uzsakymas = u.Id
LEFT JOIN Uzsakyta_komplektacija uk ON uk.FK_Uzsakymas = u.Id
WHERE u.FK_Paskyra = @paskyra_id
AND u.Sukurimo_data >= NOW() - INTERVAL 16 DAY
GROUP BY u.Id, u.Busena, u.Prekiu_suma
ORDER BY u.Id DESC;