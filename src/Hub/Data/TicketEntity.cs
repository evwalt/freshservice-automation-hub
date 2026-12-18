namespace Hub;

public sealed class TicketEntity
{
    public long Id { get; set; }
    public string Subject { get; set; } = "";
    public int Status { get; set; }
    public int Priority { get; set; }
    public long? GroupId { get; set; }
    public long? RequesterId { get; set; }
    public string? Category { get; set; }
    public string? SubCategory { get; set; }
    public string? Type { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DueBy { get; set; }
    public DateTime? FrDueBy { get; set; }
    public DateTime? FirstRespondedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
}
