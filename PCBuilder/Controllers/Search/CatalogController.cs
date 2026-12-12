using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MySqlConnector;
using Microsoft.EntityFrameworkCore;
using PCBuilder.Data;
using PCBuilder.Models;

namespace PCBuilder.Controllers;

[Route("/api/catalog")]
public sealed class CatalogController(PcBuilderContext db, RatingController ratings) : ControllerBase, IActionFilter, IExceptionFilter
{

    private ObjectResult Error(int status, string message) =>
        StatusCode(status, new { message });

    [NonAction]
    public void OnActionExecuting(ActionExecutingContext context)
    {
        if (!context.ModelState.IsValid)
        {
            context.Result = Error(400, "Neteisingi užklausos duomenys");
        }
    }

    [NonAction]
    public void OnActionExecuted(ActionExecutedContext context)
    {
    }

    [NonAction]
    public void OnException(ExceptionContext context)
    {
        // EF wraps connection failures, so the MySQL error may be an inner exception.
        for (Exception? error = context.Exception; error != null; error = error.InnerException)
        {
            if (error is not MySqlException)
            {
                continue;
            }

            context.HttpContext.RequestServices
                .GetRequiredService<ILogger<CatalogController>>()
                .LogError(context.Exception, "Database error");

            context.Result = new ObjectResult(new { message = "Duomenų bazės klaida. Patikrinkite, ar duomenų bazė veikia." })
            {
                StatusCode = 503
            };
            context.ExceptionHandled = true;
            return;
        }
    }
    [HttpGet("parts")]
    public async Task<IActionResult> GetParts([FromQuery] CatalogQuery q)
    {
        var error = CatalogFilters.Validate(q);

        if (error != null)
        {
            return Error(400, error);
        }

        var parts = CatalogFilters.Sort(
            CatalogFilters.Apply(await LoadParts(q.Phrase), q),
            q.Sort).ToList();

        var size = CatalogFilters.PageSizes.Contains(q.PageSize) ? q.PageSize : CatalogFilters.PageSizes[0];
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

    [HttpGet("parts/{id:int}")]
    public async Task<IActionResult> GetPart(int id)
    {
        var now = DateTime.UtcNow;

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
                Price = p.Prices
                    .OrderByDescending(k => k.SetAt <= now)
                    .ThenByDescending(k => k.SetAt).ThenByDescending(k => k.Id)
                    .Select(k => (double?)k.Amount).FirstOrDefault(),
                Discount = p.Promotions
                    .Where(a => a.StartDate <= now && a.EndDate >= now)
                    .OrderByDescending(a => a.StartDate).ThenByDescending(a => a.Id)
                    .Select(a => (double?)a.Percent).FirstOrDefault(),
                Images = p.Photos
                    .OrderBy(n => n.Position)
                    .Select(n => new { n.Id, n.Url, n.Name }).ToList(),
                Connectors = p.Connectors
                    .OrderBy(c => c.Id)
                    .Select(c => new { c.Id, c.ConnectorType.Name, c.Quantity }).ToList(),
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
            return Error(404, "Kompiuterio dalis nerasta");
        }

        var ratingSummary = await ratings.RefreshAsync(id, part.Manufacturer, part.Model);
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
            Rating = ratingSummary.Average,
            RatingSummary = ratingSummary,
            part.Price,
            part.Discount,
            SalePrice = CalculateSalePrice(part.Price, part.Discount),
            part.Images,
            part.Connectors,
            part.Reviews
        });
    }

    [HttpGet("parts/{id:int}/price-history")]
    public async Task<IActionResult> GetPriceHistory(
        int id,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to)
    {
        if (from > to)
        {
            return Error(400, "Neteisingas laikotarpis");
        }

        var name = await db.ComputerParts
            .Where(p => p.Id == id)
            .Select(p => p.Name)
            .FirstOrDefaultAsync();

        if (name == null)
        {
            return Error(404, "Kompiuterio dalis nerasta");
        }

        var start = from?.Date;
        var end = to?.Date.AddDays(1);

        var all = await db.Prices.AsNoTracking()
            .Where(k => k.ComputerPartId == id)
            .OrderBy(k => k.SetAt).ThenBy(k => k.Id)
            .Select(k => new { k.Id, Price = k.Amount, k.SetAt })
            .ToListAsync();

        var promotions = await db.Promotions.AsNoTracking()
            .Where(a => a.ComputerPartId == id)
            .Where(a => start == null || a.EndDate >= start)
            .Where(a => end == null || a.StartDate < end)
            .OrderBy(a => a.StartDate)
            .Select(a => new { a.Id, a.StartDate, a.EndDate, a.Percent })
            .ToListAsync();

        return Ok(new
        {
            Name = name,
            TotalRecords = all.Count,
            InitialPrice = start == null ? null : all.LastOrDefault(k => k.SetAt < start)?.Price,
            Prices = all.Where(k =>
                (start == null || k.SetAt >= start) &&
                (end == null || k.SetAt < end)),
            Promotions = promotions
        });
    }

    [HttpGet("filters")]
    public async Task<IActionResult> GetFilters([FromQuery] CatalogQuery q)
    {
        var error = CatalogFilters.Validate(q);

        if (error != null)
        {
            return Error(400, error);
        }

        var all = await LoadParts(q.Phrase);
        var hasCategory = !string.IsNullOrWhiteSpace(q.Category);
        var inCategory = hasCategory ? all.Where(p => p.Category == q.Category).ToList() : all;
        var newSince = DateTime.Now.AddDays(-CatalogFilters.NewItemDays);

        IEnumerable<CatalogPart> Without(FilterSection section) => CatalogFilters.Apply(all, q, section).ToList();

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
            Manufacturers = CatalogFilters.Count(
                    inCategory.Select(p => p.Manufacturer).Concat(q.Manufacturer),
                    Without(FilterSection.Manufacturer).Select(p => p.Manufacturer))
                .Select(v => new { Value = v.Key, Count = v.Value }),
            Connectors = CatalogFilters.Count(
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
            Dimensions = hasCategory && CatalogFilters.CategoriesWithDimensions.Contains(q.Category) && inCategory.Count > 0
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

    // The catalog is small, so parts are filtered in memory: this keeps facet counts simple.
    private async Task<List<CatalogPart>> LoadParts(string? phraseText)
    {
        var now = DateTime.UtcNow;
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
                p.Weight,
                ReviewCount = p.Reviews.Count(r =>
                    r.Status == ReviewStatus.Active || r.Status == ReviewStatus.Edited),
                Price = p.Prices
                    .OrderByDescending(k => k.SetAt <= now)
                    .ThenByDescending(k => k.SetAt).ThenByDescending(k => k.Id)
                    .Select(k => (double?)k.Amount).FirstOrDefault(),
                Discount = p.Promotions
                    .Where(a => a.StartDate <= now && a.EndDate >= now)
                    .OrderByDescending(a => a.StartDate).ThenByDescending(a => a.Id)
                    .Select(a => (double?)a.Percent).FirstOrDefault(),
                Image = p.Photos
                    .OrderBy(n => n.Position)
                    .Select(n => n.Url).FirstOrDefault(),
                Connectors = p.Connectors.Select(c => c.ConnectorType.Name).ToList()
            })
            .AsSplitQuery()
            .ToListAsync();

        return rows
            .Select(p => new CatalogPart(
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
                p.Connectors.Distinct().ToList()))
            .ToList();
    }

    private static double? CalculateSalePrice(double? price, double? discount) =>
        price == null || discount == null ? null : (double)((decimal)price.Value - Math.Round((decimal)price.Value * (decimal)discount.Value / 100m, 2, MidpointRounding.AwayFromZero));
}
