namespace HubLink.Models;

/// <summary>Application-level shipment record (validated, non-null).</summary>
public sealed record Shipment(
    string TrackingNumber,
    string BranchCode,
    string Origin,
    string Destination,
    string Status,
    DateTimeOffset LastUpdatedUtc);
