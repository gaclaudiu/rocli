namespace Rocli.Core;

/// <summary>A small parser for "--name value", "--flag" and positional arguments.</summary>
public sealed class Arguments
{
    private readonly Dictionary<string, string> _options = new(StringComparer.Ordinal);
    private readonly HashSet<string> _flags = new(StringComparer.Ordinal);
    private readonly List<string> _positional = [];

    public IReadOnlyList<string> Positional => _positional;

    public static Arguments Parse(IReadOnlyList<string> args, IReadOnlyCollection<string> options, IReadOnlyCollection<string> flags)
    {
        var result = new Arguments();
        for (var i = 0; i < args.Count; i++)
        {
            var token = args[i];
            if (!token.StartsWith('-'))
            {
                result._positional.Add(token);
            }
            else if (flags.Contains(token))
            {
                result._flags.Add(token);
            }
            else if (options.Contains(token))
            {
                if (i + 1 >= args.Count || args[i + 1].StartsWith("--", StringComparison.Ordinal))
                {
                    throw new UsageException($"{token} needs a value.");
                }

                if (!result._options.TryAdd(token, args[++i]))
                {
                    throw new UsageException($"{token} was given twice.");
                }
            }
            else
            {
                throw new UsageException($"Unknown option: {token}");
            }
        }

        return result;
    }

    public string? Option(string name) => _options.GetValueOrDefault(name);

    public bool Flag(string name) => _flags.Contains(name);
}
