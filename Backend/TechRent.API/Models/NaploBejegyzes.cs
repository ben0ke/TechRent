namespace TechRent.API.Models
{
    public class NaploBejegyzes
    {
        public int Id { get; set; }
        public DateTime Idopont { get; set; }
        public int? UserId { get; set; }
        public string Nev { get; set; } = string.Empty;
        public string Muvelet { get; set; } = string.Empty;
        public string Leiras { get; set; } = string.Empty;
    }
}
