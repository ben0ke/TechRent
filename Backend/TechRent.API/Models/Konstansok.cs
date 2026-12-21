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
        public const string Online = "Online";       // Stripe teszt mód, csak ha be van állítva a kulcs
        public static readonly string[] FizetesiModok = { Bankkartya, Atutalas, Keszpenz, Online };

        public const int MaxNapok = 30;
        public const int MaxElore = 90;              // előfoglalás legfeljebb ennyi nappal előre
        public const int AktivPerc = 10;             // ennyi perc tétlenség után már nem számít bejelentkezettnek
        public const int KesedelmiSzazalek = 150;    // késésnél a napi díj 150%-a minden megkezdett napra

        public static readonly string[] Allapotok = { Elerheto, Kolcsonozve, Szervizben };

        public static readonly string[] Kategoriak =
            { "Laptop", "Telefon", "Tablet", "Kamera", "Projektor", "TV", "Drón", "Okosóra", "Kiegészítő" };
    }
}
