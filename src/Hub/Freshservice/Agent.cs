namespace Hub;

public record Agent(long Id, string FirstName, string? LastName, string Email, bool Active, long[]? MemberOf);
