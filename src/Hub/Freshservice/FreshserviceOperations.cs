namespace Hub;

public static class FreshserviceOperations
{
    public static Task<Ticket> CreateServiceRequest(this IFreshservice client,
        long catalogItemId, string requesterEmail, long? parentTicketId = null, CancellationToken ct = default)
    {
        var body = new { email = requesterEmail, quantity = 1, parent_ticket_id = parentTicketId };
        return client.Write<Ticket>(HttpMethod.Post,
            $"service_catalog/items/{catalogItemId}/place_request", body, "service_request", ct);
    }

    public static Task<Ticket> CreateChildTicket(this IFreshservice client,
        long parentTicketId, string subject, string description, long requesterId, long groupId, CancellationToken ct = default)
    {
        var body = new
        {
            subject,
            description,
            requester_id = requesterId,
            group_id = groupId,
            status = 2,
            priority = 2
        };
        return client.Write<Ticket>(HttpMethod.Post,
            $"tickets/{parentTicketId}/create_child_ticket", body, "ticket", ct);
    }

    public static Task<TicketTask> CreateTask(this IFreshservice client,
        long ticketId, string title, string description, long groupId, CancellationToken ct = default)
    {
        var body = new { title, description, group_id = groupId, status = 1 };
        return client.Write<TicketTask>(HttpMethod.Post, $"tickets/{ticketId}/tasks", body, "task", ct);
    }
}
