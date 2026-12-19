namespace TechRent.API.Models
{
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
