using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PCBuilder.Data;
using PCBuilder.Models;

namespace PCBuilder.Services;

public sealed partial class CartService(PcBuilderContext context)
{
    private readonly PcBuilderContext db = context;
    private const string Active = "Krepšelis";
    private const string Changed = "Krepšelis arba kainos pasikeitė. Atnaujinkite krepšelį.";

    private async Task<Order?> FindAsync(int buyer, CancellationToken token)
    {
        var carts = await db.Orders.Where(x => x.BuyerId == buyer && x.Status == Active)
            .Take(2).ToListAsync(token);
        if (carts.Count > 1)
            throw new CartConflict("Paskyrai rasti keli krepšeliai. Kreipkitės į administratorių.");
        return carts.SingleOrDefault();
    }

    private async Task LockBuyerAsync(int buyer, CancellationToken token)
    {
        var accounts = await db.Accounts
            .FromSqlInterpolated($"SELECT * FROM `Paskyra` WHERE `Id` = {buyer} FOR UPDATE")
            .AsNoTracking().ToListAsync(token);
        if (accounts.Count != 1 || accounts[0].IsBlocked || accounts[0].Role != "Pirkėjas")
            throw new CartConflict("Pirkėjo paskyra nepasiekiama.");
    }

    public async Task<Dictionary<int, int>> QuantitiesAsync(int buyer, CancellationToken token)
    {
        var parts = db.OrderParts.AsNoTracking()
            .Where(x => x.Order.BuyerId == buyer && x.Order.Status == Active)
            .Select(x => new { x.PartId, x.Quantity });
        var builds = from line in db.OrderConfigurations.AsNoTracking()
                     join part in db.ConfigurationParts on line.ConfigurationId equals part.ConfigurationId
                     where line.Order.BuyerId == buyer && line.Order.Status == Active
                     select new { part.PartId, Quantity = line.Quantity * part.Quantity };
        var rows = await parts.Concat(builds).ToListAsync(token);
        return rows.GroupBy(x => x.PartId).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));
    }

    public async Task<CartSnapshot> ReadAsync(int buyer, CancellationToken token)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, token);
        var snapshot = await SnapshotAsync(await FindAsync(buyer, token), token);
        await tx.CommitAsync(token);
        return snapshot;
    }

    private async Task<CartSnapshot> SnapshotAsync(Order? cart, CancellationToken token)
    {
        var lines = new List<CartLine>();
        if (cart != null)
        {
            var parts = await db.OrderParts.AsNoTracking().Where(x => x.OrderId == cart.Id)
                .OrderBy(x => x.Id).ToListAsync(token);
            foreach (var part in parts)
                lines.Add(new(part.Id, "part", part.PartId, part.Quantity,
                    await GetCartPartAsync(part.PartId, part.Quantity, token)));

            var builds = await db.OrderConfigurations.AsNoTracking().Where(x => x.OrderId == cart.Id)
                .OrderBy(x => x.Id).ToListAsync(token);
            foreach (var build in builds)
            {
                var owned = await db.Configurations.AnyAsync(x => x.Id == build.ConfigurationId &&
                    EF.Property<int>(x, "OwnerId") == cart.BuyerId, token);
                var quote = owned ? await GetCartConfigurationAsync(build.ConfigurationId, build.Quantity, token) : null;
                lines.Add(new(build.Id, "configuration", build.ConfigurationId, build.Quantity, quote));
            }
        }

        var sum = lines.Sum(x => x.Quote?.ProductSum ?? 0m);
        var discount = lines.Sum(x => x.Quote?.Discount ?? 0m);
        var version = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(
            new { cartId = cart?.Id, lines })));
        return new(cart?.Id, lines, sum, discount,
            lines.Any(x => x.Quote == null) ? null : sum - discount, version);
    }

    private async Task<Dictionary<int, int>> CheckStockAsync(int buyer, CancellationToken token)
    {
        var quantities = await QuantitiesAsync(buyer, token);
        var ids = quantities.Keys.ToArray();
        var parts = await db.ComputerParts.AsNoTracking()
            .Where(x => System.Linq.Enumerable.Contains<int>(EF.Constant(ids), x.Id))
            .Select(x => new { x.Id, x.Stock, x.Name }).ToListAsync(token);
        if (parts.Count != ids.Length) throw new CartConflict("Kompiuterio dalis nerasta.");
        foreach (var part in parts)
        {
            var requiredQuantity = quantities[part.Id];
            if (requiredQuantity > part.Stock)
                throw new CartConflict($"„{part.Name}“ likutis – {part.Stock} vnt. Su komplektacijomis reikia {requiredQuantity} vnt.");
        }
        return quantities;
    }

    private async Task<CartSnapshot> RecalculateAsync(Order cart, CancellationToken token)
    {
        await db.SaveChangesAsync(token);
        var snapshot = await SnapshotAsync(cart, token);
        cart.ProductSum = (double)snapshot.ProductSum;
        cart.Discount = (double)snapshot.Discount;
        await db.SaveChangesAsync(token);
        return snapshot;
    }

    public async Task<CartAddition> AddAsync(int buyer, CreateOrderItemRequest item, CancellationToken token)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        await LockBuyerAsync(buyer, token);
        var cart = await FindAsync(buyer, token);
        if (cart == null)
        {
            cart = new Order { BuyerId = buyer, Status = Active, CreatedAt = DateTime.UtcNow };
            db.Orders.Add(cart);
            await db.SaveChangesAsync(token);
        }

        if (item.Type == "part")
        {
            var lines = await db.OrderParts.Where(x => x.OrderId == cart.Id && x.PartId == item.Id)
                .ToListAsync(token);
            var current = lines.Sum(x => x.Quantity);
            var quote = await GetCartPartAsync(item.Id, item.Quantity, token)
                ?? throw new CartConflict("Prekė neparduodama arba nerasta.");
            var limit = Math.Min(100, quote.StockQuantity ?? 0);
            if (item.Quantity > limit - current)
                throw new CartConflict(current >= limit
                    ? "Daugiau šios prekės įdėti negalima."
                    : $"Galite įdėti dar {limit - current} vnt.");
            if (lines.Count == 0)
                db.OrderParts.Add(new OrderPart { OrderId = cart.Id, PartId = item.Id, Quantity = item.Quantity });
            else
            {
                lines[0].Quantity = current + item.Quantity;
                db.OrderParts.RemoveRange(lines.Skip(1));
            }
        }
        else
        {
            var option = (await ConfigurationOptionsAsync(buyer, token, item.Id)).SingleOrDefault()
                ?? throw new CartConflict("Komplektacija nepasiekiama.");
            if (option.Reason != null) throw new CartConflict(option.Reason);
            if (item.Quantity > option.Available)
                throw new CartConflict($"Galite pridėti dar {option.Available} vnt.");
            var lines = await db.OrderConfigurations.Where(x => x.OrderId == cart.Id && x.ConfigurationId == item.Id)
                .ToListAsync(token);
            var total = lines.Sum(x => x.Quantity) + item.Quantity;
            if (total > 100) throw new CartConflict("Leidžiama iki 100 komplektacijų.");
            if (lines.Count == 0)
                db.OrderConfigurations.Add(new OrderConfiguration { OrderId = cart.Id, ConfigurationId = item.Id, Quantity = total });
            else
            {
                lines[0].Quantity = total;
                db.OrderConfigurations.RemoveRange(lines.Skip(1));
            }
        }

        var result = await RecalculateAsync(cart, token);
        var quantities = await CheckStockAsync(buyer, token);
        var added = result.Lines.Single(x => x.Type == item.Type && x.Id == item.Id);
        var count = item.Type == "part" ? quantities[item.Id] : added.Quantity;
        await tx.CommitAsync(token);
        return new CartAddition(count, added.Quote?.StockQuantity);
    }

    public async Task<CartSnapshot> RemoveAsync(int buyer, string type, int lineId, string version, CancellationToken token)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        await LockBuyerAsync(buyer, token);
        var cart = await FindAsync(buyer, token) ?? throw new CartConflict(Changed);
        var snapshot = await SnapshotAsync(cart, token);
        if (snapshot.Version != version) throw new CartConflict(Changed);
        if (type == "part")
        {
            var line = await db.OrderParts.SingleOrDefaultAsync(x => x.OrderId == cart.Id && x.Id == lineId, token);
            if (line == null) throw new CartConflict(Changed);
            db.OrderParts.Remove(line);
        }
        else if (type == "configuration")
        {
            var line = await db.OrderConfigurations.SingleOrDefaultAsync(x => x.OrderId == cart.Id && x.Id == lineId, token);
            if (line == null) throw new CartConflict(Changed);
            db.OrderConfigurations.Remove(line);
        }
        else throw new CartConflict(Changed);

        var result = await RecalculateAsync(cart, token);
        await tx.CommitAsync(token);
        return result;
    }

    public async Task<int> CheckoutAsync(int buyer, CartCheckoutRequest input, CancellationToken token)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        await LockBuyerAsync(buyer, token);
        var cart = await FindAsync(buyer, token) ?? throw new CartConflict(Changed);
        var snapshot = await SnapshotAsync(cart, token);
        if (cart.Id != input.CartId || snapshot.Version != input.Version || snapshot.Lines.Count == 0)
            throw new CartConflict(Changed);
        if (snapshot.Total is null || snapshot.Lines.Any(x => x.Quote!.UnitPrice <= 0))
            throw new CartConflict("Krepšelyje yra nebeparduodamų prekių.");
        foreach (var group in snapshot.Lines.GroupBy(x => (x.Type, x.Id)))
        {
            var quantity = group.Sum(x => x.Quantity);
            if (quantity is < 1 or > 100 || quantity > (group.First().Quote!.StockQuantity ?? 100))
                throw new CartConflict("Nepakanka likučio arba viršytas kiekio limitas.");
        }

        await CheckStockAsync(buyer, token);
        cart.CreatedAt = DateTime.UtcNow;
        cart.ProductSum = (double)snapshot.ProductSum;
        cart.Discount = (double)snapshot.Discount;
        cart.Status = "Nesumokėtas";
        await db.SaveChangesAsync(token);
        await tx.CommitAsync(token);
        return cart.Id;
    }
}
