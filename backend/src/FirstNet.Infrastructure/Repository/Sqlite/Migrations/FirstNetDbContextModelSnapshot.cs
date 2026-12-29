using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
namespace FirstNet.Infrastructure.Repository.Sqlite.Migrations;

[DbContext(typeof(FirstNetDbContext))]
public sealed class FirstNetDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder)
    {
        modelBuilder.HasAnnotation("ProductVersion", "11.0.1");
        var users = modelBuilder.Entity("FirstNet.Infrastructure.Repository.Sqlite.UserData");
        users.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("TEXT");
        users.Property<string>("Username").IsRequired().HasMaxLength(100).HasColumnType("TEXT");
        users.Property<string>("PasswordHash").IsRequired().HasMaxLength(500).HasColumnType("TEXT");
        users.Property<string>("Role").IsRequired().HasMaxLength(100).HasColumnType("TEXT");
        users.HasKey("Id");
        users.HasIndex("Username").IsUnique();
        users.ToTable("Users");
    }
}
