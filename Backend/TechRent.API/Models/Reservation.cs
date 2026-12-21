namespace TechRent.API.Models
{
    public class Reservation
    {
        public int Id { get; set; }
        public int DeviceId { get; set; }
        public int UserId { get; set; }
        public DateTime KezdoDatum { get; set; }
        public DateTime VegDatum { get; set; }
        public DateTime Letrehozva { get; set; }

        public Device? Device { get; set; }
        public User? User { get; set; }
    }
}
