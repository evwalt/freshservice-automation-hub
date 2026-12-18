namespace Hub;

public sealed class WebhookEvent
{
    public string Id { get; set; } = "";
    public string Step { get; set; } = "";
    public DateTime ProcessedAt { get; set; }
}
