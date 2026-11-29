using System.Text;
using SaigonBite.Business.Reports;

namespace SaigonBite.Web.Controllers.Admin;

public static class ReportFilters
{
    // Default range: the current month up to today (Vietnam time).
    public static ReportFilter Build(DateTime vietnamNow, DateOnly? from, DateOnly? to, int? hubId)
    {
        var today = DateOnly.FromDateTime(vietnamNow);
        var f = new ReportFilter(from ?? new DateOnly(today.Year, today.Month, 1), to ?? today, hubId);
        return f.To < f.From ? f with { To = f.From } : f;
    }

    // UTF-8 with BOM so Excel opens Vietnamese names correctly.
    public static byte[] Csv(StringBuilder sb) => Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
}
