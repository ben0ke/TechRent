# TechRent – Multi-session munkaterv (4 párhuzamos session)

> Ez a fájl az **egyetlen igazságforrás** a közös szerződésekre (API, DTO, tábla/oszlopnevek).
> Ha ez és az `AGENTS.md` / `README.md` ellentmond egymásnak, **ez a fájl nyer**.
> Szerződést (4. fejezet) csak a koordinátor (te) módosít, és utána mind a 4 session újraolvassa.

Készült: 2026-12-19, a `main` ág nem commitolt állapota alapján.

> **Állapot (2026-12-19 este):** a 0–3. fázis elkészült, egy sessionben. A 0. fejezet a kiinduló állapotot írja le; a 4. fejezet a megvalósított szerződés. Eltérések az eredeti tervtől: .NET 10 (a gépen nincs .NET 9 runtime), BCrypt helyett a beépített ASP.NET Core `PasswordHasher` (nem kell új csomag), migrációk helyett `EnsureCreated` (sémaváltozásnál törölni kell a `techrent.db`-t), új kategórialista, minimalista dizájn (nincs színátmenet, animáció, emoji), WinForms SDK-stílusú projekt (`dotnet build`-del is fordul).

---

## 0. Helyzetkép – mi van most?

| Rész | Állapot | Fő gond |
|------|---------|---------|
| **Adatbázis** | `Adatbazis/techrent.sql` MySQL dialektusban (`devices`, `users`). 3 eszköz, 0 user. | MySQL szintaxis, de a csproj **SQLite**-ot (EF Core) hivatkoz. Nincs ár oszlop, nincs kölcsönzés tábla. Nincs DbContext. |
| **Backend** | **Nem fordul.** | `DeviceController.cs` és `AuthController.cs` szintaktikai hibás. Két controller ugyanazon a `api/devices` útvonalon (`DeviceController` + `DevicesController`). Három különböző `Device` osztály (`Models/Device.cs`, `TechRent.cs`, `DeviceController.cs`), két `User` osztály. Hiányzó `using`-ok (`ConcurrentDictionary`, `Claims`). `AddSwaggerGen` + `EnableAnnotations` van, de nincs Swashbuckle csomag. Nincs CORS. A `UseStaticFiles` csak a `wwwroot`-ot szolgálja ki, a frontend mappát nem. Cookie auth API-hívásra 302-t ad 401 helyett. |
| **Frontend** | 4 oldal kész (`index`, `login`, `register`, `admin`), dizájn jó. | Mezőnevek nem egyeznek (`d.Name`, `d.Status` – az API camelCase-t ad, és a DB-ben `Megnevezes`/`Allapot` van). `/login` és `/register` útvonal nem létezik. Login `email`-t küld, backend `Username`-et vár. `login.html`-ben `btn.querySelector('span')` = `null` → összeomlik. `innerHTML` felhasználói adattal (XSS). Admin oldalon nincs auth-ellenőrzés, nincs szerkesztés. Kijelentkezés csak átirányít. |
| **WinForms** | `Form1`: egy gomb + DataGridView, `GET api/devices`. .NET Framework 4.7.2, `System.Text.Json`. | Csak olvas. Nincs login, nincs CRUD. A `Device` modell (`Megnevezes`, `Kategoria`, `Allapot`) – ez az egyetlen rész, ami **már a DB-hez illeszkedik**. |

**Ellentmondások, amiket most eldöntünk (lásd 4. fejezet):**
1. MySQL (README) vs. SQLite (AGENTS.md + csproj) → **SQLite + EF Core**. Telepítés nem kell, a csomag már bent van. A MySQL `techrent.sql` referencia marad (vizsgadokumentációhoz).
2. Angol (`Name`, `Status`) vs. magyar (`Megnevezes`, `Allapot`) mezőnevek → **magyar**, mert a DB és a WinForms már így van.
3. localStorage CSRF token vs. cookie → **csak cookie** (HttpOnly). A frontend a `GET /api/auth/me`-ből tudja, ki van belépve.
4. Felhasználónév vs. e-mail belépés → **e-mail**, mert a `users` táblában `Email` (unique) van.

---

## 1. Munkamenet – hogyan fut a 4 session párhuzamosan

### 1.1 Fázisok

