using Microsoft.EntityFrameworkCore;
namespace FirstNet.Infrastructure.Repository.Sqlite;

public sealed class FirstNetDbContext(DbContextOptions<FirstNetDbContext> options) : DbContext(options)
{
    public DbSet<UserData> Users => Set<UserData>();
    protected override void OnModelCreating(ModelBuilder modelBuilder) => ConfigureUsers(modelBuilder);

    internal static void ConfigureUsers(ModelBuilder modelBuilder)
    {
        var users = modelBuilder.Entity<UserData>();
        users.ToTable("Users");
        users.HasKey(user => user.Id);
        users.Property(user => user.Username).HasMaxLength(100).IsRequired();
        users.Property(user => user.PasswordHash).HasMaxLength(500).IsRequired();
        users.Property(user => user.Role).HasMaxLength(100).IsRequired();
        users.HasIndex(user => user.Username).IsUnique();
    }
}
