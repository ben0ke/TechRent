namespace TechRent.API.Models
{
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
        public const string Online = "Online";
        public static readonly string[] FizetesiModok = { Bankkartya, Atutalas, Keszpenz, Online };

        public const int MaxNapok = 30;
        public const int MaxElore = 90;
        public const int AktivPerc = 10;
        public const int KesedelmiSzazalek = 150;

        public static readonly string[] Allapotok = { Elerheto, Kolcsonozve, Szervizben };

        public static readonly string[] Kategoriak =
            { "Laptop", "Telefon", "Tablet", "Kamera", "Projektor", "TV", "Drón", "Okosóra", "Kiegészítő" };
    }
}