```
0. fázis (soros, ~1 óra, EGY session)   →  build zöld, szerződés kódban, alap commit
1. fázis (párhuzamos, 4 session)         →  mindenki a saját mappájában
2. fázis (soros merge)                   →  DB → Backend → Frontend → WinForms
3. fázis (közös teszt)                   →  5. fejezet ellenőrzőlistája
```

### 1.2 0. fázis – „alapozás” (a Backend session csinálja, MIELŐTT a többi elindul)

Cél: mindenki fordítható, közös alapról induljon.

- [ ] Most nem commitolt munka commitolása a `main`-re (`"Kiinduló állapot"`).
- [ ] Törlés: `Controllers/DeviceController.cs`, `TechRent.cs` (a statikus listát a DB seed veszi át).
- [ ] `AuthController.cs` kiürítése egy fordítható vázra (a végpontok szignatúrája a 4.3 szerint, törzs: `return StatusCode(501)`).
- [ ] Duplikált `User` osztály törlése a controllerből.
- [ ] Csomagok a `TechRent.API.csproj`-ba (csak itt, később senki más nem nyúl a csproj-hoz):
  - `Microsoft.EntityFrameworkCore.Sqlite` 10.0.x
  - `Swashbuckle.AspNetCore`
  - (jelszó: a beépített `PasswordHasher<User>`, nem kell csomag)
- [ ] Üres `Data/TechRentDbContext.cs` és `Dtos/` mappa létrehozása (hogy a DB és a Backend session ne ütközzön a létrehozáson).
- [ ] `.gitignore`: `*.db`, `*.db-shm`, `*.db-wal`.
- [ ] `dotnet build` zöld → commit: `"0. fázis: fordítható alap, szerződés"`.

### 1.3 Ágak / worktree-k

Mind a 4 session **külön git worktree-ben** dolgozzon, különben egymás fájljait írják felül:

```powershell
git worktree add ..\TechRent-db       -b feat/adatbazis
git worktree add ..\TechRent-backend  -b feat/backend
git worktree add ..\TechRent-frontend -b feat/frontend
git worktree add ..\TechRent-winforms -b feat/winforms
```

Szabályok:
- Commit üzenet magyarul, kicsi és gyakori (`"Eszköz seed adatok"`, `"Login oldal API-hoz kötve"`).
- Ha valaki a **szerződésen** változtatna → nem változtat, hanem szól a koordinátornak. Ő frissíti ezt a fájlt a `main`-en, a többiek `git merge main`.
- Más session mappájába **senki nem ír**. Ha hiba van ott, szól.

### 1.4 Merge sorrend

1. `feat/adatbazis` → `main` (entitások, DbContext, seed)
2. `feat/backend` → `main` (rebase a DB-re; a controllerek a valódi DbContextet használják)
3. `feat/frontend` és `feat/winforms` → `main` (bármilyen sorrendben, nem érintik egymást)

---

## 2. Fájl-felelősségi térkép (ki mihez nyúlhat)

| Fájl / mappa | DB | Backend | Frontend | WinForms |
|---|:-:|:-:|:-:|:-:|
| `Adatbazis/**` | ✏️ | 👁 | – | 👁 |
| `Backend/TechRent.API/Models/**` (entitások) | ✏️ | 👁 | – | – |
| `Backend/TechRent.API/Data/**` (DbContext, seed, migrációk) | ✏️ | 👁 | – | – |
| `Backend/TechRent.API/Controllers/**` | – | ✏️ | – | – |
| `Backend/TechRent.API/Dtos/**` | – | ✏️ | 👁 | 👁 |
| `Backend/TechRent.API/Services/**` (ha kell) | – | ✏️ | – | – |
| `Backend/TechRent.API/Program.cs` | – | ✏️ | – | – |
| `Backend/TechRent.API/*.csproj`, `appsettings*.json`, `Properties/**`, `*.http` | – | ✏️ | – | – |
| `Backend/TechRentSolution.slnx` | – | ✏️ | – | – |
| `Frontend/TechRent.Web/**` | – | – | ✏️ | – |
| `Backend/TechRent.WinForms/**` | – | – | – | ✏️ |
| `README.md` | – | – | – | – (csak a koordinátor, a 3. fázisban) |
| `MULTISESSION_PLAN.md` | – | – | – | – (csak a koordinátor) |

