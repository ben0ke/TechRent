namespace TechRent.API.Models
{
    // a frontend (api.js) és a WinForms (Konstansok.cs) ugyanezt a listát használja
    public static class Konstansok
    {
        public const string Elerheto = "Elérhető";
        public const string Kolcsonozve = "Kölcsönözve";
        public const string Szervizben = "Szervizben";

        public const string Admin = "Admin";
        public const string Dolgozo = "Dolgozo";

        public const string Bankkartya = "Bankkártya";
        public const string Atutalas = "Átutalás";
        public const string Keszpenz = "Készpénz";
        public static readonly string[] FizetesiModok = { Bankkartya, Atutalas, Keszpenz };

        public const int MaxNapok = 30;

        public static readonly string[] Allapotok = { Elerheto, Kolcsonozve, Szervizben };

        public static readonly string[] Kategoriak =
            { "Laptop", "Telefon", "Tablet", "Kamera", "Projektor", "TV", "Drón", "Okosóra", "Kiegészítő" };
    }
}
