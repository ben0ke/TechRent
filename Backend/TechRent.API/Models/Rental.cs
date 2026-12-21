namespace TechRent.API.Models
{
    public class Rental
    {
        public int Id { get; set; }
        public int DeviceId { get; set; }
        public int UserId { get; set; }
        public DateTime KezdoDatum { get; set; }
        public DateTime? VegDatum { get; set; } // null = még nincs visszahozva

        public int Napok { get; set; } = 1;          // ennyi napra kérte, a határidő KezdoDatum + Napok
        public int Osszeg { get; set; }              // NapiDij * Napok, a kölcsönzés pillanatában
        public string FizetesiMod { get; set; } = Konstansok.Atutalas;
        public string FizetesiAdat { get; set; } = string.Empty; // pl. "Visa •••• 4242"
        public bool Fizetve { get; set; }            // az alapdíj ki van-e fizetve

        public int KesedelmiDij { get; set; }        // visszahozáskor számoljuk ki
        public bool KesedelmiFizetve { get; set; }
        public bool EmlekeztetoKuldve { get; set; }
        public string? OnlineFizetesId { get; set; } // az utoljára feldolgozott Stripe fizetés, hogy kétszer ne számoljuk el

        public Device? Device { get; set; }
        public User? User { get; set; }

        public DateTime Hatarido => KezdoDatum.AddDays(Napok);

        // megkezdett késési napok száma az adott időpontig
        public int KesoNapok(DateTime meddig) =>
            Math.Max(0, (int)Math.Ceiling((meddig - Hatarido).TotalDays));

        // lezárt kölcsönzésnél a rögzített díj, aktívnál a mostanáig gyűlt díj
        public int AktualisKesedelmiDij(DateTime most) =>
            VegDatum != null ? KesedelmiDij
                : (int)Math.Min(int.MaxValue, (long)(Osszeg / Napok) * KesoNapok(most) * Konstansok.KesedelmiSzazalek / 100);

        // online most ennyit lehet kifizetni: a késedelmi díjat csak visszahozás után, amikor már végleges
        public int OnlineFizetheto() =>
            (int)Math.Min(int.MaxValue, (long)(Fizetve ? 0 : Osszeg) + (VegDatum != null && !KesedelmiFizetve ? KesedelmiDij : 0));

        public int Fizetendo(DateTime most)
        {
            var kes = AktualisKesedelmiDij(most);
            return (int)Math.Min(int.MaxValue, (long)(Fizetve ? 0 : Osszeg) + (KesedelmiFizetve ? 0 : kes));
        }
    }
}