✏️ = írhat, 👁 = csak olvas, – = ne nyúljon hozzá.

**Kivétel-kezelés:** a DB session a DbContext regisztrációhoz kódrészletet ad (pl. a commit üzenetben vagy a `Data/README.md`-ben), de a `Program.cs`-be **a Backend session** írja be.

---

## 3. Session-enkénti feladatok

### 3.1 🗄️ Adatbázis session

**Felel:** `Adatbazis/`, `Backend/TechRent.API/Models/`, `Backend/TechRent.API/Data/`
**Ne nyúljon:** controllerek, `Program.cs`, csproj, `appsettings.json`, frontend, WinForms.

**Jelenlegi állapot:** MySQL `.sql` (devices, users), egy `Models/Device.cs` ár nélkül. Nincs DbContext, nincs seed.

**Feladatok:**
1. **Entitások** a 4.1 szerint: `Models/Device.cs` (+ `NapiDij`), `Models/User.cs` (cseréld a mostanit: `Nev`, `Email`, `JelszoHash`, `Jogosultsag`), `Models/Rental.cs`. Az `AuthToken.cs` törölhető (cookie auth van).
2. **`Data/TechRentDbContext.cs`**: `DbSet<Device> Devices`, `DbSet<User> Users`, `DbSet<Rental> Rentals`.
   - `ToTable("devices" / "users" / "rentals")`, oszlopnevek = property nevek.
   - `Email` unique index, `Megnevezes` max 100, `Kategoria` max 50, `Nev` max 100.
   - FK: `Rental.DeviceId → devices.Id` (Restrict), `Rental.UserId → users.Id` (Restrict).
3. **`Data/DbSeeder.cs`** – `public static void Seed(TechRentDbContext db)`:
   - Ha üres a `devices`: a 16 eszköz a régi `TechRent.cs`-ből (név, kategória, ár, állapot – az ár → `NapiDij`).
   - Ha üres a `users`: 1 admin + 1 dolgozó (4.5). Jelszó: `new PasswordHasher<User>().HashPassword(...)`.
   - 2 aktív kölcsönzés a „Kölcsönözve” állapotú eszközökhöz (hogy a lista ne legyen üres).
4. **Migrációk:** EF Core migrációk.
   - `dotnet tool install --global dotnet-ef` (egyszer).
   - `dotnet ef migrations add Kezdeti --output-dir Data/Migrations` (a `Backend/TechRent.API` mappából).
   - Minden sémaváltozás = új migráció, beszédes névvel (`KolcsonzesTabla`, `NapiDijOszlop`).
   - Indításkor a Backend `db.Database.Migrate()`-et hív, utána `DbSeeder.Seed(db)`.
5. **`Adatbazis/techrent.sql` frissítése** a végleges sémára (MySQL, a vizsgadokumentációhoz és a phpMyAdmin bemutatóhoz). Kerüljön mellé `Adatbazis/techrent.sqlite.sql` is: `dotnet ef migrations script -o ..\..\Adatbazis\techrent.sqlite.sql`.
6. **Lekérdezések:** `Adatbazis/lekerdezesek.sql` – vizsgán bemutatható példák:
   - elérhető eszközök kategóriánként (`GROUP BY`),
   - aktív kölcsönzések felhasználó nevével (`JOIN`, `VegDatum IS NULL`),
   - legtöbbet kölcsönzött eszközök (top 5),
   - egy felhasználó kölcsönzési előzménye.
7. Rövid `Data/README.md`: a DbContext regisztrációs kódrészlete a Backendnek (4.6).

**Kész, ha:** `dotnet ef database update` létrehozza a `techrent.db`-t a 3 táblával, és a seed után 16 eszköz + 2 user + 2 kölcsönzés van benne.

---

### 3.2 ⚙️ Backend session

**Felel:** `Controllers/`, `Dtos/`, `Services/`, `Program.cs`, csproj, `appsettings*.json`, `Properties/`, `TechRent.API.http`, `.slnx`
**Ne nyúljon:** `Models/`, `Data/` (csak olvassa), frontend, WinForms.

**Jelenlegi állapot:** nem fordul (lásd 0. fejezet). A `DevicesController` beégetett 3 eszközt ad vissza.

