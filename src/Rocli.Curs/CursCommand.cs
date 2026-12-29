using System.Globalization;
using System.Text;
using System.Text.Json;
using Rocli.Core;

namespace Rocli.Curs;

public sealed class CursCommand(BnrClient client, TimeProvider time) : ICommand
{
    public string Name => "curs";

    public string Summary => "Show BNR official exchange rates.";

    public string Help => """
        Usage:
          rocli curs [currency ...] [--date yyyy-MM-dd] [--json]

        Without currencies, all rates are listed. Without --date, the latest publication is used.
        With --date, the rate published that day is shown, or the last one before it
        (weekends and holidays). The output always says which day it was published.

        Exit codes: 0 ok, 1 currency or date has no rate, 2 usage error, 3 BNR failure.
        """;

    public async Task<int> RunAsync(IReadOnlyList<string> args, CommandContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(context);
        var parsed = Arguments.Parse(args, ["--date"], ["--json"]);
        var wanted = parsed.Positional.Select(c => c.ToUpperInvariant()).Distinct().ToList();
        if (wanted.Find(c => c.Length != 3 || !c.All(char.IsAsciiLetter)) is { } bad)
        {
            throw new UsageException($"'{bad}' is not a currency code such as EUR.");
        }

        RateSheet? sheet;
        if (parsed.Option("--date") is { } text)
        {
            if (!DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                throw new UsageException("--date must look like 2026-12-29.");
            }

            if (date.Year < BnrClient.FirstYear || date > RomaniaTime.Today(time))
            {
                throw new UsageException($"--date must be between {BnrClient.FirstYear}-01-01 and today.");
            }

            sheet = await client.OnOrBeforeAsync(date, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            sheet = await client.LatestAsync(cancellationToken).ConfigureAwait(false);
        }

        if (sheet is null)
        {
            context.Error.WriteLine("BNR has no rates for that date.");
            return ExitCodes.SomeNotFound;
        }

        var rates = wanted.Count == 0
            ? sheet.Rates.ToList()
            : wanted.Select(c => sheet.Rates.FirstOrDefault(r => r.Currency == c)).OfType<Rate>().ToList();
        foreach (var missing in wanted.Where(c => !rates.Exists(r => r.Currency == c)))
        {
            context.Error.WriteLine($"BNR has no {missing} rate on {Day(sheet.PublishedOn)}.");
        }

        if (parsed.Flag("--json"))
        {
            context.Out.WriteLine(Json(sheet.PublishedOn, rates));
        }
        else if (rates.Count > 0)
        {
            context.Out.WriteLine($"BNR rates published on {Day(sheet.PublishedOn)}");
            foreach (var rate in rates)
            {
                context.Out.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{rate.Multiplier,3} {Code(rate)} = {rate.Value} RON"));
            }
        }

        return wanted.Count > rates.Count ? ExitCodes.SomeNotFound : ExitCodes.Success;
    }

    private static string Day(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    // Remote text goes to a terminal, so anything but letters is dropped.
    private static string Code(Rate rate) => new(rate.Currency.Where(char.IsAsciiLetter).ToArray());

    private static string Json(DateOnly publishedOn, List<Rate> rates)
    {
        using var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer, new JsonWriterOptions { Indented = true }))
        {
            json.WriteStartObject();
            json.WriteString("source", "BNR");
            json.WriteString("published_on", Day(publishedOn));
            json.WriteStartArray("rates");
            foreach (var rate in rates)
            {
                json.WriteStartObject();
                json.WriteString("currency", rate.Currency);
                json.WriteNumber("ron", rate.Value);
                json.WriteNumber("multiplier", rate.Multiplier);
                json.WriteEndObject();
            }

            json.WriteEndArray();
            json.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.ToArray());
    }
}
