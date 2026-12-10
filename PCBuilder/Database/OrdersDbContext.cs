using Microsoft.EntityFrameworkCore;

namespace PCBuilder.Database;

public sealed class OrdersDbContext(DbContextOptions<OrdersDbContext> options) : DbContext(options)
{
    public DbSet<AccountEntity> Accounts => Set<AccountEntity>();
    public DbSet<AddressEntity> Addresses => Set<AddressEntity>();
    public DbSet<PartEntity> Parts => Set<PartEntity>();
    public DbSet<PartPriceEntity> PartPrices => Set<PartPriceEntity>();
    public DbSet<PromotionEntity> Promotions => Set<PromotionEntity>();
    public DbSet<ConfigurationEntity> Configurations => Set<ConfigurationEntity>();
    public DbSet<ConfigurationPartEntity> ConfigurationParts => Set<ConfigurationPartEntity>();
    public DbSet<OrderEntity> Orders => Set<OrderEntity>();
    public DbSet<OrderPartEntity> OrderParts => Set<OrderPartEntity>();
    public DbSet<OrderConfigurationEntity> OrderConfigurations => Set<OrderConfigurationEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AccountEntity>(entity =>
        {
            entity.ToTable("Paskyra");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("Id");
            entity.Property(x => x.Role).HasColumnName("Role");
            entity.Property(x => x.IsBlocked).HasColumnName("Uzblokuota");
            entity.Property(x => x.FirstName).HasColumnName("Vardas");
            entity.Property(x => x.LastName).HasColumnName("Pavarde");
            entity.Property(x => x.Email).HasColumnName("El_Pastas");
        });

        modelBuilder.Entity<AddressEntity>(entity =>
        {
            entity.ToTable("Adresas");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("Id");
            entity.Property(x => x.Country).HasColumnName("Salis");
            entity.Property(x => x.City).HasColumnName("Miestas");
            entity.Property(x => x.Street).HasColumnName("Gatve");
            entity.Property(x => x.HouseNumber).HasColumnName("Namo_numeris");
            entity.Property(x => x.ApartmentNumber).HasColumnName("Buto_numeris");
            entity.Property(x => x.PostalCode).HasColumnName("Pasto_kodas");
        });

        modelBuilder.Entity<PartEntity>(entity =>
        {
            entity.ToTable("Kompiuterio_dalis");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("Id");
            entity.Property(x => x.Name).HasColumnName("Pavadinimas");
            entity.Property(x => x.StockQuantity).HasColumnName("Sandelio_kiekis");
        });

        modelBuilder.Entity<PartPriceEntity>(entity =>
        {
            entity.ToTable("Kaina");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("Id");
            entity.Property(x => x.Price).HasColumnName("Kaina");
            entity.Property(x => x.SetAt).HasColumnName("Nustatymo_data");
            entity.Property(x => x.PartId).HasColumnName("FK_Kompiuterio_dalis");
        });

        modelBuilder.Entity<PromotionEntity>(entity =>
        {
            entity.ToTable("Akcija");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("Id");
            entity.Property(x => x.StartsAt).HasColumnName("Pradzios_data");
            entity.Property(x => x.EndsAt).HasColumnName("Pabaigos_data");
            entity.Property(x => x.Percent).HasColumnName("Procentai");
            entity.Property(x => x.PartId).HasColumnName("FK_Kompiuterio_dalis");
        });

        modelBuilder.Entity<ConfigurationEntity>(entity =>
        {
            entity.ToTable("Komplektacija");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("Id");
            entity.Property(x => x.Name).HasColumnName("Pavadinimas");
            entity.Property(x => x.Price).HasColumnName("Kaina");
        });

        modelBuilder.Entity<ConfigurationPartEntity>(entity =>
        {
            entity.ToTable("Komplektacijos_dalis");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("Id");
            entity.Property(x => x.Quantity).HasColumnName("Kiekis");
            entity.Property(x => x.PartId).HasColumnName("FK_Kompiuterio_dalis");
            entity.Property(x => x.ConfigurationId).HasColumnName("FK_Komplektacija");
        });