**Feladatok (a 0. fázis után):**
1. **DTO-k** a `Dtos/` mappába, pontosan a 4.2 szerint. Entitás soha ne menjen ki a válaszban (a `JelszoHash` miatt).
2. **`Program.cs`:**
   - `AddDbContext<TechRentDbContext>(o => o.UseSqlite(builder.Configuration.GetConnectionString("TechRent")))`.
   - Indításkor scope-ban: `db.Database.Migrate(); DbSeeder.Seed(db);`.
   - Cookie auth: `Cookie.Name = "TechRent.Auth"`, `HttpOnly`, `SameSite = Lax`, 8 óra lejárat. `Events.OnRedirectToLogin` → 401, `OnRedirectToAccessDenied` → 403 (API-ra ne legyen 302).
   - Statikus fájlok: `UseDefaultFiles` + `UseStaticFiles` egy `PhysicalFileProvider`-rel a `../../Frontend/TechRent.Web` mappára. Így a frontend **same-origin**, a cookie gond nélkül megy, CORS nem kell. A mostani bonyolult `MapFallback` és a `/admin/{*path}` redirect törölhető.
   - Opcionális CORS policy a Live Serverhez (`http://127.0.0.1:5500`, `AllowCredentials`) – csak ha a frontend session így fejleszt.
   - Adatbázis: `Data Source=<ContentRoot>/techrent.db`, így bárhonnan indítva ugyanazt a fájlt használja.
3. **`DevicesController`** (`api/devices`) – 4.3 szerint. GET nyilvános, POST/PUT/DELETE `[Authorize(Roles = "Admin")]`. Opcionális szűrés: `?allapot=Elérhető&kategoria=Laptop`.
4. **`AuthController`** (`api/auth`) – register / login / logout / me. Jelszó: `PasswordHasher.VerifyHashedPassword`. Regisztráció mindig `Dolgozo` szerepkört ad. Claims: `NameIdentifier` = Id, `Name` = Nev, `Email`, `Role` = Jogosultsag.
5. **`RentalsController`** (`api/rentals`) – 4.3 szerint (2. körös feladat, de a szerződés már most fix).
   - Kölcsönzés: csak „Elérhető” eszköz → `Allapot = "Kölcsönözve"`, új `Rental`. Egy tranzakcióban.
   - Visszahozás: `VegDatum = most`, eszköz → „Elérhető”. Dolgozó csak a sajátját, admin bármelyiket.
6. **Validáció:** DataAnnotations a DTO-kon + kézi ellenőrzés (kategória-lista, állapot-lista). Hiba → 4.4 formátum. Egyszerűsítés: `ConfigureApiBehaviorOptions` → `InvalidModelStateResponseFactory`, ami `{ "message": "<első hiba>" }`-t ad.
7. **Hibakezelés:** `app.UseExceptionHandler` → 500 `{ "message": "Szerverhiba történt." }`.
8. **`TechRent.API.http`**: minden végponthoz egy példa-kérés (a frontend és WinForms session ezzel tesztel).
9. Swagger dev módban maradjon.

**Kész, ha:** `dotnet build` zöld, a `.http` fájl minden kérése a várt státuszkódot adja, a Swaggerben látszik mind a 12 végpont.

---

### 3.3 🌐 Frontend session

**Felel:** `Frontend/TechRent.Web/**`
**Ne nyúljon:** semmi a `Backend/` alatt.

**Jelenlegi állapot:** 4 oldal kész dizájnnal, de az API-hívások nem működnek (rossz útvonal, rossz mezőnevek).

**Feladatok:**
1. **Közös `api.js`** (új fájl, minden oldal ezt tölti be először):
   - `apiFetch(url, options)` – `credentials: 'same-origin'`, JSON fejléc, hibánál a `{ message }`-t dobja tovább `Error`-ként, 401-nél `login.html`-re irányít (kivéve login/register oldalon).
   - `getCurrentUser()` – `GET /api/auth/me`, az eredményt egy modul-változóban tárolja (ez az „állapotkezelés”, framework nélkül).
   - Konstansok: `ALLAPOTOK = ['Elérhető','Kölcsönözve','Szervizben']`, `KATEGORIAK = [...]` (4.5).
