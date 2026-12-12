namespace PCBuilder.Models;

public sealed record ExternalRating(string Status, decimal Average = 0, int Count = 0,
    string? Title = null, string? Source = null,
    [property: System.Text.Json.Serialization.JsonIgnore] string? PageToken = null);

public sealed record RatingSummary(decimal Average, int InternalCount, decimal InternalSum,
    ExternalRating External);

public sealed record ExternalReview(string Text, string Source, string? Author, decimal? Rating, string? Link);
public sealed record ReviewPoint(string Text, string Source, string? Link);
public sealed record ReviewInsights(string Status, int[]? Counts = null,
    ExternalReview[]? Reviews = null, ReviewPoint[]? Pros = null, ReviewPoint[]? Cons = null);
