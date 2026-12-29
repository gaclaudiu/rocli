namespace Rocli.Core;

/// <summary>Process exit codes shared by every command.</summary>
public static class ExitCodes
{
    public const int Success = 0;
    public const int SomeNotFound = 1;
    public const int Usage = 2;
    public const int ServiceFailure = 3;
}

/// <summary>Where a command writes: data to <see cref="Out"/>, everything else to <see cref="Error"/>.</summary>
public sealed record CommandContext(TextWriter Out, TextWriter Error);

public interface ICommand
{
    string Name { get; }

    string Summary { get; }

    string Help { get; }

    Task<int> RunAsync(IReadOnlyList<string> args, CommandContext context, CancellationToken cancellationToken);
}

/// <summary>Thrown for bad command lines and unusable input files.</summary>
public sealed class UsageException : Exception
{
    public UsageException()
    {
    }

    public UsageException(string message)
        : base(message)
    {
    }

    public UsageException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
