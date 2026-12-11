using HubLink.Models;

namespace HubLink.Services;

public interface ICsvExporter
{
    Task WriteAsync(Stream stream, IEnumerable<Shipment> shipments, CancellationToken cancellationToken = default);
}

/// <summary>A destination chosen by the user: an open writable stream plus its display name.</summary>
public sealed record SaveTarget(Stream Stream, string Name);