        modelBuilder.Entity<OrderEntity>(entity =>
        {
            entity.ToTable("Uzsakymas");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("Id");
            entity.Property(x => x.CreatedAt).HasColumnName("Sukurimo_data");
            entity.Property(x => x.PaidAt).HasColumnName("Apmokejimo_data");
            entity.Property(x => x.DeliveredAt).HasColumnName("Pristatymo_data");
            entity.Property(x => x.Status).HasColumnName("Busena");
            entity.Property(x => x.ProductSum).HasColumnName("Prekiu_suma");
            entity.Property(x => x.Discount).HasColumnName("Nuolaida");
            entity.Property(x => x.Bank).HasColumnName("Bankas");
            entity.Property(x => x.ShipmentCode).HasColumnName("Siuntos_kodas");
            entity.Property(x => x.BuyerId).HasColumnName("FK_Paskyra");
            entity.Property(x => x.AddressId).HasColumnName("FK_Adresas");
            entity.HasOne(x => x.Buyer).WithMany().HasForeignKey(x => x.BuyerId);
            entity.HasOne(x => x.Address).WithMany().HasForeignKey(x => x.AddressId);
        });

        modelBuilder.Entity<OrderPartEntity>(entity =>
        {
            entity.ToTable("Uzsakyta_dalis");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("Id");
            entity.Property(x => x.Quantity).HasColumnName("Kiekis");
            entity.Property(x => x.OrderId).HasColumnName("FK_Uzsakymas");
            entity.Property(x => x.PartId).HasColumnName("FK_Kompiuterio_dalis");
            entity.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId);
            entity.HasOne(x => x.Part).WithMany().HasForeignKey(x => x.PartId);
        });

        modelBuilder.Entity<OrderConfigurationEntity>(entity =>
        {
            entity.ToTable("Uzsakyta_komplektacija");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("Id");
            entity.Property(x => x.Quantity).HasColumnName("Kiekis");
            entity.Property(x => x.OrderId).HasColumnName("FK_Uzsakymas");
            entity.Property(x => x.ConfigurationId).HasColumnName("FK_Komplektacija");
            entity.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId);
            entity.HasOne(x => x.Configuration).WithMany().HasForeignKey(x => x.ConfigurationId);
        });
    }
}

public sealed class AccountEntity
{
    public int Id { get; set; }
    public string Role { get; set; } = null!;
    public bool IsBlocked { get; set; }
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string Email { get; set; } = null!;
}

public sealed class AddressEntity
{
    public int Id { get; set; }
    public string Country { get; set; } = null!;
    public string City { get; set; } = null!;
    public string Street { get; set; } = null!;
    public string? HouseNumber { get; set; }
    public string? ApartmentNumber { get; set; }
    public string PostalCode { get; set; } = null!;
}

public sealed class PartEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public int StockQuantity { get; set; }
}

public sealed class PartPriceEntity
{
    public int Id { get; set; }
    public double Price { get; set; }
    public DateTime SetAt { get; set; }
    public int PartId { get; set; }
}

public sealed class PromotionEntity
{
    public int Id { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public double Percent { get; set; }
    public int PartId { get; set; }
}

public sealed class ConfigurationEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public double Price { get; set; }
}

public sealed class ConfigurationPartEntity
{
    public int Id { get; set; }
    public int Quantity { get; set; }
    public int PartId { get; set; }
    public int ConfigurationId { get; set; }
}

public sealed class OrderEntity
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? PaidAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public string Status { get; set; } = null!;
    public double ProductSum { get; set; }
    public double Discount { get; set; }
    public string? Bank { get; set; }
    public string? ShipmentCode { get; set; }
    public int BuyerId { get; set; }
    public int? AddressId { get; set; }
    public AccountEntity Buyer { get; set; } = null!;
    public AddressEntity? Address { get; set; }
}

public sealed class OrderPartEntity
{
    public int Id { get; set; }
    public int Quantity { get; set; }
    public int OrderId { get; set; }
    public int PartId { get; set; }
    public OrderEntity Order { get; set; } = null!;
    public PartEntity Part { get; set; } = null!;
}

public sealed class OrderConfigurationEntity
{
    public int Id { get; set; }
    public int Quantity { get; set; }
    public int OrderId { get; set; }
    public int ConfigurationId { get; set; }
    public OrderEntity Order { get; set; } = null!;
    public ConfigurationEntity Configuration { get; set; } = null!;
}
