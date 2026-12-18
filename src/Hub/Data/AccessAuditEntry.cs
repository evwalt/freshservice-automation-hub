namespace Hub;

public sealed class AccessAuditEntry
{
    public long Id { get; set; }
    public long AgentId { get; set; }
    public string Email { get; set; } = "";
    public bool Active { get; set; }
    public string Groups { get; set; } = "";
    public string Reason { get; set; } = "";
    public DateTime At { get; set; }
}
