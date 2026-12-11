namespace HubLink.Models;

// Transfer objects that mirror the JSON contract exactly. Everything is nullable so a
// malformed-but-parseable payload can be detected and rejected instead of crashing.

public sealed class ShipmentResponseDto
{
    public string? BranchCode { get; set; }
    public List<ShipmentDto?>? Shipments { get; set; }
}

public sealed class ShipmentDto
{
    public string? TrackingNumber { get; set; }
    public string? BranchCode { get; set; }
    public string? Origin { get; set; }
    public string? Destination { get; set; }
    public string? Status { get; set; }
    public DateTimeOffset? LastUpdatedUtc { get; set; }
}
