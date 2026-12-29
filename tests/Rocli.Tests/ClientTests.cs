using System.Net;
using Rocli.Verifirma;

namespace Rocli.Tests;

public class ClientTests
{
    private static readonly DateOnly Day = new(2026, 12, 29);
    private const long Id = 14399840;

    private static (AnafClient Client, FakeHandler Handler, FakeTime Time) Create(Func<int, string, (HttpStatusCode, string)> respond)
    {
        var handler = new FakeHandler(respond);
        var time = new FakeTime();
        return (new AnafClient(new HttpClient(handler), AnafClient.DefaultEndpoint, time, time.Delay), handler, time);
    }

    private static Task<ChunkResult> Lookup(AnafClient client) => client.LookupAsync([Id], Day, CancellationToken.None);

    [Test]
    public async Task SendsTheDocumentedRequestAndReadsTheAnswer()
    {
        var (client, handler, _) = Create((_, body) => (HttpStatusCode.OK, Fake.AllFound(body)));
        var result = await Lookup(client);
        Check.Equal("[{\"cui\":14399840,\"data\":\"2026-12-29\"}]", handler.Requests[0]);
        Check.Equal("EXEMPLU SRL", result.Found[Id].Name);
        Check.True(result.Found[Id].VatPayer);
        Check.Equal(new DateOnly(2020, 1, 15), result.Found[Id].RegisteredOn);
    }

    [Test]
    public async Task WaitsBetweenRequests()
    {
        var (client, _, time) = Create((_, body) => (HttpStatusCode.OK, Fake.AllFound(body)));
        await Lookup(client);
        await Lookup(client);
        Check.Equal(1, time.Delays.Count);
        Check.True(time.Delays[0] >= TimeSpan.FromSeconds(1));
    }

    [Test]
    public async Task RetriesServerErrorsThenSucceeds()
    {
        var (client, handler, _) = Create((n, body) => n < 3 ? (HttpStatusCode.BadGateway, "") : (HttpStatusCode.OK, Fake.AllFound(body)));
        await Lookup(client);
        Check.Equal(3, handler.Requests.Count);
    }

    [Test]
    public async Task GivesUpAfterThreeRetries()
    {
        var (client, handler, _) = Create((_, _) => (HttpStatusCode.InternalServerError, ""));
        await Check.ThrowsAsync<AnafException>(() => Lookup(client));
        Check.Equal(4, handler.Requests.Count);
    }

    [Test]
    public async Task RetriesTimeoutsAndNetworkErrors()
    {
        var (client, handler, _) = Create((n, body) => n switch
        {
            1 => throw new TaskCanceledException(),
            2 => throw new HttpRequestException("offline"),
            _ => (HttpStatusCode.OK, Fake.AllFound(body)),
        });
        await Lookup(client);
        Check.Equal(3, handler.Requests.Count);
    }

    [Test]
    public async Task DoesNotRetryBadRequest()
    {
        var (client, handler, _) = Create((_, _) => (HttpStatusCode.BadRequest, ""));
        await Check.ThrowsAsync<AnafException>(() => Lookup(client));
        Check.Equal(1, handler.Requests.Count);
    }

    [Test]
    public async Task NotFoundStatusWithBodyMeansNotFound()
    {
        var (client, _, _) = Create((_, _) => (HttpStatusCode.NotFound, Fake.Response([], Id)));
        Check.True((await Lookup(client)).NotFound.Contains(Id));
    }

    [Test]
    public async Task UnexpectedShapesAreFailuresNotAnswers()
    {
        var bodies = new[]
        {
            "<html>Request Rejected</html>",
            "{}",
            "{\"found\":[],\"notFound\":[]}",
            Fake.Response([new { date_generale = new { cui = Id, denumire = "X" } }]),
        };
        foreach (var body in bodies)
        {
            var (client, _, _) = Create((_, _) => (HttpStatusCode.OK, body));
            await Check.ThrowsAsync<AnafException>(() => Lookup(client));
        }
    }
}
