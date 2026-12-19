using DreamCore.Models;
using Microsoft.EntityFrameworkCore;

namespace DreamCore.Data;

public class AppDbContext : DbContext
{
    public DbSet<UserData> Users { get; private set; }
    public DbSet<LocalAccount> LocalAccounts { get; private set; }

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<LocalAccount>()
            .HasIndex(x => x.Username)
            .IsUnique();
        modelBuilder.Entity<LocalAccount>()
            .HasOne(x => x.UserData)
            .WithMany()
            .HasForeignKey(x => x.UserId);
    }
}
