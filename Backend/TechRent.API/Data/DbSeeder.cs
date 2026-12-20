using Microsoft.AspNetCore.Identity;
using TechRent.API.Models;

namespace TechRent.API.Data
{
    public static class DbSeeder
    {
        public static void Seed(TechRentDbContext db)
        {
            if (db.Users.Any() || db.Devices.Any()) return;

            var hasher = new PasswordHasher<User>();
            var admin = new User { Nev = "Rendszergazda", Email = "admin@techrent.hu", Jogosultsag = Konstansok.Admin };
            var dolgozo = new User { Nev = "Dolgozó Dóra", Email = "dolgozo@techrent.hu", Jogosultsag = Konstansok.Dolgozo };
            admin.JelszoHash = hasher.HashPassword(admin, "Admin123!");
            dolgozo.JelszoHash = hasher.HashPassword(dolgozo, "Dolgozo123!");

            Device D(string nev, string kat, int dij, string allapot = Konstansok.Elerheto) =>
                new Device { Megnevezes = nev, Kategoria = kat, NapiDij = dij, Allapot = allapot };

            var macbook = D("MacBook Pro 14", "Laptop", 5990);
            var thinkpad = D("Lenovo ThinkPad X1", "Laptop", 3990, Konstansok.Kolcsonozve);
            var iphone = D("Apple iPhone 15", "Telefon", 3990, Konstansok.Kolcsonozve);
            var sony = D("Sony A7 III", "Kamera", 9900);
            var tv = D("LG 55\" 4K TV", "TV", 6990, Konstansok.Kolcsonozve);
            var dron = D("DJI Mavic 3", "Drón", 12900, Konstansok.Kolcsonozve);

            db.Devices.AddRange(
                macbook, thinkpad,
                D("Dell Inspiron 15", "Laptop", 2490),
                D("HP Spectre x360", "Laptop", 4790),
                iphone,
                D("Samsung Galaxy S24", "Telefon", 3490),
                D("iPad Air", "Tablet", 2990),
                sony,
                D("Canon EOS R6", "Kamera", 8900, Konstansok.Szervizben),
                D("GoPro Hero 12", "Kamera", 2990),
                D("Epson EB-2270 projektor", "Projektor", 4990),
                tv, dron,
                D("Garmin Forerunner 965", "Okosóra", 1990),
                D("Logitech MX Master 3S", "Kiegészítő", 490),
                D("AirPods Pro", "Kiegészítő", 990, Konstansok.Szervizben));

            var most = DateTime.UtcNow;
            var kartya = new PaymentMethod { User = dolgozo, Birtokos = "Dolgozó Dóra", Marka = "Visa", Utolso4 = "4242", Lejarat = "12/29" };
            db.PaymentMethods.Add(kartya);

            Rental R(Device d, User u, int kezdNapja, int napok, string mod, int? vegNapja = null) => new Rental
            {
                Device = d,
                User = u,
                KezdoDatum = most.AddDays(-kezdNapja),
                VegDatum = vegNapja == null ? null : most.AddDays(-vegNapja.Value),
                Napok = napok,
                Osszeg = d.NapiDij * napok,
                FizetesiMod = mod,
                FizetesiAdat = mod == Konstansok.Bankkartya ? "Visa •••• 4242" : mod,
                Fizetve = mod == Konstansok.Bankkartya || vegNapja != null
            };

            db.Rentals.AddRange(
                R(thinkpad, dolgozo, 3, 7, Konstansok.Bankkartya),
                R(iphone, dolgozo, 1, 5, Konstansok.Atutalas),
                R(tv, admin, 5, 3, Konstansok.Keszpenz),
                R(dron, dolgozo, 2, 2, Konstansok.Keszpenz),
                R(macbook, dolgozo, 20, 5, Konstansok.Bankkartya, 15),
                R(sony, dolgozo, 12, 2, Konstansok.Atutalas, 10),
                R(macbook, admin, 9, 1, Konstansok.Keszpenz, 8));

            // előfoglalás: a Sony kamera 5 nap múlva 3 napra
            var foglalasNap = most.Date.AddDays(5);
            db.Reservations.Add(new Reservation { Device = sony, User = dolgozo, KezdoDatum = foglalasNap, VegDatum = foglalasNap.AddDays(3), Letrehozva = most });

            db.Users.AddRange(admin, dolgozo);
            db.Naploz(null, "Rendszer", "Indítás", "Az adatbázis létrejött a kezdő adatokkal.");
            db.SaveChanges();
        }
    }
}
