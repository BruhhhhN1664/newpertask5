using System.Text.Json;

namespace HubLink.Services;

/// <summary>
/// Configuration for the external service. Values come from appsettings.json (next to the
/// executable) and can be overridden with environment variables, so no business logic
/// has to be edited to change the server address, branch or endpoint.
/// </summary>
public sealed class HubLinkSettings
{
    public string BaseUrl { get; set; } = "http://127.0.0.1:5080";
    public string BranchCode { get; set; } = "BR-001";
    public string EndpointPath { get; set; } = "/api/shipments";

    /// <summary>Extra query parameters, e.g. "mode=server-error" for the test endpoint.</summary>
    public string ExtraQuery { get; set; } = "";

    public int TimeoutSeconds { get; set; } = 8;

    public static HubLinkSettings Load()
    {
        var settings = new HubLinkSettings();

        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (File.Exists(path))
        {
            try
            {
                var loaded = JsonSerializer.Deserialize<HubLinkSettings>(
                    File.ReadAllText(path),
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (loaded is not null) settings = loaded;
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
            {
                // Fall back to defaults; the UI shows the effective address anyway.
            }
        }

        settings.BaseUrl = Env("HUBLINK_BASE_URL") ?? settings.BaseUrl;
        settings.BranchCode = Env("HUBLINK_BRANCH") ?? settings.BranchCode;
        settings.EndpointPath = Env("HUBLINK_ENDPOINT") ?? settings.EndpointPath;
        settings.ExtraQuery = Env("HUBLINK_QUERY") ?? settings.ExtraQuery;
        if (int.TryParse(Env("HUBLINK_TIMEOUT"), out var seconds) && seconds > 0)
            settings.TimeoutSeconds = seconds;
        if (settings.TimeoutSeconds <= 0) settings.TimeoutSeconds = 8;

        return settings;
    }

    private static string? Env(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    /// <summary>Builds the full request URL. Throws <see cref="UriFormatException"/> if invalid.</summary>
    public Uri BuildRequestUri()
    {
        var baseUrl = (BaseUrl ?? "").Trim().TrimEnd('/');
        var path = (EndpointPath ?? "").Trim();
        if (!path.StartsWith('/')) path = "/" + path;

        var query = "branchCode=" + Uri.EscapeDataString((BranchCode ?? "").Trim());
        if (!string.IsNullOrWhiteSpace(ExtraQuery))
            query += "&" + ExtraQuery.Trim().TrimStart('?', '&');

        return new Uri($"{baseUrl}{path}?{query}", UriKind.Absolute);
    }

    /// <summary>Request URL for display; never throws.</summary>
    public string BuildRequestUriSafe()
    {
        try { return BuildRequestUri().ToString(); }
        catch (UriFormatException) { return "(invalid service address)"; }
    }
}
