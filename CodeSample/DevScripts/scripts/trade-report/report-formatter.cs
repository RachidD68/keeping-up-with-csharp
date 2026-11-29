// ╔══════════════════════════════════════════════════════════╗
// ║  Trade Report — Formatter                               ║
// ║  Included by main.cs via #:include                      ║
// ╚══════════════════════════════════════════════════════════╝

using System.Globalization;
using System.Text;

/// <summary>Renders the ticker summary as a fixed-width text table.</summary>
static class ReportFormatter
{
    public static string Render(DateOnly day, IReadOnlyList<TickerTotal> rows)
    {
        var culture = CultureInfo.InvariantCulture;
        var report = new StringBuilder();

        report.AppendLine(culture, $"Trade report for {day:yyyy-MM-dd} ({rows.Count} tickers)");
        report.AppendLine("  Ticker   Trades        Notional");
        report.AppendLine("  ──────   ──────   ─────────────");

        foreach (var row in rows)
            report.AppendLine(culture, $"  {row.Ticker,-6}   {row.TradeCount,6}   {row.Total,13:N2}");

        report.Append(culture, $"  Grand total       {rows.Sum(r => r.Total),13:N2}");
        return report.ToString();
    }
}
