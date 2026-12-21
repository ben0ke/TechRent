namespace TechRent.API.Models
{
    public class Rental
    {
        public int Id { get; set; }
        public int DeviceId { get; set; }
        public int UserId { get; set; }
        public DateTime KezdoDatum { get; set; }
        public DateTime? VegDatum { get; set; }

        public int Napok { get; set; } = 1;
        public int Osszeg { get; set; }
        public string FizetesiMod { get; set; } = Konstansok.Atutalas;
        public string FizetesiAdat { get; set; } = string.Empty;
        public bool Fizetve { get; set; }

        public int KesedelmiDij { get; set; }
        public bool KesedelmiFizetve { get; set; }
        public bool EmlekeztetoKuldve { get; set; }
        public string? OnlineFizetesId { get; set; }

        public Device? Device { get; set; }
        public User? User { get; set; }

        public DateTime Hatarido => KezdoDatum.AddDays(Napok);

        public int KesoNapok(DateTime meddig) =>
            Math.Max(0, (int)Math.Ceiling((meddig - Hatarido).TotalDays));

        public int AktualisKesedelmiDij(DateTime most) =>
            VegDatum != null ? KesedelmiDij
                : (int)Math.Min(int.MaxValue, (long)(Osszeg / Napok) * KesoNapok(most) * Konstansok.KesedelmiSzazalek / 100);

        public int OnlineFizetheto() =>
            (int)Math.Min(int.MaxValue, (long)(Fizetve ? 0 : Osszeg) + (VegDatum != null && !KesedelmiFizetve ? KesedelmiDij : 0));

        public int Fizetendo(DateTime most)
        {
            var kes = AktualisKesedelmiDij(most);
            return (int)Math.Min(int.MaxValue, (long)(Fizetve ? 0 : Osszeg) + (KesedelmiFizetve ? 0 : kes));
        }
    }
}
