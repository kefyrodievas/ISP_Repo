

namespace PCBuilder.Models;

public record AccountBlockRequest(string? Reason, DateTime? EndDate, bool Notify);

public record AccountActivateRequest(bool Notify);

public record ReviewHideRequest(string? Reason);
