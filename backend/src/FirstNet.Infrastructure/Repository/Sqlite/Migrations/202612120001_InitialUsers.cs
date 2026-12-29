using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace FirstNet.Infrastructure.Repository.Sqlite.Migrations;

[DbContext(typeof(FirstNetDbContext))]
[Migration("202612120001_InitialUsers")]
public sealed class InitialUsers : Migration
{
    protected override void BuildTargetModel(ModelBuilder modelBuilder)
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
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable("Users", columns: table => new
        {
            Id = table.Column<Guid>(type: "TEXT", nullable: false),
            Username = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
            PasswordHash = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
            Role = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false)
        }, constraints: table => table.PrimaryKey("PK_Users", user => user.Id));
        migrationBuilder.CreateIndex("IX_Users_Username", "Users", "Username", unique: true);
    }
    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("Users");
}
