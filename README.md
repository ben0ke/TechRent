# TechRent – Vállalati IT eszközkölcsönző rendszer

A projekt a **Szoftverfejlesztő és -tesztelő (5 0613 12 03)** szakmai vizsgára készült.
A TechRent egy többrétegű belső vállalati rendszer: a dolgozók a weboldalon kölcsönöznek IT eszközöket
(laptop, telefon, kamera, projektor stb.), a rendszergazda a weben vagy az asztali alkalmazásban kezeli az eszközparkot.

## Technológiák

| Réteg | Technológia |
|---|---|
| Adatbázis | SQLite (EF Core), telepítés nélkül; MySQL változat a `Adatbazis/techrent.sql`-ben |
| Backend | ASP.NET Core Web API, .NET 10, cookie alapú bejelentkezés |
| Webes kliens | HTML, CSS, Vanilla JavaScript (Fetch API) – az API szolgálja ki |
| Asztali kliens | Windows Forms, .NET Framework 4.7.2, `HttpClient` + `System.Text.Json` |

## Mappaszerkezet

```
Adatbazis/
  techrent.sql          MySQL séma + kezdő adatok (dokumentáció, phpMyAdmin)
  lekerdezesek.sql      példa lekérdezések
Backend/
  TechRentSolution.slnx Visual Studio megoldás
  api-teszt.sh          automatikus API végponttesztek
  TechRent.API/         Web API (Controllers, Dtos, Models, Data)
  TechRent.WinForms/    asztali alkalmazás (rendszergazdáknak)
Frontend/TechRent.Web/  weboldal (index, login, register, admin)
```

## Indítás

Kell hozzá: **.NET 10 SDK**. Első alkalommal bízd meg a fejlesztői tanúsítványt:

```powershell
dotnet dev-certs https --trust
```

1. **API + weboldal**
   ```powershell
   cd Backend\TechRent.API
   dotnet run --launch-profile https
   ```
   - Weboldal: <https://localhost:7275/>
   - Swagger: <https://localhost:7275/swagger>
   - Első indításkor létrejön a `techrent.db` a kezdő adatokkal. Újrakezdéshez állítsd le az API-t és töröld a `techrent.db` fájlt.

2. **WinForms** (amíg az API fut)
   ```powershell
   dotnet run --project Backend\TechRent.WinForms
   ```
   Visual Studióban: nyisd meg a `Backend/TechRentSolution.slnx`-et, és állítsd be a *Multiple startup projects*-et (az API az **https** profillal induljon).

**Teszt fiókok** (csak fejlesztéshez, a kezdő adatok hozzák létre):

| E-mail | Jelszó | Jogosultság |
|---|---|---|
| admin@techrent.hu | Admin123! | Admin (web admin oldal + WinForms) |
| dolgozo@techrent.hu | Dolgozo123! | Dolgozó (kölcsönzés a weben) |

Regisztrációval mindig dolgozói fiók jön létre.

## Funkciók

- **Főoldal** (`index.html`): a projekt háttere, működése, technológiák, a csapat.
- **Katalógus** (`katalogus.html`): keresés, kategória- és állapotszűrő; kölcsönzés 1–30 napra, fizetési móddal (bankkártya, átutalás, készpénz).
- **Fiókom** (`fiok.html`): aktív és korábbi kölcsönzések határidővel, hátralévő idővel, fizetési móddal és fizetendő összeggel; mentett bankkártyák.
- **Sötét mód** minden oldalon és a WinForms-ban is; a lábléc a székhely és az ügyfélszolgálat adataival.
- **Belépés / regisztráció** (`login.html`, `register.html`).
- **Admin** (`admin.html`): eszköz felvétele, szerkesztése, törlése; kölcsönzések listája, visszavétel, befizetés rögzítése.
- **WinForms**: ugyanez asztali felületen, csak rendszergazdai fiókkal.

Üzleti szabályok:
- Csak *Elérhető* eszköz kölcsönözhető; kölcsönzéskor *Kölcsönözve*, visszahozáskor újra *Elérhető* lesz.
- *Kölcsönözve* állapotot kézzel nem lehet beállítani, és kikölcsönzött eszköz nem törölhető, nem módosítható az állapota.
- Két egyidejű kölcsönzésből csak az egyik sikerül.
- Az összeg = napi díj × napok száma. Bankkártyánál azonnal fizetett (szimulált, valódi terhelés nincs), átutalásnál és készpénznél a rendszergazda rögzíti a befizetést.
- Bankkártyából csak a márka és az utolsó 4 számjegy kerül mentésre; a teljes számot és a CVC-t a rendszer nem tárolja.

## API végpontok

| Metódus | Útvonal | Jogosultság |
|---|---|---|
| GET | `/api/devices?allapot=&kategoria=` | nyilvános |
| GET | `/api/devices/{id}` | nyilvános |
| POST / PUT / DELETE | `/api/devices`, `/api/devices/{id}` | Admin |
| POST | `/api/auth/register`, `/api/auth/login`, `/api/auth/logout` | nyilvános |
| GET | `/api/auth/me` | belépett |
| GET / POST | `/api/rentals` | belépett (dolgozó a sajátját látja) |
| PUT | `/api/rentals/{id}/visszahozas` | saját vagy Admin |
| PUT | `/api/rentals/{id}/fizetve` | Admin |
| GET / POST / DELETE | `/api/payment-methods`, `/api/payment-methods/{id}` | belépett (csak a sajátja) |

A JSON mezőnevek camelCase-ek (`id`, `megnevezes`, `kategoria`, `napiDij`, `allapot`); hiba esetén a válasz `{ "message": "..." }`.
Példa kérések: `Backend/TechRent.API/TechRent.API.http`.

## Tesztelés

Futó API mellett (Git Bash):

```bash
bash Backend/api-teszt.sh
```

71 végpontteszt és további tartalmi ellenőrzések: jogosultságok, validáció, kártyamentés, kölcsönzés fizetéssel, befizetés, törlés, kijelentkezés.

A teljes dokumentáció: `Dokumentacio/TechRent_dokumentacio.docx`.
