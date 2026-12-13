using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PCBuilder.Data;
using PCBuilder.Models;

namespace PCBuilder.Controllers;

public record NewComponent(
    string Name,
    string Description,
    string Manufacturer,
    string Model,
    string Category,
    DateTime PublishedAt,
    double Price,
    string? Image,
    int Stock,
    double Width,
    double Length,
    double Depth,
    double Weight,
    int AccountId);

public record UpdateComponent(
string Name,
string Description,
string Manufacturer,
string Model,
string Category,
double Price,
int Stock,
double Width,
double Length,
double Depth,
double Weight);

public record NewConnectorLink(int id, int count);

[ApiController]
[Route("/api/component")]
public class ComponentController(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    PcBuilderContext db,
    ILogger<OrdersController> logger): ControllerBase
{
    [HttpGet("components")]
    public async Task<IActionResult> GetParts([FromQuery] ComponentQuery q)
    {
        var error = ComponentFilters.Validate(q);

        if(error != null)
        {
            return BadRequest(error);
            // return Error(400, error);
        }

        var parts = ComponentFilters.Sort(
            ComponentFilters.Apply(
                await LoadComponents(q.Phrase), q),
            q.Sort).ToList();

        var size = ComponentFilters.PageSizes.Contains(q.PageSize) ? 
            q.PageSize :
            ComponentFilters.PageSizes[0];
        
        var pageCount = Math.Max(1, (int)Math.Ceiling(parts.Count / (double)size));
        var page = Math.Clamp(q.Page, 1, pageCount);
    
        return Ok(new
        {
            Items = parts.Skip((page - 1) * size).Take(size),
            Total = parts.Count,
            Page = page,
            PageSize = size,
            PageCount = pageCount
        });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetPart(int id)
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        var part = await db.ComputerParts.AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Description,
                p.Manufacturer,
                p.Model,
                p.Weight,
                p.Width,
                p.Length,
                p.Depth,
                p.Stock,
                p.Category,
                p.Rating,
                p.AccountId,
                Price = p.Prices
                    .OrderByDescending(k => k.SetAt).ThenByDescending(k => k.Id)
                    .Select(k => (double?)k.Amount).FirstOrDefault(),
                Discount = p.Promotions
                    .Where(a => a.StartDate < tomorrow && a.EndDate >= today)
                    .Max(a => (double?)a.Percent),
                Images = p.Photos
                    .OrderBy(n => n.Position)
                    .Select(n => new { n.Id, n.Url, n.Name }).ToList(),
                Connectors = p.Connectors
                    .OrderBy(c => c.Id)
                    .Select(c => new { c.Id, c.ConnectorType.Name, c.Quantity, c.ConnectorType.Standards}).ToList(),
                Reviews = p.Reviews
                    .Where(r => r.Status == ReviewStatus.Active || r.Status == ReviewStatus.Edited)
                    .OrderByDescending(r => r.PublishedAt)
                    .Select(r => new
                    {
                        r.Id,
                        Author = r.Account.Username,
                        r.Text,
                        r.Rating,
                        r.PublishedAt,
                        r.EditedAt,
                        r.Status
                    }).ToList()
            })
            .AsSplitQuery()
            .FirstOrDefaultAsync();

        if (part == null)
        {
            return NotFound("Kompiuterio dalis nerasta");
            // return Error(404, "Kompiuterio dalis nerasta");
        }

        return Ok(new
        {
            part.Id,
            part.Name,
            part.Description,
            part.Manufacturer,
            part.Model,
            part.Weight,
            part.Width,
            part.Length,
            part.Depth,
            part.Stock,
            part.Category,
            part.Rating,
            part.Price,
            part.Discount,
            part.Images,
            part.Connectors,
            part.Reviews,
            part.AccountId
        });
    }

    [HttpGet("filters")]
    public async Task<IActionResult> GetFilters([FromQuery] ComponentQuery q)
    {
        var error = ComponentFilters.Validate(q);

        if (error != null)
        {
            return BadRequest(error);
        }

        var all = await LoadComponents(q.Phrase);
        var hasCategory = !string.IsNullOrWhiteSpace(q.Category);
        var inCategory = hasCategory ? all.Where(p => p.Category == q.Category).ToList() : all;
        var newSince = DateTime.Now.AddDays(-ComponentFilters.NewItemDays);

        IEnumerable<Component> Without(FilterSection section) => ComponentFilters.Apply(all, q, section).ToList();

        var forCategories = Without(FilterSection.Category);
        var forStock = Without(FilterSection.Stock);
        var forRating = Without(FilterSection.Rating);
        var prices = inCategory.Select(p => p.FinalPrice).OfType<double>().ToList();

        // Selected values stay visible even when the current category has none of them.
        return Ok(new
        {
            Categories = PartCategory.All.Select(c => new
            {
                Value = c,
                Count = forCategories.Count(p => p.Category == c)
            }),
            Manufacturers = ComponentFilters.Count(
                    inCategory.Select(p => p.Manufacturer).Concat(q.Manufacturer),
                    Without(FilterSection.Manufacturer).Select(p => p.Manufacturer))
                .Select(v => new { Value = v.Key, Count = v.Value }),
            Connectors = ComponentFilters.Count(
                    inCategory.SelectMany(p => p.Connectors).Concat(q.Connector),
                    Without(FilterSection.Connector).SelectMany(p => p.Connectors))
                .Select(v => new { Value = v.Key, Count = v.Value }),
            Ratings = new[] { 4, 3, 2, 1 }.Select(r => new
            {
                Value = r,
                Count = forRating.Count(p => p.Rating >= r)
            }),
            InStock = forStock.Count(p => p.Stock > 0),
            All = forStock.Count(),
            OnSale = Without(FilterSection.Sale).Count(p => p.SalePrice != null),
            NewItems = Without(FilterSection.New).Count(p => p.PublishedAt >= newSince),
            Price = prices.Count == 0
                ? null
                : new { Min = Math.Floor(prices.Min()), Max = Math.Ceiling(prices.Max()) },
            Dimensions = hasCategory && ComponentFilters.CategoriesWithDimensions.Contains(q.Category) && inCategory.Count > 0
                ? new
                {
                    MaxWidth = Math.Ceiling(inCategory.Max(p => p.Width)),
                    MaxLength = Math.Ceiling(inCategory.Max(p => p.Length)),
                    MaxDepth = Math.Ceiling(inCategory.Max(p => p.Depth)),
                    MinWeight = Math.Floor(inCategory.Min(p => p.Weight) * 10) / 10,
                    MaxWeight = Math.Ceiling(inCategory.Max(p => p.Weight) * 10) / 10
                }
                : null
        });
    }


    private async Task<List<Component>> LoadComponents(string? phraseText)
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);
        var query = db.ComputerParts.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(phraseText))
        {
            var phrase = phraseText.Trim();
            query = query.Where(p =>
                p.Name.Contains(phrase) ||
                p.Manufacturer.Contains(phrase) ||
                p.Model.Contains(phrase));
        }

        var rows = await query
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Description,
                p.Manufacturer,
                p.Model,
                p.Category,
                p.Rating,
                p.PublishedAt,
                p.Stock,
                p.Width,
                p.Length,
                p.Depth,
                p.AccountId,
                p.Weight,
                ReviewCount = p.Reviews.Count(r =>
                    r.Status == ReviewStatus.Active || r.Status == ReviewStatus.Edited),
                Price = p.Prices
                    .OrderByDescending(k => k.SetAt).ThenByDescending(k => k.Id)
                    .Select(k => (double?)k.Amount).FirstOrDefault(),
                Discount = p.Promotions
                    .Where(a => a.StartDate < tomorrow && a.EndDate >= today)
                    .Max(a => (double?)a.Percent),
                Image = p.Photos
                    .OrderBy(n => n.Position)
                    .Select(n => n.Url).FirstOrDefault(),
                Connectors = p.Connectors.Select(c => c.ConnectorType.Name).ToList()
            })
            .Where(p => p.AccountId == SellerAccountId)
            .AsSplitQuery()
            .ToListAsync();

        return rows
            .Select(p => new Component(
                p.Id,
                p.Name,
                p.Description,
                p.Manufacturer,
                p.Model,
                p.Category,
                p.Rating,
                p.ReviewCount,
                p.PublishedAt,
                p.Price,
                p.Discount,
                CalculateSalePrice(p.Price, p.Discount),
                p.Image,
                p.Stock,
                p.Width,
                p.Length,
                p.Depth,
                p.Weight,
                p.Connectors.Distinct().ToList(),
                p.AccountId))
            .ToList();
    }
    private static double? CalculateSalePrice(double? price, double? discount) =>
        price == null || discount == null ? null : Math.Round(price.Value * (1 - discount.Value / 100), 2);
    private int SellerAccountId => int.Parse(
        User.FindFirstValue(ClaimTypes.NameIdentifier)!,
        CultureInfo.InvariantCulture);

    [Authorize(Roles = "Pardavėjas")]
    [HttpPost("new")]
    public async Task<IActionResult> AddComponent([FromBody]NewComponent newComp)
    {
        var now = DateTime.Now;

        var comp = new ComputerPart
        {
            Name = newComp.Name,
            Description = newComp.Description,
            Manufacturer = newComp.Manufacturer,
            Model = newComp.Model,
            Weight = newComp.Weight,
            Width = newComp.Width,
            Length = newComp.Length,
            Depth = newComp.Depth,
            Stock = newComp.Stock,
            PublishedAt = now,
            Category = newComp.Category,
            Rating = 0,
            AccountId = SellerAccountId
        };

        db.ComputerParts.Add(comp);
        await db.SaveChangesAsync();
        var newPrice = new Price
        {
            ComputerPartId = comp.Id,
            Amount = newComp.Price,
            SetAt = now
        };

        db.Prices.Add(newPrice);



        await db.SaveChangesAsync();
        return Ok(new { message = "Dalis pridėta", partId = comp.Id });
    }

    //needs removal of prices and discounts first
    [Authorize(Roles = "Pardavėjas")]
    [HttpDelete("{id:int}/remove")]
    public async Task<IActionResult> DeleteComponent(int id)
    {
        var componentQuery = db.ComputerParts.AsNoTracking();

        var componentList = componentQuery.Select(p => new ComputerPart
        {Name = p.Name,
            Description = p.Description,
            Manufacturer = p.Manufacturer,
            Model = p.Model,
            Weight = p.Weight,
            Width = p.Width,
            Length = p.Length,
            Depth = p.Depth,
            Stock = p.Stock,
            PublishedAt = p.PublishedAt,
            Category = p.Category,
            Rating = p.Rating,
            AccountId = p.AccountId,
            Id = p.Id
            })
            .Where(l => l.Id == id 
            && l.AccountId == SellerAccountId
            ).ToList();


        if (componentList.Count == 0)
        {
            return NotFound("Kompiuterio dalis nerasta");
            // return Error(404, "Kompiuterio dalis nerasta");
        }

        var priceQuery =  db.Prices.AsNoTracking();
        var prices = priceQuery.Select(p => new Price
        {
            Id = p.Id,
            ComputerPartId = p.ComputerPartId,
            SetAt = p.SetAt,
            Amount = p.Amount
        })
        .Where(l => l.ComputerPartId == componentList[0].Id)
        .ToList();

        var discountQuery =  db.Promotions.AsNoTracking();
        var discounts = discountQuery.Select(p => new Promotion
        {
            Id = p.Id,
            ComputerPartId = p.ComputerPartId,
            StartDate = p.StartDate,
            EndDate = p.EndDate,
            Percent = p.Percent
        })
        .Where(l => l.ComputerPartId == componentList[0].Id)
        .ToList();

        var connectorQuery =  db.PhysicalConnectors.AsNoTracking();
        var connectors = connectorQuery.Select(p => new PhysicalConnector
        {
            Id = p.Id,
            ComputerPartId = p.ComputerPartId,
            ConnectorTypeId = p.ConnectorTypeId,
            Quantity = p.Quantity
        })
        .Where(l => l.ComputerPartId == componentList[0].Id)
        .ToList();
        
        foreach (var disc in discounts)
        {
            db.Promotions.Remove(disc);
        }
        foreach (var price in prices)
        {
            db.Prices.Remove(price);
        }
        foreach (var conn in connectors)
        {
            db.PhysicalConnectors.Remove(conn);
        }
        db.ComputerParts.Remove(componentList[0]);
        await db.SaveChangesAsync();

        return Ok(new { message = "Kompiuterio dalis ištrinta" });
    }

    [Authorize(Roles = "Pardavėjas")]
    [HttpGet("{partId:int}/connector/{connId:int}/delete")]
    public async Task<IActionResult> DeleteConnector(int partId, int connId)
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        var part = db.ComputerParts.AsNoTracking()
            .Where(p => p.Id == partId && p.AccountId == SellerAccountId)
            .Select(p => new
            {
                p.Id,
                p.AccountId,
                Connectors = p.Connectors
                    .OrderBy(c => c.Id)
                    .Select(c => new PhysicalConnector(){ 
                        Id = c.Id,
                        ConnectorTypeId = c.ConnectorTypeId,
                        Quantity = c.Quantity
                    }).Where(c => c.Id == connId)
                    .ToList(),
            }).ToList();

        if (part == null)
        {
            return NotFound("Kompiuterio dalis nerasta");
            // return Error(404, "Kompiuterio dalis nerasta");
        }



        foreach(var p in part)
        {
            if(p.Connectors == null)
            {
                return NotFound("Kompiuterio dalies jungtis nerasta");
            }
            foreach(var c in p.Connectors)
            {
                db.PhysicalConnectors.Remove(c);
            }
        }

        await db.SaveChangesAsync();

        return Ok(new
        { message =  "Jungtis ištrinta" });
    }

    [Authorize(Roles = "Pardavėjas")]
    [HttpPost("{partId:int}/connector/add")]
    public async Task<IActionResult> AddConnector(int partId, [FromBody]NewConnectorLink newConn)
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        var part = db.ComputerParts.AsNoTracking()
            .Where(p => p.Id == partId && p.AccountId == SellerAccountId)
            .Select(p => new
            {
                p.Id,
                p.AccountId
            }).ToList();

        if (part == null)
        {
            return NotFound("Kompiuterio dalis nerasta");
            // return Error(404, "Kompiuterio dalis nerasta");
        }

        db.PhysicalConnectors.Add(new PhysicalConnector()
        {
            ComputerPartId = partId,
            ConnectorTypeId = newConn.id,
            Quantity = newConn.count
        });

        await db.SaveChangesAsync();
        
        return Ok(new
        { message =  "Jungtis pridėta" });
    }

    [Authorize(Roles = "Pardavėjas")]
    [HttpPut("{id:int}/update")]
    public async Task<IActionResult> UpdateComponent(int id, [FromBody] UpdateComponent upd)
    {
        if (!PartCategory.All.Contains(upd.Category))
        {
            return BadRequest("Neteisinga kategorija");
        }

        // Tracked entity (no AsNoTracking) so EF only writes the columns that changed.
        var part = await db.ComputerParts
            .FirstOrDefaultAsync(p => p.Id == id && p.AccountId == SellerAccountId);

        if (part == null)
        {
            return NotFound("Kompiuterio dalis nerasta");
        }

        part.Name = upd.Name.Trim();
        part.Description = upd.Description.Trim();
        part.Manufacturer = upd.Manufacturer.Trim();
        part.Model = upd.Model.Trim();
        part.Category = upd.Category;
        part.Stock = upd.Stock;
        part.Width = upd.Width;
        part.Length = upd.Length;
        part.Depth = upd.Depth;
        part.Weight = upd.Weight;

        // Prices are history: the newest row is the current price.
        // Only add a row if the price actually changed.
        var newAmount = Math.Round(upd.Price, 2);
        var currentPrice = await db.Prices.AsNoTracking()
            .Where(k => k.ComputerPartId == id)
            .OrderByDescending(k => k.SetAt).ThenByDescending(k => k.Id)
            .Select(k => (double?)k.Amount)
            .FirstOrDefaultAsync();

        if (currentPrice != newAmount)
        {
            db.Prices.Add(new Price
            {
                ComputerPartId = part.Id,
                Amount = newAmount,
                SetAt = DateTime.Now
            });
        }

        await db.SaveChangesAsync();

        return Ok(new { message = "Dalis atnaujinta", partId = part.Id });
    }
    
}