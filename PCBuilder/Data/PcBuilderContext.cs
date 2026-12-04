using Microsoft.EntityFrameworkCore;
using PCBuilder.Models.Db;

namespace PCBuilder.Data;

public class PcBuilderContext(DbContextOptions<PcBuilderContext> options) : DbContext(options)
{
    public DbSet<KompiuterioDalis> KompiuterioDalys => Set<KompiuterioDalis>();
    public DbSet<Kaina> Kainos => Set<Kaina>();
    public DbSet<Akcija> Akcijos => Set<Akcija>();
    public DbSet<JungtiesTipas> JungtiesTipai => Set<JungtiesTipas>();
    public DbSet<Paskyra> Paskyros => Set<Paskyra>();
    public DbSet<Blokavimas> Blokavimai => Set<Blokavimas>();
    public DbSet<Atsiliepimas> Atsiliepimai => Set<Atsiliepimas>();
}
