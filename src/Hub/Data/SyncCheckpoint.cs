namespace Hub;

public sealed class SyncCheckpoint
{
    public string Resource { get; set; } = "";
    public DateTime UpdatedSince { get; set; }
}