2. **Mezőnevek cseréje** mindenhol: `d.Name → d.megnevezes`, `d.Category → d.kategoria`, `d.Price → d.napiDij`, `d.Status → d.allapot`, `d.Id → d.id`.
3. **XSS:** a kártyákat `document.createElement` + `textContent`-tel építsd, ne `innerHTML`-lel.
4. **`login.html`:** `POST /api/auth/login`, body `{ email, jelszo }`. Javítsd a `btn.querySelector('span')` hibát (tegyél `<span>`-t a gombba). Siker után `admin` → `admin.html`, egyébként `index.html`. A `localStorage.techrent_token` megszűnik.
5. **`register.html`:** `POST /api/auth/register`, body `{ nev, email, jelszo }` (a „Felhasználónév” mező → „Név”). A „Már van fiókod?” link → `login.html`.
6. **`index.html` / `app.js`:**
   - Navbarban a belépett user neve (`me`), az „Admin” link csak `jogosultsag === 'Admin'` esetén látszik.
   - Kijelentkezés: `POST /api/auth/logout`, utána `login.html`.
   - Szűrők: kategória legördülő + állapot gombok + kereső (kliens oldalon szűrve).
   - (2. kör) „Kölcsönzöm” gomb az elérhető kártyán → `POST /api/rentals`; „Kölcsönzéseim” szekció → `GET /api/rentals`, „Visszahozom” gomb.
7. **`admin.html` / `admin.js`:**
   - Belépéskor `me` ellenőrzés; nem admin → `index.html`.
   - Új eszköz: `POST /api/devices` **id nélkül** (a szerver adja).
   - Szerkesztés: lista elem „Szerkesztés” gombja betölti az űrlapba → `PUT /api/devices/{id}` a teljes objektummal.
   - Törlés: `DELETE`, 409-nél a `message` kiírása (aktív kölcsönzés).
   - `alert` helyett kis toast üzenet (siker zöld `#27ae60`, hiba piros `#e74c3c`).
8. **CSS rendrakás:** az `index.html`, `admin.html` inline `<style>` blokkjai menjenek a `style.css`-be (közös `.btn`, `.navbar`, `.status-*` osztályok).
9. Fejlesztés közben, amíg a Backend nincs kész: egy `mock.js`, ami a 4.2 formátumú adatot ad vissza – merge előtt törölni.

**Kész, ha:** a 5. fejezet webes pontjai mind mennek, és a konzolban nincs hiba.

---

### 3.4 🖥️ WinForms session

**Felel:** `Backend/TechRent.WinForms/**`
**Ne nyúljon:** az API projekt, a `.slnx`, a frontend.

**Jelenlegi állapot:** `Form1` egy gombbal betölti az eszközöket. Az `ApiBaseUrl` és a `Device` modell jó alap.

**Döntés:** a WinForms **csak az API-n keresztül** dolgozik, közvetlenül nem nyitja meg a SQLite fájlt (különben zárolási gond és a jogosultság-ellenőrzés kikerülése).

**Feladatok:**
1. **`ApiClient.cs`** (új): egyetlen `HttpClient` egy `HttpClientHandler { CookieContainer = new CookieContainer() }`-rel → a login cookie automatikusan megy a többi hívással.
   - Metódusok: `LoginAsync`, `LogoutAsync`, `GetDevicesAsync`, `CreateDeviceAsync`, `UpdateDeviceAsync`, `DeleteDeviceAsync`, (2. kör) `GetRentalsAsync`, `ReturnRentalAsync`.
   - Hibánál a válasz `message` mezőjét dobja `Exception`-ként; a formok `MessageBox`-ban kiírják.
   - `JsonSerializerOptions { PropertyNameCaseInsensitive = true }` olvasáshoz, `PropertyNamingPolicy = JsonNamingPolicy.CamelCase` íráshoz.
2. **Modellek** (`Models.cs`): `Device` (+ `NapiDij`), `DeviceSave`, `User`, `Rental` – a 4.2 szerint.
3. **`LoginForm`**: e-mail + jelszó. Csak `Admin` jogosultsággal enged tovább („Ehhez rendszergazdai jogosultság kell.”). A `Program.cs` ezt indítja először.
4. **`Form1` → főablak (`FoForm`)**:
   - DataGridView az eszközökkel, magyar oszlopfejlécek (már megvan a `SetHeader`), `NapiDij` „Ft/nap” formázással.
   - Szűrés: kategória ComboBox + állapot ComboBox + kereső TextBox (kliens oldalon).
   - Gombok: Új, Szerkesztés, Törlés (megerősítéssel), Frissítés, Kijelentkezés.
   - Állapot szerinti sorszín (zöld/piros/narancs – 4.5 színek).
