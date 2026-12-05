using System.Text;
using TableReserve.Core.Interfaces;
using TableReserve.Core.Models;

namespace TableReserve.Core.Services;

/// <summary>Generic CSV writer (file I/O via StreamWriter) driven by column delegates.</summary>
public class CsvExportService : ICsvExportService
{
    public byte[] Export<T>(IEnumerable<T> rows, IReadOnlyList<CsvColumn<T>> columns)
    {
        using var stream = new MemoryStream();
        using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
        {
            writer.WriteLine(string.Join(",", columns.Select(c => Escape(c.Header))));
            foreach (var row in rows)
                writer.WriteLine(string.Join(",", columns.Select(c => Escape(c.Value(row)))));
        }
        return stream.ToArray();
    }

    public byte[] ExportPeakHours(IEnumerable<PeakHourRow> rows) =>
        Export(rows, new List<CsvColumn<PeakHourRow>>
        {
            new("Slot start", r => r.SlotStart.ToString("HH:mm")),
            new("Reservations", r => r.Reservations.ToString()),
            new("Covers", r => r.Covers.ToString())
        });

    /// <summary>Quotes cells that need it and defuses spreadsheet formulas (CSV injection).</summary>
    public static string Escape(string value)
    {
        if (value.Length > 0 && "=+-@".Contains(value[0]) && !decimal.TryParse(value, out _))
            value = "'" + value;

        return value.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0
            ? "\"" + value.Replace("\"", "\"\"") + "\""
            : value;
    }
}
