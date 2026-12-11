using System.Globalization;
using System.Text;
using HubLink.Models;

namespace HubLink.Services;

public sealed class CsvExporter : ICsvExporter
{
    public static readonly string[] Header =
        { "TrackingNumber", "Origin", "Destination", "Status", "LastUpdatedUtc" };

    public async Task WriteAsync(Stream stream, IEnumerable<Shipment> shipments, CancellationToken cancellationToken = default)
    {
        // UTF-8 with BOM so Excel shows non-ASCII place names correctly. CRLF per RFC 4180.
        await using var writer = new StreamWriter(stream, new UTF8Encoding(true), 1024, leaveOpen: true)
        {
            NewLine = "\r\n"
        };

        await writer.WriteLineAsync(string.Join(",", Header.Select(Escape)));

        foreach (var s in shipments)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var fields = new[]
            {
                s.TrackingNumber,
                s.Origin,
                s.Destination,
                s.Status,
                s.LastUpdatedUtc.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture)
            };
            await writer.WriteLineAsync(string.Join(",", fields.Select(Escape)));
        }

        await writer.FlushAsync(cancellationToken);
    }

    /// <summary>RFC 4180 escaping: quote fields with commas, quotes, line breaks or edge spaces; double inner quotes.</summary>
    public static string Escape(string? value)
    {
        value ??= "";
        var needsQuotes = value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0
                          || value.StartsWith(' ') || value.EndsWith(' ');
        return needsQuotes ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
    }
}
