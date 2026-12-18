namespace Hub;

public record WorkflowEvent(string EventId, long TicketId, string Category, string Subcategory);
