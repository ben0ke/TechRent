namespace TechRent.API.Models
{
    // Mentett bankkártya. A teljes kártyaszámot és a CVC-t soha nem tároljuk, csak a márkát és az utolsó 4 számjegyet.
    public class PaymentMethod
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string Birtokos { get; set; } = string.Empty;
        public string Marka { get; set; } = string.Empty;
        public string Utolso4 { get; set; } = string.Empty;
        public string Lejarat { get; set; } = string.Empty; // HH/ÉÉ

        public User? User { get; set; }
    }
}
