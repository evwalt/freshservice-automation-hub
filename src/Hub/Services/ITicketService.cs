namespace Hub;

public interface ITicketService
{
    Task<List<Ticket>> Tickets(CancellationToken ct = default);
}
