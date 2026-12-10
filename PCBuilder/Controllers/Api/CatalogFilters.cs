using System.Globalization;

namespace PCBuilder.Controllers.Api;

// Query parameters shared by /api/catalog/parts and /api/catalog/filters.
// Repeated parameters (manufacturer, connector) are combined with OR inside a section.
public class CatalogQuery
{
    public string? Phrase { get; set; }
    public string? Category { get; set; }
    public double? PriceFrom { get; set; }
    public double? PriceTo { get; set; }
    public bool InStock { get; set; }
    public bool OnSale { get; set; }
    public List<string> Manufacturer { get; set; } = [];
    public List<string> Connector { get; set; } = [];
    public int? MinRating { get; set; }
    public double? MaxWidth { get; set; }
    public double? MaxLength { get; set; }
    public double? MaxDepth { get; set; }
    public double? WeightFrom { get; set; }
    public double? WeightTo { get; set; }
    public bool NewOnly { get; set; }
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 12;
}

public record CatalogPart(
    int Id,
    string Name,
    string Description,
    string Manufacturer,
    string Model,
    string Category,
    float Rating,
    int ReviewCount,
    DateTime PublishedAt,
    double? Price,
    double? Discount,
    double? SalePrice,
    string? Image,
    int Stock,
    double Width,
    double Length,
    double Depth,
    double Weight,
    List<string> Connectors)
{
    // The price the buyer pays today: the sale price when there is one.
    public double? FinalPrice => SalePrice ?? Price;
}

// Sections of the filter panel; a facet count ignores the filter of its own section.
public enum FilterSection
{
    None,
    Category,
    Price,
    Stock,
    Sale,
    Manufacturer,
    Connector,
    Rating,
    Dimensions,
    New
}

public static class CatalogFilters
{
    public const int NewItemDays = 30;
    public static readonly int[] PageSizes = [12, 24, 48];

    // Dimensions are only filtered for categories where size matters when building a PC.
    public static readonly string[] CategoriesWithDimensions =
        ["Vaizdo plokštė", "Maitinimo blokas", "Procesoriaus aušintuvas"];

    private static readonly StringComparer LithuanianOrder =
        StringComparer.Create(CultureInfo.GetCultureInfo("lt-LT"), ignoreCase: true);

    public static string? Validate(CatalogQuery q)
    {
        if (q.PriceFrom > q.PriceTo || q.WeightFrom > q.WeightTo)
        {
            return "Neteisingas intervalas";
        }

        if (q.PriceFrom < 0 || q.PriceTo < 0 || q.WeightFrom < 0 || q.WeightTo < 0 ||
            q.MaxWidth < 0 || q.MaxLength < 0 || q.MaxDepth < 0)
        {
            return "Reikšmės negali būti neigiamos";
        }

        return null;
    }

    public static IEnumerable<CatalogPart> Apply(
        IEnumerable<CatalogPart> parts,
        CatalogQuery q,
        FilterSection except = FilterSection.None)
    {
        var newSince = DateTime.Now.AddDays(-NewItemDays);

        return parts.Where(p =>
            (except == FilterSection.Category || IsEmpty(q.Category) || p.Category == q.Category) &&
            (except == FilterSection.Price || MatchesPrice(p, q)) &&
            (except == FilterSection.Stock || !q.InStock || p.Stock > 0) &&
            (except == FilterSection.Sale || !q.OnSale || p.SalePrice != null) &&
            (except == FilterSection.Manufacturer || q.Manufacturer.Count == 0 || q.Manufacturer.Contains(p.Manufacturer)) &&
            (except == FilterSection.Connector || q.Connector.Count == 0 || p.Connectors.Any(q.Connector.Contains)) &&
            (except == FilterSection.Rating || q.MinRating == null || p.Rating >= q.MinRating) &&
            (except == FilterSection.Dimensions || MatchesDimensions(p, q)) &&
            (except == FilterSection.New || !q.NewOnly || p.PublishedAt >= newSince));
    }

    public static IEnumerable<CatalogPart> Sort(IEnumerable<CatalogPart> parts, string? sort) =>
        sort switch
        {
            "cheapest" => parts
                .OrderBy(p => p.FinalPrice == null)
                .ThenBy(p => p.FinalPrice),
            "most-expensive" => parts
                .OrderBy(p => p.FinalPrice == null)
                .ThenByDescending(p => p.FinalPrice),
            "newest" => parts.OrderByDescending(p => p.PublishedAt),
            "name" => parts.OrderBy(p => p.Name, LithuanianOrder),
            _ => parts
                .OrderByDescending(p => p.Rating)
                .ThenByDescending(p => p.ReviewCount)
        };

    public static List<KeyValuePair<string, int>> Count(
        IEnumerable<string> shown,
        IEnumerable<string> matching) =>
        shown
            .Distinct()
            .OrderBy(v => v, LithuanianOrder)
            .Select(v => new KeyValuePair<string, int>(v, matching.Count(m => m == v)))
            .ToList();

    private static bool IsEmpty(string? value) => string.IsNullOrWhiteSpace(value);

    private static bool MatchesPrice(CatalogPart p, CatalogQuery q) =>
        (q.PriceFrom == null && q.PriceTo == null) ||
        (p.FinalPrice != null &&
         (q.PriceFrom == null || p.FinalPrice >= q.PriceFrom) &&
         (q.PriceTo == null || p.FinalPrice <= q.PriceTo));

    private static bool MatchesDimensions(CatalogPart p, CatalogQuery q) =>
        (q.MaxWidth == null || p.Width <= q.MaxWidth) &&
        (q.MaxLength == null || p.Length <= q.MaxLength) &&
        (q.MaxDepth == null || p.Depth <= q.MaxDepth) &&
        (q.WeightFrom == null || p.Weight >= q.WeightFrom) &&
        (q.WeightTo == null || p.Weight <= q.WeightTo);
}