5. **`DeviceForm`** (új/szerkesztés dialógus): Megnevezés TextBox, Kategória ComboBox (4.5 lista), Napi díj NumericUpDown, Állapot ComboBox. Kliens oldali ellenőrzés a 4.4 szabályai szerint, mielőtt elküldi.
6. (2. kör) **Kölcsönzések fül**: aktív kölcsönzések listája, „Visszavétel” gomb.
7. Új fájlokat a `TechRent.WinForms.csproj`-ba is fel kell venni (régi stílusú csproj, nem veszi fel magától) – Visual Studióban hozd létre őket.

**Kész, ha:** admin belép, eszközt felvesz / szerkeszt / töröl, és a változás a weboldalon frissítés után látszik.

---

## 4. KÖZÖS SZERZŐDÉSEK (ehhez mindenki igazodik)

### 4.1 Adatbázis séma (SQLite, EF Core)

**`devices`**
| Oszlop | Típus | Szabály |
|---|---|---|
| `Id` | INTEGER PK | autoincrement |
| `Megnevezes` | TEXT(100) | kötelező |
| `Kategoria` | TEXT(50) | kötelező, 4.5 lista |
| `NapiDij` | INTEGER | kötelező, ≥ 0, Ft/nap |
| `Allapot` | TEXT(20) | kötelező, alapért. `Elérhető`, 4.5 lista |

**`users`**
| Oszlop | Típus | Szabály |
|---|---|---|
| `Id` | INTEGER PK | autoincrement |
| `Nev` | TEXT(100) | kötelező |
| `Email` | TEXT(100) | kötelező, **unique**, kisbetűsítve tárolva |
| `JelszoHash` | TEXT(255) | PasswordHasher (PBKDF2) hash, soha nem megy ki az API-n |
| `Jogosultsag` | TEXT(20) | `Admin` vagy `Dolgozo` |

**`rentals`**
| Oszlop | Típus | Szabály |
|---|---|---|
| `Id` | INTEGER PK | autoincrement |
| `DeviceId` | INTEGER FK → devices.Id | Restrict |
| `UserId` | INTEGER FK → users.Id | Restrict |
| `KezdoDatum` | TEXT (DateTime, UTC) | kötelező |
| `VegDatum` | TEXT (DateTime, UTC) | `NULL` = aktív kölcsönzés |

Táblanév angol többes szám (a meglévő `devices`/`users` miatt), oszlopnév magyar PascalCase. Az entitás property neve = oszlopnév.

### 4.2 DTO-k (JSON = camelCase)

Az ASP.NET Core alapból camelCase-t ad: a C# `Megnevezes` → JSON `megnevezes`. **Ezt ne kapcsold ki.**

```jsonc
// DeviceDto – minden eszköz-válasz
{ "id": 1, "megnevezes": "MacBook Pro 14", "kategoria": "Laptop", "napiDij": 5990, "allapot": "Elérhető" }

// DeviceSaveDto – POST és PUT body (id NINCS benne, az URL-ben van)
{ "megnevezes": "MacBook Pro 14", "kategoria": "Laptop", "napiDij": 5990, "allapot": "Elérhető" }

// RegisterDto
{ "nev": "Teszt Elek", "email": "teszt@techrent.hu", "jelszo": "titok123" }

// LoginDto
{ "email": "teszt@techrent.hu", "jelszo": "titok123" }

// UserDto – login, register, me válasza
{ "id": 3, "nev": "Teszt Elek", "email": "teszt@techrent.hu", "jogosultsag": "Dolgozo" }

// RentalDto
{ "id": 1, "deviceId": 2, "megnevezes": "Lenovo ThinkPad X1", "userId": 2, "nev": "Dolgozó Dóra",
  "kezdoDatum": "2026-12-19T10:00:00Z", "vegDatum": null }

// RentalCreateDto
{ "deviceId": 2 }
```

C# oldalon (Backend `Dtos/`, WinForms `Models.cs`) a property nevek ugyanezek PascalCase-ben: `Id, Megnevezes, Kategoria, NapiDij, Allapot, Nev, Email, Jelszo, Jogosultsag, DeviceId, UserId, KezdoDatum, VegDatum`.

