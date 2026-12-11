namespace HubLink.Models;

public static class ShipmentStatuses
{
    public const string All = "All";
    public const string Pending = "Pending";
    public const string InTransit = "InTransit";
    public const string Delivered = "Delivered";
    public const string Exception = "Exception";

    /// <summary>The only status values the API is documented to return.</summary>
    public static readonly string[] Known = { Pending, InTransit, Delivered, Exception };

    /// <summary>Options shown in the filter drop-down.</summary>
    public static readonly string[] FilterOptions = { All, Pending, InTransit, Delivered, Exception };
}
