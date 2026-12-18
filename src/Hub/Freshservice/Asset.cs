using System.Text.Json;

namespace Hub;

public record Asset(
    long Id,
    long DisplayId,
    string Name,
    long? UserId,
    DateTime UpdatedAt,
    Dictionary<string, JsonElement>? TypeFields);
