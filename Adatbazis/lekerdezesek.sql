-- Példa lekérdezések (SQLite-on és MySQL-en is futnak)

-- 1. Elérhető eszközök száma kategóriánként
SELECT Kategoria, COUNT(*) AS Darab
FROM devices
WHERE Allapot = 'Elérhető'
GROUP BY Kategoria
ORDER BY Darab DESC;

-- 2. Aktív kölcsönzések a felhasználó nevével
SELECT d.Megnevezes, u.Nev, r.KezdoDatum
FROM rentals r
JOIN devices d ON d.Id = r.DeviceId
JOIN users u ON u.Id = r.UserId
WHERE r.VegDatum IS NULL
ORDER BY r.KezdoDatum;

-- 3. A legtöbbször kölcsönzött 5 eszköz
SELECT d.Megnevezes, COUNT(r.Id) AS Kolcsonzesek
FROM devices d
LEFT JOIN rentals r ON r.DeviceId = d.Id
GROUP BY d.Id, d.Megnevezes
ORDER BY Kolcsonzesek DESC
LIMIT 5;

-- 4. Egy felhasználó kölcsönzési előzménye
SELECT d.Megnevezes, r.KezdoDatum, r.VegDatum
FROM rentals r
JOIN devices d ON d.Id = r.DeviceId
JOIN users u ON u.Id = r.UserId
WHERE u.Email = 'dolgozo@techrent.hu'
ORDER BY r.KezdoDatum DESC;

-- 5. Ellenőrzés: "Kölcsönözve" állapotú eszköz aktív kölcsönzés nélkül (üres eredmény = rendben)
SELECT d.Id, d.Megnevezes
FROM devices d
WHERE d.Allapot = 'Kölcsönözve'
  AND NOT EXISTS (SELECT 1 FROM rentals r WHERE r.DeviceId = d.Id AND r.VegDatum IS NULL);

-- 6. Ki mennyivel tartozik? (ki nem fizetett kölcsönzések összege felhasználónként)
SELECT u.Nev, COUNT(*) AS Darab, SUM(r.Osszeg) AS Fizetendo
FROM rentals r
JOIN users u ON u.Id = r.UserId
WHERE r.Fizetve = 0
GROUP BY u.Id, u.Nev
ORDER BY Fizetendo DESC;

-- 7. Lejárt határidejű, még vissza nem hozott eszközök
SELECT d.Megnevezes, u.Nev, r.KezdoDatum, r.Napok
FROM rentals r
JOIN devices d ON d.Id = r.DeviceId
JOIN users u ON u.Id = r.UserId
WHERE r.VegDatum IS NULL
  AND DATE_ADD(r.KezdoDatum, INTERVAL r.Napok DAY) < UTC_TIMESTAMP();
