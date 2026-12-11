using System.Text.Json;
using HubLink.Models;

namespace HubLink.Services;

/// <summary>HTTP communication and JSON interpretation. No UI code lives here.</summary>
public sealed class ShipmentService : IShipmentService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly HttpClient _http;
    private readonly HubLinkSettings _settings;

    public ShipmentService(HttpClient http, HubLinkSettings settings)
    {
        _http = http;
        _settings = settings;
    }

    public async Task<IReadOnlyList<Shipment>> GetShipmentsAsync(CancellationToken cancellationToken = default)
    {
        Uri uri;
        try
        {
            uri = _settings.BuildRequestUri();
        }
        catch (UriFormatException ex)
        {
            throw new ShipmentApiException(ApiFailureKind.Configuration,
                "The service address in the configuration is not a valid URL. Check BaseUrl in appsettings.json.", ex);
        }

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(_settings.TimeoutSeconds));

        try
        {
            using var response = await _http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, timeoutCts.Token);

            if (!response.IsSuccessStatusCode)
            {
                var detail = await TryReadErrorDetailAsync(response, timeoutCts.Token);
                throw new ShipmentApiException(ApiFailureKind.HttpError,
                    $"The service returned an unsuccessful response: HTTP {(int)response.StatusCode} {response.ReasonPhrase}.{detail}");
            }

            var body = await response.Content.ReadAsStringAsync(timeoutCts.Token);
            return Parse(body);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ShipmentApiException(ApiFailureKind.Timeout,
                $"The request timed out after {_settings.TimeoutSeconds} seconds. The service may be slow or unreachable.");
        }
        catch (HttpRequestException ex)
        {
            throw new ShipmentApiException(ApiFailureKind.Unreachable,
                $"The service at {_settings.BaseUrl} could not be reached. Make sure it is running and the address is correct.", ex);
        }
    }

    private static async Task<string> TryReadErrorDetailAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            var text = await response.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(text);
            if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                doc.RootElement.TryGetProperty("error", out var err) &&
                err.ValueKind == JsonValueKind.String)
            {
                return $" Service message: {err.GetString()}";
            }
        }
        catch (Exception ex) when (ex is JsonException or HttpRequestException)
        {
            // Error body is optional; ignore anything unreadable.
        }
        return "";
    }

    private static IReadOnlyList<Shipment> Parse(string body)
    {
        ShipmentResponseDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<ShipmentResponseDto>(body, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new ShipmentApiException(ApiFailureKind.InvalidData,
                "The service responded, but the data could not be read as valid JSON.", ex);
        }

        if (dto?.Shipments is null)
        {
            throw new ShipmentApiException(ApiFailureKind.InvalidData,
                "The service responded, but the data does not contain a shipments list.");
        }

        var result = new List<Shipment>(dto.Shipments.Count);
        foreach (var s in dto.Shipments)
        {
            if (s is null ||
                string.IsNullOrWhiteSpace(s.TrackingNumber) ||
                s.Origin is null || s.Destination is null ||
                s.LastUpdatedUtc is null ||
                s.Status is null || !ShipmentStatuses.Known.Contains(s.Status))
            {
                throw new ShipmentApiException(ApiFailureKind.InvalidData,
                    "The service responded, but a shipment record was missing required fields or had an unknown status.");
            }

            result.Add(new Shipment(
                s.TrackingNumber, s.BranchCode ?? dto.BranchCode ?? "",
                s.Origin, s.Destination, s.Status, s.LastUpdatedUtc.Value));
        }
        return result;
    }
}
