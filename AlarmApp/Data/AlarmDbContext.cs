// Data/AlarmDbContext.cs
using AlarmApp.Models;
using Microsoft.EntityFrameworkCore;

namespace AlarmApp.Data;

public class AlarmDbContext : DbContext
{
    public DbSet<Alarm> Alarms { get; set; }

    public AlarmDbContext(DbContextOptions<AlarmDbContext> options) : base(options)
    {
        Database.EnsureCreated(); // Создать базу при первом запуске
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Alarm>().ToTable("Alarms");
    }
}
