using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using Rocli.Core;

namespace Rocli.Curs;

/// <summary>A rate as BNR publishes it: <see cref="Value"/> lei for <see cref="Multiplier"/> units.</summary>
public sealed record Rate(string Currency, decimal Value, int Multiplier);

public sealed record RateSheet(DateOnly PublishedOn, IReadOnlyList<Rate> Rates);

/// <summary>Reads the XML files BNR publishes for programs.</summary>
public sealed class BnrClient(HttpClient http, Uri baseAddress, Func<TimeSpan, CancellationToken, Task> delay)
{
    public const int FirstYear = 2005;
    private const int MaxAttempts = 3;

    public static Uri DefaultBaseAddress { get; } = new("https://curs.bnr.ro/");

    public async Task<RateSheet> LatestAsync(CancellationToken cancellationToken)
    {
        var sheets = await FetchAsync("nbrfxrates.xml", cancellationToken).ConfigureAwait(false);
        return sheets.MaxBy(s => s.PublishedOn) ?? throw new ServiceException("BNR published no rates.");
    }

    /// <summary>The sheet published on the given day, or the last one before it; null if there is none.</summary>
    public async Task<RateSheet?> OnOrBeforeAsync(DateOnly date, CancellationToken cancellationToken)
    {
        var latest = await LatestAsync(cancellationToken).ConfigureAwait(false);
        if (latest.PublishedOn <= date)
        {
            return latest;
        }

        // The first days of January have no sheet of their own yet, so look one year back as well.
        for (var year = date.Year; year >= Math.Max(FirstYear, date.Year - 1); year--)
        {
            var sheets = await FetchAsync($"files/xml/years/nbrfxrates{year.ToString(CultureInfo.InvariantCulture)}.xml", cancellationToken).ConfigureAwait(false);
            var match = sheets.Where(s => s.PublishedOn <= date).MaxBy(s => s.PublishedOn);
            if (match is not null)
            {
                return match;
            }
        }

        return null;
    }

    private async Task<List<RateSheet>> FetchAsync(string path, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            string failure;
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(baseAddress, path));
                request.Headers.UserAgent.ParseAdd("rocli");
                using var response = await http.SendAsync(request, cancellationToken).ConfigureAwait(false);
                if (response.IsSuccessStatusCode)
                {
                    return Parse(await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));
                }

                failure = $"BNR answered HTTP {(int)response.StatusCode}";
                if ((int)response.StatusCode is < 500 and not 429)
                {
                    throw new ServiceException(failure + ".");
                }
            }
            catch (HttpRequestException ex)
            {
                failure = "Could not reach BNR: " + ex.Message;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                failure = "BNR did not answer in time";
            }

            if (attempt == MaxAttempts)
            {
                throw new ServiceException($"{failure} ({MaxAttempts} attempts).");
            }

            await delay(TimeSpan.FromSeconds(attempt), cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Matches element names only: the namespace changed from http to https between years.</summary>
    private static List<RateSheet> Parse(string xml)
    {
        const string unexpected = "BNR sent a file in an unexpected format.";
        try
        {
            var sheets = XDocument.Parse(xml).Descendants().Where(e => e.Name.LocalName == "Cube").Select(cube => new RateSheet(
                DateOnly.ParseExact(Attribute(cube, "date"), "yyyy-MM-dd", CultureInfo.InvariantCulture),
                cube.Elements().Where(e => e.Name.LocalName == "Rate").Select(ParseRate).ToList())).ToList();
            return sheets.Count > 0 && sheets.TrueForAll(s => s.Rates.Count > 0) ? sheets : throw new ServiceException(unexpected);
        }
        catch (Exception ex) when (ex is XmlException or FormatException or OverflowException)
        {
            throw new ServiceException(unexpected, ex);
        }
    }

    private static Rate ParseRate(XElement element)
    {
        var value = decimal.Parse(element.Value, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite, CultureInfo.InvariantCulture);
        var multiplier = element.Attribute("multiplier") is { } m ? int.Parse(m.Value, NumberStyles.None, CultureInfo.InvariantCulture) : 1;
        return value > 0 && multiplier > 0
            ? new Rate(Attribute(element, "currency"), value, multiplier)
            : throw new FormatException("Rate and multiplier must be positive.");
    }

    private static string Attribute(XElement element, string name) =>
        element.Attribute(name)?.Value ?? throw new FormatException($"Missing attribute {name}.");
}
