namespace HubLink.Services;

public enum ApiFailureKind
{
    Configuration,
    Unreachable,
    Timeout,
    HttpError,
    InvalidData
}

/// <summary>A retrieval failure with a message that is safe to show to the user.</summary>
public sealed class ShipmentApiException : Exception
{
    public ApiFailureKind Kind { get; }

    public ShipmentApiException(ApiFailureKind kind, string message, Exception? inner = null)
        : base(message, inner) => Kind = kind;
}
