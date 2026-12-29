using System.Reflection;
using Rocli.Core;
using Rocli.Verifirma;

namespace Rocli;

/// <summary>Routes "rocli &lt;command&gt; ..." and turns errors into exit codes.</summary>
public sealed class CliApp(IReadOnlyList<ICommand> commands)
{
    public async Task<int> RunAsync(IReadOnlyList<string> args, CommandContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(context);
        if (args.Count == 0 || args[0] is "-h" or "--help")
        {
            WriteHelp(context.Out);
            return args.Count == 0 ? ExitCodes.Usage : ExitCodes.Success;
        }

        if (args[0] == "--version")
        {
            context.Out.WriteLine(typeof(CliApp).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion);
            return ExitCodes.Success;
        }

        var command = commands.FirstOrDefault(c => c.Name == args[0]);
        if (command is null)
        {
            context.Error.WriteLine($"Unknown command: {args[0]}");
            WriteHelp(context.Error);
            return ExitCodes.Usage;
        }

        var rest = args.Skip(1).ToList();
        if (rest.Contains("-h") || rest.Contains("--help"))
        {
            context.Out.WriteLine(command.Help);
            return ExitCodes.Success;
        }

        try
        {
            return await command.RunAsync(rest, context, cancellationToken).ConfigureAwait(false);
        }
        catch (UsageException ex)
        {
            context.Error.WriteLine(ex.Message);
            return ExitCodes.Usage;
        }
        catch (AnafException ex)
        {
            context.Error.WriteLine(ex.Message);
            return ExitCodes.ServiceFailure;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            context.Error.WriteLine(ex.Message);
            return ExitCodes.Usage;
        }
    }

    private void WriteHelp(TextWriter writer)
    {
        writer.WriteLine("rocli - command-line tools for Romanian public services (unofficial)");
        writer.WriteLine();
        writer.WriteLine("Usage: rocli <command> [options]");
        writer.WriteLine();
        foreach (var command in commands)
        {
            writer.WriteLine($"  {command.Name,-12}{command.Summary}");
        }

        writer.WriteLine();
        writer.WriteLine("Run 'rocli <command> --help' for details.");
    }
}
