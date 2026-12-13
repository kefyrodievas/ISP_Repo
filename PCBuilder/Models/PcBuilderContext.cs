using Microsoft.EntityFrameworkCore;
using PCBuilder.Models;

namespace PCBuilder.Data;

public class PcBuilderContext(DbContextOptions<PcBuilderContext> options) : DbContext(options)
{
    public DbSet<ComputerPart> ComputerParts => Set<ComputerPart>();
    public DbSet<Price> Prices => Set<Price>();
    public DbSet<Promotion> Promotions => Set<Promotion>();
    public DbSet<ConnectorType> ConnectorTypes => Set<ConnectorType>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<AccountBlock> AccountBlocks => Set<AccountBlock>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<Configuration> Configurations => Set<Configuration>();
    public DbSet<ConfigurationPart> ConfigurationParts => Set<ConfigurationPart>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderPart> OrderParts => Set<OrderPart>();
    public DbSet<OrderConfiguration> OrderConfigurations => Set<OrderConfiguration>();
    public DbSet<PhysicalConnector> PhysicalConnectors => Set<PhysicalConnector>();
    public DbSet<Standard> Standards => Set<Standard>();
    public DbSet<ConnectorTypeStandard> ConnectorTypeStandards => Set<ConnectorTypeStandard>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Address>(entity =>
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

        modelBuilder.Entity<Configuration>(entity =>
        {
            entity.ToTable("Komplektacija");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("Id");
            entity.Property(x => x.Name).HasColumnName("Pavadinimas");
            entity.Property(x => x.Description).HasColumnName("Aprasymas");
            entity.Property(x => x.Price).HasColumnName("Kaina");
            entity.Property(x => x.AccountId).HasColumnName("FK_Paskyra");
        });

        modelBuilder.Entity<ConfigurationPart>(entity =>
        {
            entity.ToTable("Komplektacijos_dalis");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("Id");
            entity.Property(x => x.Quantity).HasColumnName("Kiekis");
            entity.Property(x => x.PartId).HasColumnName("FK_Kompiuterio_dalis");
            entity.Property(x => x.ConfigurationId).HasColumnName("FK_Komplektacija");
        });

        modelBuilder.Entity<Order>(entity =>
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

        modelBuilder.Entity<OrderPart>(entity =>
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

        modelBuilder.Entity<OrderConfiguration>(entity =>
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
