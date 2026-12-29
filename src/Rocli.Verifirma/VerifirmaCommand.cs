using System.Globalization;
using Rocli.Core;

namespace Rocli.Verifirma;

public sealed class VerifirmaCommand(AnafClient client, TimeProvider time) : ICommand
{
    public string Name => "verifirma";

    public string Summary => "Check Romanian companies against ANAF.";

    public string Help => """
        Usage:
          rocli verifirma <cui> [--date yyyy-MM-dd] [--json]
          rocli verifirma --file <input.csv> --out <report.csv|.json|.xlsx> [--date yyyy-MM-dd]

        The input file needs a header row with a "cui" column (comma or semicolon separated).

        Exit codes: 0 all found, 1 some not found or invalid, 2 usage error, 3 ANAF failure.
        """;

    public async Task<int> RunAsync(IReadOnlyList<string> args, CommandContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(context);
        var parsed = Arguments.Parse(args, ["--date", "--file", "--out"], ["--json"]);
        var date = ParseDate(parsed.Option("--date"));
        var file = parsed.Option("--file");
        var output = parsed.Option("--out");

        if (file is null)
        {
            if (output is not null || parsed.Positional.Count == 0)
            {
                throw new UsageException("Give one CUI, or use --file with --out.");
            }

            // Only "RO 14399840" may arrive as two arguments; anything else would glue numbers together.
            var spacedPrefix = parsed.Positional.Count == 2 && parsed.Positional[0].Equals("RO", StringComparison.OrdinalIgnoreCase);
            if (parsed.Positional.Count > 1 && !spacedPrefix)
            {
                throw new UsageException("Give one CUI at a time, or use --file.");
            }

            return await SingleAsync(string.Join(' ', parsed.Positional), date, parsed.Flag("--json"), context, cancellationToken).ConfigureAwait(false);
        }

        if (output is null || parsed.Positional.Count > 0 || parsed.Flag("--json"))
        {
            throw new UsageException("--file needs --out, and takes no CUI or --json.");
        }

        return await BulkAsync(file, output, date, context, cancellationToken).ConfigureAwait(false);
    }

    private async Task<int> SingleAsync(string input, DateOnly date, bool json, CommandContext context, CancellationToken cancellationToken)
    {
        if (!Cui.TryParse(input, out var cui, out var error))
        {
            throw new UsageException($"Invalid CUI '{input}': {error}.");
        }

        var chunk = await client.LookupAsync([cui], date, cancellationToken).ConfigureAwait(false);
        var found = chunk.Found.TryGetValue(cui, out var company);
        if (json)
        {
            var result = new LookupResult(input, cui, found ? LookupStatus.Found : LookupStatus.NotFound, string.Empty, company);
            context.Out.WriteLine(Output.Json([result], date, single: true));
        }
        else if (found)
        {
            Output.Table(context.Out, company!, date);
        }

        if (!found)
        {
            context.Error.WriteLine($"ANAF has no company with CUI {cui}.");
        }

        return found ? ExitCodes.Success : ExitCodes.SomeNotFound;
    }

    private async Task<int> BulkAsync(string file, string output, DateOnly date, CommandContext context, CancellationToken cancellationToken)
    {
        // Everything that can be rejected is rejected before the first request.
        ValidatePaths(file, output);
        var rows = Csv.Parse(await File.ReadAllTextAsync(file, cancellationToken).ConfigureAwait(false));
        var column = rows.Count == 0 ? -1 : Array.FindIndex(rows[0], h => h.Trim().Equals("cui", StringComparison.OrdinalIgnoreCase));
        if (column < 0)
        {
            throw new UsageException("The input file has no 'cui' column in its header row.");
        }

        var inputs = rows.Skip(1).Select(r =>
        {
            var text = column < r.Length ? r[column].Trim() : string.Empty;
            var valid = Cui.TryParse(text, out var cui, out var error);
            return (Text: text, Cui: valid ? cui : (long?)null, Error: error);
        }).ToList();

        var found = new Dictionary<long, Company>();
        var failed = new Dictionary<long, string>();
        var chunks = inputs.Where(i => i.Cui is not null).Select(i => i.Cui!.Value).Distinct().Chunk(AnafClient.ChunkSize).ToList();
        for (var i = 0; i < chunks.Count; i++)
        {
            context.Error.WriteLine($"Request {i + 1} of {chunks.Count}...");
            try
            {
                var result = await client.LookupAsync(chunks[i], date, cancellationToken).ConfigureAwait(false);
                foreach (var (cui, company) in result.Found)
                {
                    found[cui] = company;
                }
            }
            catch (AnafException ex)
            {
                context.Error.WriteLine(ex.Message);
                foreach (var cui in chunks[i])
                {
                    failed[cui] = ex.Message;
                }
            }
        }

        var results = inputs.Select(input => input.Cui is not { } cui
            ? new LookupResult(input.Text, null, LookupStatus.Invalid, input.Error!, null)
            : failed.TryGetValue(cui, out var reason)
                ? new LookupResult(input.Text, cui, LookupStatus.Failed, reason, null)
                : found.TryGetValue(cui, out var company)
                    ? new LookupResult(input.Text, cui, LookupStatus.Found, string.Empty, company)
                    : new LookupResult(input.Text, cui, LookupStatus.NotFound, string.Empty, null)).ToList();

        Output.Save(output, results, date);
        context.Error.WriteLine(
            $"{results.Count} rows: {Count(LookupStatus.Found)} found, {Count(LookupStatus.NotFound)} not found, " +
            $"{Count(LookupStatus.Invalid)} invalid, {Count(LookupStatus.Failed)} failed. Saved {output}");

        return failed.Count > 0 ? ExitCodes.ServiceFailure
            : results.Exists(r => r.Status != LookupStatus.Found) ? ExitCodes.SomeNotFound
            : ExitCodes.Success;

        int Count(LookupStatus status) => results.Count(r => r.Status == status);
    }

    private static void ValidatePaths(string file, string output)
    {
        if (!File.Exists(file))
        {
            throw new UsageException($"Input file not found: {file}");
        }

        if (Path.GetExtension(output).ToUpperInvariant() is not (".CSV" or ".JSON" or ".XLSX"))
        {
            throw new UsageException("--out must end in .csv, .json or .xlsx.");
        }

        if (string.Equals(Path.GetFullPath(file), Path.GetFullPath(output), StringComparison.OrdinalIgnoreCase))
        {
            throw new UsageException("--out must not overwrite the input file.");
        }

        if (!Directory.Exists(Path.GetDirectoryName(Path.GetFullPath(output))))
        {
            throw new UsageException("The folder for --out does not exist.");
        }
    }

    private DateOnly ParseDate(string? value)
    {
        if (value is null)
        {
            var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Bucharest");
            return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time.GetUtcNow(), zone).DateTime);
        }

        return DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : throw new UsageException("--date must look like 2026-12-29.");
    }
}
