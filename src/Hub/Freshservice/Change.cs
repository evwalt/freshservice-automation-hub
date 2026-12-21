using System.Text.Json;
using System.Text.Json.Serialization;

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
    int? ApprovalStatus = null,
    Dictionary<string, JsonElement>? PlanningFields = null)
{
    // Rich-text planning fields carry HTML in description and plain text in description_text.
    [JsonIgnore]
    public string? BackoutPlan
    {
        get
        {
            if (PlanningFields?.TryGetValue("backout_plan", out var plan) != true)
            {
                return null;
            }
            if (plan.ValueKind == JsonValueKind.String)
            {
                return plan.GetString();
            }
            foreach (var name in new[] { "description_text", "description" })
            {
                if (plan.ValueKind == JsonValueKind.Object && plan.TryGetProperty(name, out var text)
                    && text.ValueKind == JsonValueKind.String)
                {
                    return text.GetString();
                }
            }
            return null;
        }
    }
}
