using Rocli.Core;
using Rocli.Verifirma;

namespace Rocli.Tests;

public class CuiTests
{
    [Test]
    public void AcceptsPrefixSpacesAndAnyCase()
    {
        foreach (var input in new[] { "14399840", "RO14399840", "ro 14 399 840", " Ro14399840 " })
        {
            Check.True(Cui.TryParse(input, out var cui, out _), input);
            Check.Equal(14399840L, cui);
        }
    }

    [Test]
    public void RejectsBadInput()
    {
        foreach (var input in new[] { "", "RO", "abc", "1", "12345678901", "014399840", "14399841", "-14399840", "１４３９９８４０" })
        {
            Check.True(!Cui.TryParse(input, out _, out var error), "rejects " + input);
            Check.True(error is not null);
        }
    }
}

public class CsvTests
{
    [Test]
    public void ReadsQuotesSemicolonsBomAndBlankLines()
    {
        var rows = Csv.Parse("\uFEFFname;cui\r\n\"Unu; \"\"SRL\"\"\";14399840\r\n\r\ndoi;RO1\n");
        Check.Equal(3, rows.Count);
        Check.Equal("name", rows[0][0]);
        Check.Equal("Unu; \"SRL\"", rows[1][0]);
        Check.Equal("RO1", rows[2][1]);
    }

    [Test]
    public async Task UnclosedQuoteIsAnError() =>
        await Check.ThrowsAsync<UsageException>(() => Task.FromResult(Csv.Parse("cui\n\"14399840")));

    [Test]
    public void EscapesDelimitersAndFormulas()
    {
        Check.Equal("\"a,b\"", Csv.Escape("a,b"));
        Check.Equal("'=1+1", Csv.Escape("=1+1"));
        Check.Equal("'@x", Csv.Escape("@x"));
    }
}
