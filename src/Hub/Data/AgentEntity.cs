namespace Hub;

public sealed class AgentEntity
{
    public long Id { get; set; }
    public string FirstName { get; set; } = "";
    public string? LastName { get; set; }
    public string Email { get; set; } = "";
    public bool Active { get; set; }
    public List<AgentGroupMembership> Memberships { get; set; } = [];
}
