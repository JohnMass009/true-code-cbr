using System.Text.Json.Serialization;

namespace Finance.Application.Common;

public sealed record RateDto(
    string Code,
    string Name,
    decimal Rate,
    [property: JsonPropertyName("updated_at")] DateTime UpdatedAt);
