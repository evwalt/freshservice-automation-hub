namespace Hub;

public record AccessPlan(string ApprovalToken, List<AccessChange> Changes);
