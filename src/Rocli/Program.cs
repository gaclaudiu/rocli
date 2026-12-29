using System.Text;
using Rocli;
using Rocli.Core;
using Rocli.Curs;
using Rocli.Verifirma;

Console.OutputEncoding = new UTF8Encoding(false);

// Test hooks: let end-to-end tests point the real binary at a local fake. Loopback only.
var bnrAddress = BnrClient.DefaultBaseAddress;
if (Uri.TryCreate(Environment.GetEnvironmentVariable("ROCLI_BNR_URL"), UriKind.Absolute, out var localBnr) && localBnr.IsLoopback)
{
    bnrAddress = localBnr;
}

var endpoint = AnafClient.DefaultEndpoint;
if (Uri.TryCreate(Environment.GetEnvironmentVariable("ROCLI_ANAF_URL"), UriKind.Absolute, out var local) && local.IsLoopback)
{
    endpoint = local;
}

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cancellation.Cancel();
};

using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
var client = new AnafClient(http, endpoint, TimeProvider.System, Task.Delay);
var bnr = new BnrClient(http, bnrAddress, Task.Delay);
var app = new CliApp([new VerifirmaCommand(client, TimeProvider.System), new CursCommand(bnr, TimeProvider.System)]);

try
{
    return await app.RunAsync(args, new CommandContext(Console.Out, Console.Error), cancellation.Token);
}
catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
{
    Console.Error.WriteLine("Cancelled.");
    return ExitCodes.ServiceFailure;
}
