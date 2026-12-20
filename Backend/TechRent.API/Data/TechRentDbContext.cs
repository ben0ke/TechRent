using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TechRent.API.Models;

namespace TechRent.API.Data
{
    public class TechRentDbContext : DbContext
    {
        public TechRentDbContext(DbContextOptions<TechRentDbContext> options) : base(options) { }

        public DbSet<Device> Devices => Set<Device>();
        public DbSet<User> Users => Set<User>();
        public DbSet<Rental> Rentals => Set<Rental>();
        public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();
        public DbSet<Reservation> Reservations => Set<Reservation>();
        public DbSet<NaploBejegyzes> Naplo => Set<NaploBejegyzes>();

        // a naplóbejegyzés a következő SaveChanges-szel együtt íródik ki, ugyanabban a tranzakcióban
        public void Naploz(int? userId, string nev, string muvelet, string leiras) =>
            Naplo.Add(new NaploBejegyzes { Idopont = DateTime.UtcNow, UserId = userId, Nev = nev, Muvelet = muvelet, Leiras = leiras });

        public void Naploz(ClaimsPrincipal p, string muvelet, string leiras) =>
            Naploz(int.TryParse(p.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null,
                p.Identity?.Name ?? string.Empty, muvelet, leiras);

        protected override void OnModelCreating(ModelBuilder mb)
        {
            mb.Entity<Device>(e =>
            {
                e.ToTable("devices");
                e.Property(d => d.Megnevezes).HasMaxLength(100).IsRequired();
                e.Property(d => d.Kategoria).HasMaxLength(50).IsRequired();
                // konkurenciajelző: ha az állapot közben megváltozott (pl. kikölcsönözték), a módosítás/törlés nem íródik felül
                e.Property(d => d.Allapot).HasMaxLength(20).IsRequired().IsConcurrencyToken();
            });

            mb.Entity<User>(e =>
            {
                e.ToTable("users");
                e.Property(u => u.Nev).HasMaxLength(100).IsRequired();
                e.Property(u => u.Email).HasMaxLength(100).IsRequired();
                e.HasIndex(u => u.Email).IsUnique();
                e.Property(u => u.JelszoHash).HasMaxLength(255).IsRequired();
                e.Property(u => u.Jogosultsag).HasMaxLength(20).IsRequired();
                e.Property(u => u.JelszoTokenHash).HasMaxLength(64);
                e.HasIndex(u => u.JelszoTokenHash);
            });

            mb.Entity<Rental>(e =>
            {
                e.ToTable("rentals");
                e.HasOne(r => r.Device).WithMany(d => d.Rentals).HasForeignKey(r => r.DeviceId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(r => r.User).WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Restrict);
                e.Property(r => r.FizetesiMod).HasMaxLength(20).IsRequired();
                e.Property(r => r.FizetesiAdat).HasMaxLength(60).IsRequired();
            });

            mb.Entity<Reservation>(e =>
            {
                e.ToTable("reservations");
                e.HasOne(r => r.Device).WithMany().HasForeignKey(r => r.DeviceId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(r => r.User).WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
                e.HasIndex(r => new { r.DeviceId, r.VegDatum });
            });

            mb.Entity<NaploBejegyzes>(e =>
            {
                e.ToTable("naplo");
                e.Property(n => n.Nev).HasMaxLength(100).IsRequired();
                e.Property(n => n.Muvelet).HasMaxLength(40).IsRequired();
                e.Property(n => n.Leiras).HasMaxLength(300).IsRequired();
                e.HasIndex(n => n.Idopont);
            });

            mb.Entity<PaymentMethod>(e =>
            {
                e.ToTable("payment_methods");
                e.Property(p => p.Birtokos).HasMaxLength(100).IsRequired();
                e.Property(p => p.Marka).HasMaxLength(20).IsRequired();
                e.Property(p => p.Utolso4).HasMaxLength(4).IsRequired();
                e.Property(p => p.Lejarat).HasMaxLength(5).IsRequired();
                e.HasOne(p => p.User).WithMany().HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
