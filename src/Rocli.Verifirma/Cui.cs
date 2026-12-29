using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Rocli.Verifirma;

public static class Cui
{
    private const string Weights = "753217532";

    /// <summary>Accepts "14399840", "RO14399840" or "ro 14 399 840" and checks the control digit.</summary>
    public static bool TryParse(string? input, out long cui, [NotNullWhen(false)] out string? error)
    {
        cui = 0;
        var text = (input ?? string.Empty).Replace(" ", string.Empty, StringComparison.Ordinal).Trim();
        if (text.StartsWith("RO", StringComparison.OrdinalIgnoreCase))
        {
            text = text[2..];
        }

        if (text.Length == 0 || !text.All(char.IsAsciiDigit))
        {
            error = "not a number";
            return false;
        }

        if (text.Length is < 2 or > 10 || text[0] == '0')
        {
            error = "must have 2 to 10 digits and not start with 0";
            return false;
        }

        var body = text[..^1].PadLeft(Weights.Length, '0');
        var sum = 0;
        for (var i = 0; i < Weights.Length; i++)
        {
            sum += (body[i] - '0') * (Weights[i] - '0');
        }

        if (sum * 10 % 11 % 10 != text[^1] - '0')
        {
            error = "wrong check digit";
            return false;
        }

        cui = long.Parse(text, CultureInfo.InvariantCulture);
        error = null;
        return true;
    }
}
