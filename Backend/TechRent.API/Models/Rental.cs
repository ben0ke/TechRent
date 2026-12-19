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
        public bool Fizetve { get; set; }

        public Device? Device { get; set; }
        public User? User { get; set; }
    }
}
