using Microsoft.EntityFrameworkCore;
using PCBuilder.Models.Db;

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
}
