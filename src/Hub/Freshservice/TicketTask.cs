namespace Hub;

public record TicketTask(long Id, string Title, long? GroupId, int Status, string? Description = null);
