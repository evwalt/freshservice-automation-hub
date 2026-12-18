namespace Hub;

public sealed class ChangeEntity
{
    public long Id { get; set; }
    public string Subject { get; set; } = "";
    public int Status { get; set; }
    public int Risk { get; set; }
    public int Impact { get; set; }
    public DateTime? PlannedStartDate { get; set; }
    public DateTime? PlannedEndDate { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string? RollbackPlan { get; set; }
    public int? ApprovalStatus { get; set; }
    public string? ApprovalDescription { get; set; }
}
