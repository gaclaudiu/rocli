using System.Net;
using System.Text;
using System.Text.Json;
using Rocli.Core;
using Rocli.Curs;

namespace Rocli.Tests;

public sealed class CursTests : IDisposable
{
    private readonly StringWriter _out = new();
    private readonly StringWriter _error = new();
    private readonly List<string> _paths = [];
    private Func<string, (HttpStatusCode, string)> _respond = Feed;

    public void Dispose()
    {
        _out.Dispose();
        _error.Dispose();
    }

    private sealed class PathHandler(CursTests test) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath;
            test._paths.Add(path);
            var (status, body) = test._respond(path);
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "text/xml") });
        }
    }

    // Made-up rates in the shape BNR documents.
    private static string Xml(string scheme, params (string Date, string Eur)[] days) =>
        $"<?xml version=\"1.0\" encoding=\"utf-8\"?><DataSet xmlns=\"{scheme}://www.bnr.ro/xsd\"><Header><Publisher>Test</Publisher></Header><Body>"
        + string.Concat(days.Select(d => $"<Cube date=\"{d.Date}\"><Rate currency=\"EUR\">{d.Eur}</Rate><Rate currency=\"HUF\" multiplier=\"100\">1.2345</Rate></Cube>"))
        + "</Body></DataSet>";

    private static (HttpStatusCode, string) Feed(string path) => path switch
    {
        "/nbrfxrates.xml" => (HttpStatusCode.OK, Xml("https", ("2026-12-29", "5.1111"))),
        "/files/xml/years/nbrfxrates2026.xml" => (HttpStatusCode.OK, Xml("https", ("2026-01-05", "5.0005"), ("2026-12-24", "5.2424"))),
        "/files/xml/years/nbrfxrates2025.xml" => (HttpStatusCode.OK, Xml("http", ("2025-12-31", "4.3131"))),
        _ => (HttpStatusCode.NotFound, string.Empty),
    };

    private Task<int> Run(params string[] args)
    {
        var time = new FakeTime();
        var client = new BnrClient(new HttpClient(new PathHandler(this)), BnrClient.DefaultBaseAddress, time.Delay);
        return new CliApp([new CursCommand(client, time)]).RunAsync(["curs", .. args], new CommandContext(_out, _error), CancellationToken.None);
    }

    [Test]
    public async Task LatestRateWithMultiplier()
    {
        Check.Equal(0, await Run("eur", "HUF"));
        Check.Contains("published on 2026-12-29", _out.ToString());
        Check.Contains("  1 EUR = 5.1111 RON", _out.ToString());
        Check.Contains("100 HUF = 1.2345 RON", _out.ToString());
    }

    [Test]
    public async Task HolidayUsesTheLastPublicationBefore()
    {
        Check.Equal(0, await Run("EUR", "--date", "2026-12-26"));
        Check.Contains("published on 2026-12-24", _out.ToString());
        Check.Contains("5.2424", _out.ToString());
    }

    [Test]
    public async Task StartOfYearLooksAtThePreviousYearAndItsOldNamespace()
    {
        Check.Equal(0, await Run("EUR", "--date", "2026-01-02"));
        Check.Contains("published on 2025-12-31", _out.ToString());
        Check.Equal(3, _paths.Count);
    }

    [Test]
    public async Task JsonOutputParses()
    {
        Check.Equal(0, await Run("EUR", "--json"));
        var json = JsonElement.Parse(_out.ToString());
        Check.Equal("2026-12-29", json.GetProperty("published_on").GetString());
        Check.Equal(5.1111m, json.GetProperty("rates")[0].GetProperty("ron").GetDecimal());
    }

    [Test]
    public async Task UnknownCurrencyExitsOne()
    {
        Check.Equal(1, await Run("EUR", "XXX"));
        Check.Contains("no XXX rate", _error.ToString());
        Check.Contains("5.1111", _out.ToString());
    }

    [Test]
    public async Task BadInputMakesNoRequest()
    {
        string[][] cases = [["EURO"], ["E1R"], ["--date", "1999-01-01"], ["--date", "2027-01-01"], ["--date", "1.12.2026"], ["--what"]];
        foreach (var args in cases)
        {
            Check.Equal(2, await Run(args));
        }

        Check.Equal(0, _paths.Count);
    }

    [Test]
    public async Task ServerErrorsAreRetriedThenFail()
    {
        _respond = _ => (HttpStatusCode.BadGateway, string.Empty);
        Check.Equal(3, await Run("EUR"));
        Check.Equal(3, _paths.Count);
    }

    [Test]
    public async Task UnexpectedContentIsAFailure()
    {
        string[] bodies =
        [
            "<html>busy</html>", "not xml", "<DataSet><Cube date=\"2026-12-29\"/></DataSet>",
            "<DataSet><Cube date=\"2026-12-29\"><Rate currency=\"EUR\">5,11</Rate></Cube></DataSet>",
            "<DataSet><Cube date=\"2026-12-29\"><Rate>5.11</Rate></Cube></DataSet>",
            "<!DOCTYPE x [<!ENTITY a \"b\">]><DataSet/>",
        ];
        foreach (var body in bodies)
        {
            _respond = _ => (HttpStatusCode.OK, body);
            Check.Equal(3, await Run("EUR"));
        }

        Check.Equal(string.Empty, _out.ToString());
    }
}
