using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Rocli.Core;

namespace Rocli.Verifirma;

internal static class Output
{
    private static readonly string[] Columns =
    [
        "input", "cui", "status", "reason", "name", "address", "vat_payer", "vat_on_collection",
        "inactive", "split_vat", "efactura", "registered_on", "checked_on",
    ];

    private static object?[] Cells(LookupResult r, DateOnly checkedOn) =>
    [
        r.Input,
        r.Cui?.ToString(CultureInfo.InvariantCulture),
        StatusName(r.Status),
        r.Reason,
        r.Company?.Name,
        r.Company?.Address,
        r.Company?.VatPayer,
        r.Company?.VatOnCollection,
        r.Company?.Inactive,
        r.Company?.SplitVat,
        r.Company?.EFactura,
        r.Company?.RegisteredOn,
        r.Status is LookupStatus.Found or LookupStatus.NotFound ? checkedOn : null,
    ];

    private static string StatusName(LookupStatus status) => status switch
    {
        LookupStatus.Found => "found",
        LookupStatus.NotFound => "not_found",
        LookupStatus.Invalid => "invalid",
        _ => "failed",
    };

    private static string Plain(object? value) => value switch
    {
        null => string.Empty,
        bool b => b ? "true" : "false",
        DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty,
    };

    public static void Table(TextWriter writer, Company company, DateOnly checkedOn)
    {
        static string YesNo(bool value) => value ? "yes" : "no";

        // Remote text goes to a terminal, so control characters (escape sequences) are dropped.
        static string Safe(string value) => new(value.Where(c => !char.IsControl(c)).ToArray());

        writer.WriteLine($"Name                  {Safe(company.Name)}");
        writer.WriteLine($"CUI                   {company.Cui}");
        writer.WriteLine($"Address               {Safe(company.Address)}");
        writer.WriteLine($"Registered on         {Plain(company.RegisteredOn)}");
        writer.WriteLine($"VAT payer             {YesNo(company.VatPayer)}");
        writer.WriteLine($"VAT on collection     {YesNo(company.VatOnCollection)}");
        writer.WriteLine($"Inactive              {YesNo(company.Inactive)}");
        writer.WriteLine($"Split VAT             {YesNo(company.SplitVat)}");
        writer.WriteLine($"RO e-Factura register {YesNo(company.EFactura)}");
        writer.WriteLine($"Checked for           {Plain(checkedOn)}");
    }

    public static string Json(IReadOnlyList<LookupResult> results, DateOnly checkedOn, bool single)
    {
        using var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer, new JsonWriterOptions { Indented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            if (!single)
            {
                json.WriteStartArray();
            }

            foreach (var result in results)
            {
                json.WriteStartObject();
                var cells = Cells(result, checkedOn);
                for (var i = 0; i < Columns.Length; i++)
                {
                    switch (cells[i])
                    {
                        case null:
                            json.WriteNull(Columns[i]);
                            break;
                        case bool b:
                            json.WriteBoolean(Columns[i], b);
                            break;
                        default:
                            json.WriteString(Columns[i], Plain(cells[i]));
                            break;
                    }
                }

                json.WriteEndObject();
            }

            if (!single)
            {
                json.WriteEndArray();
            }
        }

        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    /// <summary>Writes to a temporary file first so a failure never leaves half a report.</summary>
    public static void Save(string path, IReadOnlyList<LookupResult> results, DateOnly checkedOn)
    {
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            switch (Path.GetExtension(path).ToUpperInvariant())
            {
                case ".XLSX":
                    using (var stream = File.Create(temporary))
                    {
                        Xlsx.Write(stream, Columns, results.Select(r => (IReadOnlyList<object?>)Cells(r, checkedOn)));
                    }

                    break;
                case ".JSON":
                    File.WriteAllText(temporary, Json(results, checkedOn, single: false), new UTF8Encoding(false));
                    break;
                default:
                    var csv = new StringBuilder().Append(string.Join(',', Columns)).Append("\r\n");
                    foreach (var result in results)
                    {
                        csv.Append(string.Join(',', Cells(result, checkedOn).Select(c => Csv.Escape(Plain(c))))).Append("\r\n");
                    }

                    // The BOM makes Excel read Romanian diacritics correctly.
                    File.WriteAllText(temporary, csv.ToString(), new UTF8Encoding(true));
                    break;
            }

            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}
