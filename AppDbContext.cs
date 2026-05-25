using Microsoft.EntityFrameworkCore;
using CarServiceARM.Models;

namespace CarServiceARM;

public class AppDbContext : DbContext
{
    public DbSet<User> Users { get; set; }
    public DbSet<Client> Clients { get; set; }
    public DbSet<SparePart> SpareParts { get; set; }
    public DbSet<Order> Orders { get; set; }
    public DbSet<OrderPart> OrderParts { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // пароль постгрес
        optionsBuilder.UseNpgsql("Host=localhost;Port=5432;Database=car_service_arm_db;Username=postgres;Password=123");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<OrderPart>()
            .HasOne(op => op.SparePart)
            .WithMany()
            .HasForeignKey(op => op.SparePartId);
    }
}