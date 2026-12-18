using System.Text.Json;

namespace Hub;

public record Ticket(
    long Id,
    string Subject,
    int Status,
    int Priority,
    long? GroupId,
    string? Category,
    string? SubCategory,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime? DueBy,
    DateTime? FrDueBy,
    TicketStats? Stats,
    string? Type = null,
    Dictionary<string, JsonElement>? CustomFields = null,
    long? RequesterId = null);
