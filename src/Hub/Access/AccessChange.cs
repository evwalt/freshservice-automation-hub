namespace Hub;

public record AccessChange(long AgentId, string Email, bool Active, long[] Groups, string Reason);
