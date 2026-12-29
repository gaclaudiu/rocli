using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using Rocli.Core;

namespace Rocli.Verifirma;

public sealed class AnafException : ServiceException
{
    public AnafException()
    {
    }

    public AnafException(string message)
        : base(message)
    {
    }

    public AnafException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

public sealed record ChunkResult(IReadOnlyDictionary<long, Company> Found, IReadOnlySet<long> NotFound);

/// <summary>Client for ANAF's unauthenticated VAT lookup (v9).</summary>
public sealed class AnafClient(HttpClient http, Uri endpoint, TimeProvider time, Func<TimeSpan, CancellationToken, Task> delay)
{
    public const int ChunkSize = 100;
    private const int MaxAttempts = 4;

    // ANAF allows one request per second; the margin absorbs clock and network jitter.
    private static readonly TimeSpan MinimumGap = TimeSpan.FromMilliseconds(1100);
    private long? _lastRequestEnded;

    public static Uri DefaultEndpoint { get; } = new("https://webservicesp.anaf.ro/api/PlatitorTvaRest/v9/tva");

    public async Task<ChunkResult> LookupAsync(IReadOnlyList<long> cuis, DateOnly date, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(cuis);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(cuis.Count, ChunkSize);
        var day = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var body = "[" + string.Join(',', cuis.Select(c => $"{{\"cui\":{c.ToString(CultureInfo.InvariantCulture)},\"data\":\"{day}\"}}")) + "]";

        for (var attempt = 1; ; attempt++)
        {
            await ThrottleAsync(cancellationToken).ConfigureAwait(false);
            string failure;
            try
            {
                using var content = new StringContent(body, Encoding.UTF8, "application/json");
                using var response = await http.PostAsync(endpoint, content, cancellationToken).ConfigureAwait(false);
                var status = response.StatusCode;
                if (status is HttpStatusCode.TooManyRequests || (int)status >= 500)
                {
                    failure = $"ANAF answered HTTP {(int)status}";
                }
                else if (status is HttpStatusCode.OK or HttpStatusCode.NotFound)
                {
                    // 404 is how ANAF says "none of these exist"; it still has to carry the normal body.
                    var text = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                    return Parse(text, cuis);
                }
                else
                {
                    throw new AnafException($"ANAF answered HTTP {(int)status}.");
                }
            }
            catch (HttpRequestException ex)
            {
                failure = "Could not reach ANAF: " + ex.Message;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                failure = "ANAF did not answer in time";
            }
            finally
            {
                _lastRequestEnded = time.GetTimestamp();
            }

            if (attempt == MaxAttempts)
            {
                throw new AnafException($"{failure} ({MaxAttempts} attempts).");
            }

            await delay(TimeSpan.FromSeconds(1 << (attempt - 1)), cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task ThrottleAsync(CancellationToken cancellationToken)
    {
        if (_lastRequestEnded is { } last)
        {
            var wait = MinimumGap - time.GetElapsedTime(last);
            if (wait > TimeSpan.Zero)
            {
                await delay(wait, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    /// <summary>Strict on purpose: a missing field must never be reported as "no".</summary>
    private static ChunkResult Parse(string text, IReadOnlyList<long> asked)
    {
        try
        {
            using var document = JsonDocument.Parse(text);
            var root = document.RootElement;
            var found = new Dictionary<long, Company>();
            foreach (var item in root.GetProperty("found").EnumerateArray())
            {
                var general = item.GetProperty("date_generale");
                var company = new Company(
                    general.GetProperty("cui").GetInt64(),
                    Text(general, "denumire"),
                    Text(general, "adresa"),
                    Bool(item, "inregistrare_scop_Tva", "scpTVA"),
                    Bool(item, "inregistrare_RTVAI", "statusTvaIncasare"),
                    Bool(item, "stare_inactiv", "statusInactivi"),
                    Bool(item, "inregistrare_SplitTVA", "statusSplitTVA"),
                    general.GetProperty("statusRO_e_Factura").GetBoolean(),
                    Date(Text(general, "data_inregistrare")));
                found[company.Cui] = company;
            }

            var notFound = new HashSet<long>();
            foreach (var item in root.GetProperty("notFound").EnumerateArray())
            {
                var value = item.ValueKind == JsonValueKind.Object ? item.GetProperty("cui") : item;
                notFound.Add(value.ValueKind == JsonValueKind.String
                    ? long.Parse(value.GetString()!, CultureInfo.InvariantCulture)
                    : value.GetInt64());
            }

            if (asked.Any(c => !found.ContainsKey(c) && !notFound.Contains(c)))
            {
                throw new AnafException("ANAF's answer left out some of the requested CUIs.");
            }

            return new ChunkResult(found, notFound);
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            throw new AnafException("ANAF sent a response in an unexpected format.", ex);
        }
    }

    private static bool Bool(JsonElement item, string group, string name) => item.GetProperty(group).GetProperty(name).GetBoolean();

    private static string Text(JsonElement element, string name) => element.GetProperty(name).GetString() ?? string.Empty;

    private static DateOnly? Date(string value) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;
}