### 4.3 API végpontok

Alap URL: `https://localhost:7275` (http: `http://localhost:5082` – a `launchSettings.json` szerint; egy port nem lehet kétszer).

| Metódus | Útvonal | Body | Siker | Hibák | Jog |
|---|---|---|---|---|---|
| GET | `/api/devices?allapot=&kategoria=` | – | 200 `DeviceDto[]` | – | nyilvános |
| GET | `/api/devices/{id}` | – | 200 `DeviceDto` | 404 | nyilvános |
| POST | `/api/devices` | `DeviceSaveDto` | 201 `DeviceDto` + `Location` | 400, 401, 403 | Admin |
| PUT | `/api/devices/{id}` | `DeviceSaveDto` | 200 `DeviceDto` | 400, 401, 403, 404 | Admin |
| DELETE | `/api/devices/{id}` | – | 204 | 401, 403, 404, 409 (aktív kölcsönzés) | Admin |
| POST | `/api/auth/register` | `RegisterDto` | 201 `UserDto` + cookie | 400, 409 (foglalt e-mail) | nyilvános |
| POST | `/api/auth/login` | `LoginDto` | 200 `UserDto` + cookie | 400, 401 | nyilvános |
| POST | `/api/auth/logout` | – | 204, cookie törölve | – | bárki |
| GET | `/api/auth/me` | – | 200 `UserDto` | 401 | belépett |
| GET | `/api/rentals?aktiv=true` | – | 200 `RentalDto[]` (admin: mind, dolgozó: saját) | 401 | belépett |
| POST | `/api/rentals` | `RentalCreateDto` | 201 `RentalDto` | 400, 401, 404, 409 (nem elérhető) | belépett |
| PUT | `/api/rentals/{id}/visszahozas` | – | 200 `RentalDto` | 401, 403, 404, 409 (már lezárt) | saját / Admin |

Auth: **cookie** (`TechRent.Auth`, HttpOnly). Web: same-origin, automatikusan megy. WinForms: `CookieContainer`. Nincs token a localStorage-ban.

### 4.4 Hibaformátum és validáció

Minden 4xx/5xx válasz törzse:
```json
{ "message": "Emberi, magyar nyelvű hibaüzenet." }
```
(401/403 üres törzzsel is jöhet – a kliens ilyenkor saját szöveget ír ki.)

| Mező | Szabály | Hibaüzenet |
|---|---|---|
| `megnevezes` | 1–100 karakter | „A megnevezés kötelező (max. 100 karakter).” |
| `kategoria` | 4.5 listából | „Érvénytelen kategória.” |
| `napiDij` | egész, 0–1 000 000 | „A napi díj 0 és 1 000 000 között lehet.” |
| `allapot` | 4.5 listából | „Érvénytelen állapot.” |
| `nev` | 1–100 karakter | „A név kötelező.” |
| `email` | e-mail formátum | „Érvénytelen e-mail cím.” |
| `jelszo` | min. 6 karakter | „A jelszó legalább 6 karakter legyen.” |

A szerver a végső ellenőrző; a frontend és a WinForms ugyanezeket előre ellenőrzi a jobb élményért.

### 4.5 Közös konstansok

- **Állapotok** (pontos, ékezetes UTF-8 szöveg): `Elérhető`, `Kölcsönözve`, `Szervizben`
- **Jogosultságok:** `Admin`, `Dolgozo` (ékezet nélkül!)
- **Kategóriák:** `Laptop`, `Telefon`, `Tablet`, `Kamera`, `Projektor`, `TV`, `Drón`, `Okosóra`, `Kiegészítő`
- **Színek:** elsődleges `#667eea` → `#764ba2`, Elérhető `#27ae60`, Szervizben `#f39c12`, Kölcsönözve `#e74c3c`
- **Teszt felhasználók** (a seed hozza létre, csak fejlesztésre):
  - `admin@techrent.hu` / `Admin123!` – Admin
  - `dolgozo@techrent.hu` / `Dolgozo123!` – Dolgozo
- **Dátum:** ISO 8601, UTC (`2026-12-19T10:00:00Z`); a kliens alakítja helyi időre.
- **Pénz:** egész forint (`int`), kijelzés: `5 990 Ft/nap`.

