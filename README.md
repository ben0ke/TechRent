# TechRent – Vállalati IT eszközkölcsönző rendszer

[![Build és teszt](https://github.com/ben0ke/TechRent/actions/workflows/ci.yml/badge.svg)](https://github.com/ben0ke/TechRent/actions/workflows/ci.yml)

A projekt a **Szoftverfejlesztő és -tesztelő (5 0613 12 03)** szakmai vizsgára készült a DUE Bánki Donát Technikumban.
A TechRent egy többrétegű belső vállalati rendszer: a dolgozók a weboldalon kölcsönöznek IT eszközöket
(laptop, telefon, kamera, projektor stb.), a rendszergazda a weben vagy az asztali alkalmazásban kezeli az eszközparkot.

**Készítették:** Radványi Bence (adatbázis, backend), Székely Zsombor (WinForms, tesztelés), Nagy Zoltán (webes felület).

![Eszközkatalógus](Dokumentacio/kepek/katalogus.png)

## Képernyőképek

| Kölcsönzés fizetési móddal | Előfoglalás későbbi időszakra |
|---|---|
| ![Kölcsönzés](Dokumentacio/kepek/kolcsonzes.png) | ![Előfoglalás](Dokumentacio/kepek/elofoglalas.png) |
| **Fiókom (sötét mód): határidők, késedelmi díj** | **Admin: kölcsönzések és késedelmi díjak** |
| ![Fiókom](Dokumentacio/kepek/fiok.png) | ![Admin](Dokumentacio/kepek/admin.png) |
| **Admin: napló** | **Belépés, elfelejtett jelszó** |
| ![Napló](Dokumentacio/kepek/naplo.png) | ![Belépés](Dokumentacio/kepek/belepes.png) |

## Így indítsd el

Kell hozzá: [.NET 10 SDK](https://dotnet.microsoft.com/download) (a WinForms apphoz Windows).

```
cd Backend/TechRent.API
dotnet run --launch-profile https
```

Ezután a böngészőben: `https://localhost:7275`. Az adatbázis (SQLite) első indításkor magától létrejön a kezdő adatokkal.

| Fiók | E-mail | Jelszó |
|---|---|---|
| Rendszergazda | `admin@techrent.hu` | `Admin123!` |
| Dolgozó | `dolgozo@techrent.hu` | `Dolgozo123!` |

Asztali alkalmazás (az API-nak futnia kell): `dotnet run --project Backend/TechRent.WinForms`, belépés a rendszergazdai fiókkal.

Egységtesztek (xUnit): `dotnet test Backend/TechRent.Tests`. API tesztek (futó API mellett): `bash Backend/api-teszt.sh`. Mindkettőt futtatja a GitHub Actions minden pushnál.

### E-mail és online fizetés beállítása (nem kötelező)

- **E-mail:** beállítás nélkül a levelek (emlékeztető, jelszó-visszaállítás) `.eml` fájlként a
  `Backend/TechRent.API/levelek` mappába kerülnek, Outlookkal megnyithatók. Igazi küldéshez az SMTP adatokat
  az `Email` szekcióba kell írni (a jelszót user-secretsbe: `dotnet user-secrets set "Email:Jelszo" "..."`).
- **Online fizetés (Stripe teszt mód):** ingyenes Stripe fiók kell, a teszt kulcsot így add meg a `Backend/TechRent.API` mappában:
  `dotnet user-secrets set "Stripe:TitkosKulcs" "sk_test_..."`. Csak `sk_test_` kulcsot fogad el a program,
  igazi pénz nem mozdul. Tesztkártya: `4242 4242 4242 4242`, bármilyen jövőbeli lejárat és CVC.
  Kulcs nélkül az online fizetés nem jelenik meg, a többi fizetési mód működik.

## Technológiák

| Réteg | Technológia |
|---|---|
| Adatbázis | SQLite (EF Core), telepítés nélkül; MySQL változat a `Adatbazis/techrent.sql`-ben |
| Backend | ASP.NET Core Web API, .NET 10, cookie alapú bejelentkezés, háttérfolyamat (emlékeztető) |
| Webes kliens | HTML, CSS, Vanilla JavaScript (Fetch API) – az API szolgálja ki |
| Asztali kliens | Windows Forms, .NET Framework 4.7.2, `HttpClient` + `System.Text.Json` |
| Külső szolgáltatás | Stripe Checkout (teszt mód), SMTP |
| Tesztek | xUnit egységtesztek, API végponttesztek (bash + curl) |
| CI | GitHub Actions: build, egységtesztek, API tesztek |

## Mappaszerkezet

```
.github/workflows/ci.yml  automatikus build és teszt
Adatbazis/
  techrent.sql            MySQL séma + kezdő adatok (dokumentáció, phpMyAdmin)
  lekerdezesek.sql        példa lekérdezések
Backend/
  TechRentSolution.slnx   Visual Studio megoldás
  TechRent.Tests/         xUnit egységtesztek
  api-teszt.sh            automatikus API végponttesztek
  TechRent.API/           Web API (Controllers, Dtos, Models, Data, Services)
  TechRent.WinForms/      asztali alkalmazás (rendszergazdáknak)
Frontend/TechRent.Web/    weboldal
Dokumentacio/             Word dokumentáció, prezentáció, súgókártyák, képernyőképek
```

## Funkciók

- **Főoldal:** a projekt háttere, működése, technológiák, a csapat.
- **Katalógus:** keresés, kategória- és állapotszűrő; kölcsönzés 1–30 napra bankkártyával, átutalással, készpénzzel vagy online (Stripe).
- **Előfoglalás:** egy eszköz lefoglalható egy későbbi időszakra (legfeljebb 90 nappal előre). Erre az időre más nem kölcsönözheti,
  a foglaló a kezdő naptól a szokásos módon veszi át.
- **Késedelmi díj:** a határidő után minden megkezdett napra a napi díj 150%-a. Aktív kölcsönzésnél folyamatosan látszik,
  visszahozáskor véglegesül.
- **E-mail emlékeztető:** a szerver naponta megnézi, kinek jár le 2 napon belül (vagy járt már le) a kölcsönzése, és egyszer szól neki.
  Az admin kézzel is elindíthatja.
- **Elfelejtett jelszó:** visszaállító link e-mailben, 1 óráig érvényes, egyszer használható; a token csak hash-elve kerül az adatbázisba.
- **Fiókom:** aktív és korábbi kölcsönzések határidővel, késedelmi díjjal, fizetendő összeggel; előfoglalások; mentett bankkártyák.
- **Admin:** fülekre bontva, mint a WinForms-ban: eszközök kezelése, kölcsönzések (visszavétel, befizetés rögzítése), előfoglalások, **napló** (ki, mikor, mit csinált, be- és kijelentkezés), **bejelentkezett rendszergazdák** (az utolsó 10 percben aktívak).
- **WinForms:** ugyanez asztali felületen (eszközök, kölcsönzések, előfoglalások, napló, bejelentkezve), csak rendszergazdai fiókkal.
- **Sötét mód** minden oldalon és a WinForms-ban is.

## API végpontok

| Metódus | Útvonal | Jogosultság |
|---|---|---|
| GET | `/api/devices?allapot=&kategoria=`, `/api/devices/{id}` | nyilvános |
| GET | `/api/devices/{id}/foglaltsag` | nyilvános (nevek nélkül) |
| POST / PUT / DELETE | `/api/devices`, `/api/devices/{id}` | Admin |
| POST | `/api/auth/register`, `/api/auth/login`, `/api/auth/logout` | nyilvános |
| POST | `/api/auth/elfelejtett-jelszo`, `/api/auth/uj-jelszo` | nyilvános |
| GET | `/api/auth/me` | belépett |
| GET / POST | `/api/rentals` | belépett (dolgozó a sajátját látja) |
| PUT | `/api/rentals/{id}/visszahozas` | saját vagy Admin |
| PUT | `/api/rentals/{id}/fizetve` | Admin |
| POST | `/api/rentals/{id}/online-fizetes`, `/api/rentals/online-ellenorzes` | saját |
| GET / POST / DELETE | `/api/reservations`, `/api/reservations/{id}` | belépett (dolgozó a sajátját látja) |
| GET / POST / DELETE | `/api/payment-methods`, `/api/payment-methods/{id}` | belépett (csak a sajátja) |
| GET | `/api/rendszer/beallitasok` | nyilvános |
| GET | `/api/rendszer/naplo` | Admin |
| GET | `/api/rendszer/bejelentkezve` | Admin |
| POST | `/api/rendszer/emlekezteto` | Admin |

A JSON mezőnevek camelCase-ek; hiba esetén a válasz `{ "message": "..." }`.
Fejlesztői módban a teljes leírás és kipróbálás: `https://localhost:7275/swagger`.

A teljes dokumentáció: `Dokumentacio/TechRent_dokumentacio.docx`, a prezentáció: `Dokumentacio/TechRent_prezentacio.pptx`, a súgókártyák: `Dokumentacio/TechRent_sugokartyak.docx`.
