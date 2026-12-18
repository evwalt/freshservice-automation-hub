using System.Text.Json;

namespace Hub;

public record Change(
    long Id,
    string Subject,
    int Status,
    int Risk,
    int Impact,
    DateTime? PlannedStartDate,
    DateTime? PlannedEndDate,
    DateTime UpdatedAt,
    Dictionary<string, JsonElement>? CustomFields,
    int? ApprovalStatus = null);