### 4.6 Integrációs pontok (a szálak itt érnek össze)

| Pont | Ki adja | Ki használja |
|---|---|---|
| `TechRentDbContext`, `DbSeeder.Seed(db)` | DB | Backend `Program.cs` |
| Adatbázis fájl: `<ContentRoot>/techrent.db` (a `Program.cs` számolja ki, nem a munkakönyvtárból) | Backend | DB, Backend |
| Entitás → DTO leképezés | Backend | – |
| JSON camelCase + 4.2 mezők | Backend | Frontend, WinForms |
| Cookie neve / viselkedése (401, nem 302) | Backend | Frontend (`api.js`), WinForms (`ApiClient`) |
| Frontend kiszolgálása a `/` gyökérről | Backend | Frontend (relatív URL-ek: `/api/...`) |

---

## 5. Integrációs teszt (3. fázis)

Futtatás:
```powershell
cd Backend\TechRent.API
dotnet run --launch-profile https
```
Web: `https://localhost:7275/` · Swagger: `https://localhost:7275/swagger`

- [ ] Friss klón, `techrent.db` törölve → indításkor létrejön, 16 eszköz látszik a katalógusban.
- [ ] Regisztráció új e-maillel → automatikusan belépve, név a navbarban.
- [ ] Ugyanazzal az e-maillel újra → „foglalt e-mail” üzenet (409).
- [ ] Kijelentkezés → `/api/auth/me` 401.
- [ ] Dolgozóként az `admin.html` → visszadob az `index.html`-re; `POST /api/devices` 403.
- [ ] Adminként: új eszköz, szerkesztés, törlés a weben → a katalógusban frissítés után látszik.
- [ ] WinForms: dolgozóval nem enged be; adminnal igen, ugyanaz a lista, mint a weben.
- [ ] WinForms-ban felvett eszköz → megjelenik a weben (és fordítva).
- [ ] Kölcsönzés a weben → eszköz „Kölcsönözve” a WinForms-ban is; visszahozás → újra „Elérhető”.
- [ ] Aktív kölcsönzésű eszköz törlése → 409, értelmes üzenet mindkét kliensben.
- [ ] Hibás űrlap (üres név, negatív díj) → magyar hibaüzenet, nincs mentés.
- [ ] Eszköznév `<script>alert(1)</script>` → szövegként jelenik meg, nem fut le.

---

## 6. Indító promptok a 4 sessionhöz

Mindegyik elé: *„Olvasd el a `MULTISESSION_PLAN.md`-t. A 2. fejezet szerint csak a saját fájljaidhoz nyúlhatsz. A 4. fejezet szerződését nem módosíthatod; ha szerinted hibás, állj meg és szólj.”*

1. **DB:** „Te vagy az Adatbázis session. Csináld meg a 3.1 feladatait a `feat/adatbazis` ágon. Kész, ha a `dotnet ef database update` után a seed adat bent van.”
2. **Backend:** „Te vagy a Backend session. Először a 1.2 (0. fázis), commit a `main`-re. Utána a 3.2 a `feat/backend` ágon. Amíg a DB ág nincs merge-elve, a DbContext üres vázzal dolgozz.”
3. **Frontend:** „Te vagy a Frontend session. Csináld meg a 3.3 feladatait a `feat/frontend` ágon. Amíg a Backend nincs kész, a `mock.js`-sel tesztelj.”
4. **WinForms:** „Te vagy a WinForms session. Csináld meg a 3.4 feladatait a `feat/winforms` ágon. Amíg a Backend nincs kész, egy ál-`ApiClient`-tel tesztelj, ami a 4.2 formátumú adatot adja.”

---

## 7. Utólag rendbe teendő (koordinátor, a 3. fázisban)

- `README.md`: MySQL/Laragon → SQLite, https `7275` / http `5082` (kész), Live Server rész → „az API kiszolgálja a frontendet”.
- `../AGENTS.md` (a repón kívül van!): a fájllista elavult (`DeviceController`, `TechRent.cs`, `localStorage` token) – frissíteni vagy erre a fájlra hivatkozni.
- `package.json`, `package-lock.json`, `.opencode/`: opencode plugin, a projekthez nem kell – eldönteni, bent maradjon-e a repóban.
