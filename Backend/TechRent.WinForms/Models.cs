using System;

namespace TechRent.WinForms
{
    // ugyanaz a lista, mint a backend Models/Konstansok.cs-ben
    public static class Konstansok
    {
        public const string Elerheto = "Elérhető";
        public const string Kolcsonozve = "Kölcsönözve";
        public const string Szervizben = "Szervizben";
        public const string Admin = "Admin";

        public static readonly string[] Allapotok = { Elerheto, Kolcsonozve, Szervizben };

        public static readonly string[] Kategoriak =
            { "Laptop", "Telefon", "Tablet", "Kamera", "Projektor", "TV", "Drón", "Okosóra", "Kiegészítő" };
    }

    // POST/PUT-nál is ezt küldjük; az Id-t a szerver figyelmen kívül hagyja
    public class Device
    {
        public int Id { get; set; }
        public string Megnevezes { get; set; } = "";
        public string Kategoria { get; set; } = "";
        public int NapiDij { get; set; }
        public string Allapot { get; set; } = Konstansok.Elerheto;
    }

    public class User
    {
        public int Id { get; set; }
        public string Nev { get; set; } = "";
        public string Email { get; set; } = "";
        public string Jogosultsag { get; set; } = "";
    }

    public class Rental
    {
        public int Id { get; set; }
        public int DeviceId { get; set; }
        public string Megnevezes { get; set; } = "";
        public int UserId { get; set; }
        public string Nev { get; set; } = "";
        public DateTime KezdoDatum { get; set; }
        public DateTime? VegDatum { get; set; }
        public int Napok { get; set; }
        public DateTime Hatarido { get; set; }
        public int Osszeg { get; set; }
        public string FizetesiMod { get; set; } = "";
        public string FizetesiAdat { get; set; } = "";
        public bool Fizetve { get; set; }
        public int KesoNapok { get; set; }
        public int KesedelmiDij { get; set; }
        public int Fizetendo { get; set; }

        // a táblázat ezeket mutatja
        public string FizetveSzoveg => Fizetve ? "Fizetve" : "Fizetendő";
        public bool Lejart => VegDatum == null && Hatarido < DateTime.Now;

        // aktív kölcsönzésnél csak az alapdíj rögzíthető, a késedelmi díj a visszavétel után
        public int Rogzitheto => VegDatum != null ? Fizetendo : Fizetendo - KesedelmiDij;
    }

    public class Foglalas
    {
        public int Id { get; set; }
        public string Megnevezes { get; set; } = "";
        public string Nev { get; set; } = "";
        public DateTime KezdoDatum { get; set; }
        public DateTime VegDatum { get; set; }
        public int Napok { get; set; }

        public DateTime UtolsoNap => VegDatum.AddDays(-1);
    }

    public class NaploBejegyzes
    {
        public DateTime Idopont { get; set; }
        public string Nev { get; set; } = "";
        public string Muvelet { get; set; } = "";
        public string Leiras { get; set; } = "";
    }

    public class Bejelentkezett
    {
        public string Nev { get; set; } = "";
        public string Email { get; set; } = "";
        public DateTime UtolsoAktivitas { get; set; }
    }

    public class EmlekeztetoValasz
    {
        public int Kuldott { get; set; }
    }
}
