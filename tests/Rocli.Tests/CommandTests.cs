using System.IO.Compression;
using System.Net;
using System.Text.Json;
using System.Xml.Linq;
using Rocli.Core;
using Rocli.Verifirma;

namespace Rocli.Tests;

public sealed class CommandTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("rocli-test-").FullName;
    private readonly StringWriter _out = new();
    private readonly StringWriter _error = new();
    private FakeHandler _handler = new((_, body) => (HttpStatusCode.OK, Fake.AllFound(body)));

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private Task<int> Run(params string[] args)
    {
        var time = new FakeTime();
        var client = new AnafClient(new HttpClient(_handler), AnafClient.DefaultEndpoint, time, time.Delay);
        return new CliApp([new VerifirmaCommand(client, time)]).RunAsync(args, new CommandContext(_out, _error), CancellationToken.None);
    }

    private string Input(IEnumerable<string> cuis)
    {
        var path = Path.Combine(_folder, "in.csv");
        File.WriteAllLines(path, cuis.Prepend("cui"));
        return path;
    }

    private string Out(string name) => Path.Combine(_folder, name);

    [Test]
    public async Task SingleLookupPrintsATable()
    {
        Check.Equal(0, await Run("verifirma", "RO14399840"));
        Check.Contains("EXEMPLU SRL", _out.ToString());
        Check.Contains("VAT payer             yes", _out.ToString());
        Check.Contains("RO e-Factura register no", _out.ToString());
    }

    [Test]
    public async Task DefaultDateIsTodayInBucharest()
    {
        await Run("verifirma", "14399840");
        // 23:30 UTC on the 29th is already the 30th in Bucharest.
        Check.Contains("\"data\":\"2026-12-30\"", _handler.Requests[0]);
    }

    [Test]
    public async Task JsonOutputParses()
    {
        Check.Equal(0, await Run("verifirma", "14399840", "--json", "--date", "2026-12-29"));
        var json = JsonElement.Parse(_out.ToString());
        Check.Equal("found", json.GetProperty("status").GetString());
        Check.True(json.GetProperty("vat_payer").GetBoolean());
        Check.Equal("2026-12-29", json.GetProperty("checked_on").GetString());
    }

    [Test]
    public async Task NotFoundAndFailureDiffer()
    {
        _handler = new FakeHandler((_, _) => (HttpStatusCode.NotFound, Fake.Response([], 14399840)));
        Check.Equal(1, await Run("verifirma", "14399840"));
        _handler = new FakeHandler((_, _) => (HttpStatusCode.InternalServerError, ""));
        Check.Equal(3, await Run("verifirma", "14399840"));
    }

    [Test]
    public async Task BadCommandLinesExitTwoWithoutAnyRequest()
    {
        var input = Input(["14399840"]);
        string[][] cases =
        [
            [], ["nope"], ["verifirma"], ["verifirma", "14399841"], ["verifirma", "14399840", "--date", "29.12.2026"],
            ["verifirma", "14399840", "--what"], ["verifirma", "--file", input], ["verifirma", "--file", input, "--out", input],
            ["verifirma", "--file", input, "--out", Out("a.txt")], ["verifirma", "--file", Out("missing.csv"), "--out", Out("a.csv")],
        ];
        foreach (var args in cases)
        {
            Check.Equal(2, await Run(args));
        }

        Check.Equal(0, _handler.Requests.Count);
    }

    [Test]
    public async Task TwoNumbersAreNeverGluedIntoOneCui()
    {
        // "1439 9840" must not silently become 14399840.
        Check.Equal(2, await Run("verifirma", "1439", "9840"));
        Check.Equal(0, _handler.Requests.Count);
        Check.Equal(0, await Run("verifirma", "RO", "14399840"));
    }

    [Test]
    public async Task HelpAndVersion()
    {
        Check.Equal(0, await Run("--help"));
        Check.Equal(0, await Run("verifirma", "--help"));
        Check.Equal(0, await Run("--version"));
        Check.Contains("verifirma", _out.ToString());
        Check.Contains(typeof(CliApp).Assembly.GetName().Version!.ToString(3), _out.ToString());
    }

    [Test]
    public async Task BulkOf250MakesThreeRequestsAndKeepsOrder()
    {
        var cuis = Fake.Cuis(250).Select(c => c.ToString(System.Globalization.CultureInfo.InvariantCulture)).ToList();
        Check.Equal(0, await Run("verifirma", "--file", Input(cuis), "--out", Out("r.csv")));
        Check.Equal(3, _handler.Requests.Count);
        var rows = Csv.Parse(File.ReadAllText(Out("r.csv")));
        Check.True(rows.Skip(1).Select(r => r[0]).SequenceEqual(cuis), "input order");
    }

    [Test]
    public async Task DuplicatesAreAskedOnceButEveryRowIsReported()
    {
        Check.Equal(1, await Run("verifirma", "--file", Input(["14399840", "RO14399840", "junk", "=1+1"]), "--out", Out("r.csv")));
        Check.Equal(1, Fake.Asked(_handler.Requests[0]).Length);
        var rows = Csv.Parse(File.ReadAllText(Out("r.csv")));
        Check.Equal(5, rows.Count);
        Check.Equal("invalid", rows[3][2]);
        Check.Equal("'=1+1", rows[4][0]);
    }

    [Test]
    public async Task FailedChunkIsMarkedFailedNotMissing()
    {
        var cuis = Fake.Cuis(150).Select(c => c.ToString(System.Globalization.CultureInfo.InvariantCulture)).ToList();
        _handler = new FakeHandler((n, body) => n == 1 ? (HttpStatusCode.OK, Fake.AllFound(body)) : (HttpStatusCode.InternalServerError, ""));
        Check.Equal(3, await Run("verifirma", "--file", Input(cuis), "--out", Out("r.json")));
        var statuses = JsonElement.Parse(File.ReadAllText(Out("r.json"))).EnumerateArray().Select(e => e.GetProperty("status").GetString()).ToList();
        Check.Equal(100, statuses.Count(s => s == "found"));
        Check.Equal(50, statuses.Count(s => s == "failed"));
    }

    [Test]
    public async Task XlsxHasHeaderDatesAndNoFormulas()
    {
        _handler = new FakeHandler((_, body) => (HttpStatusCode.OK, Fake.Response(Fake.Asked(body).Select(c => Fake.Company(c, "=HYPERLINK(\"x\")\u0001 ȘTEF")))));
        Check.Equal(0, await Run("verifirma", "--file", Input(["14399840"]), "--out", Out("r.xlsx"), "--date", "2026-12-29"));
        using var zip = ZipFile.OpenRead(Out("r.xlsx"));
        using var stream = zip.GetEntry("xl/worksheets/sheet1.xml")!.Open();
        var sheet = XDocument.Load(stream);
        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        var rows = sheet.Descendants(ns + "row").ToList();
        Check.Equal(2, rows.Count);
        Check.Equal(13, rows[0].Elements(ns + "c").Count());
        Check.Equal(13, rows[1].Elements(ns + "c").Count());
        Check.Equal(0, sheet.Descendants(ns + "f").Count());
        Check.Equal("46385", rows[1].Elements(ns + "c").Last().Element(ns + "v")!.Value);
        Check.Contains("=HYPERLINK(\"x\") ȘTEF", sheet.ToString().Replace("&quot;", "\"", StringComparison.Ordinal));
        Check.Equal(0, Directory.GetFiles(_folder, "*.tmp").Length);
    }
}
