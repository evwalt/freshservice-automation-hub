namespace Hub;

public sealed class AssetEntity
{
    public long Id { get; set; }
    public long DisplayId { get; set; }
    public string Name { get; set; } = "";
    // Freshservice may assign an asset to either an agent or a requester.
    public long? UserId { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? WarrantyExpires { get; set; }
}
