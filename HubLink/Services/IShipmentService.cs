using HubLink.Models;

namespace HubLink.Services;

public interface IShipmentService
{
    /// <summary>
    /// Retrieves shipments for the configured branch.
    /// Returns an empty list for a successful empty response.
    /// Throws <see cref="ShipmentApiException"/> for any failure.
    /// </summary>
    Task<IReadOnlyList<Shipment>> GetShipmentsAsync(CancellationToken cancellationToken = default);
}
