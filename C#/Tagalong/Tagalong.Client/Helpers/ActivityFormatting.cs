using System.Globalization;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Helpers;

// Shared text formatting for activities – used by ActivityCard (and later the calendar).
public static class ActivityFormatting
{
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture; // "da-DK" for Danish day/month names

    // "Sat 5 Dec · 16:00 – 19:00", "Sat 5 Dec", "16:00", or null when nothing is set
    public static string? When(ActivityDto a)
    {
        var date = a.Date?.ToString("ddd d MMM", Culture);

        string? time = (a.StartTime, a.EndTime) switch
        {
            ({ } s, { } e) => $"{s.ToString("HH:mm", Culture)} – {e.ToString("HH:mm", Culture)}",
            ({ } s, null)  => s.ToString("HH:mm", Culture),
            (null, { } e)  => $"until {e.ToString("HH:mm", Culture)}",
            _              => null
        };

        var parts = new[] { date, time }.Where(p => !string.IsNullOrWhiteSpace(p));
        var result = string.Join(" · ", parts);
        return result.Length == 0 ? null : result;
    }

    // "Gendarmenmarkt · 25 kr / person", "Free" when price is 0, or null when nothing is set
    public static string? Details(ActivityDto a)
    {
        string? price = a.PricePerPerson switch
        {
            null => null,
            0    => "Free",
            var p => $"{p.Value.ToString("0.##", Culture)} kr / person"
        };

        var parts = new[] { a.Location, price }.Where(p => !string.IsNullOrWhiteSpace(p));
        var result = string.Join(" · ", parts);
        return result.Length == 0 ? null : result;
    }

    // Ids of activities whose time overlaps another activity on the same date.
    // Activities without a date or start time are never counted as overlapping.
    // An activity without an end time is treated as lasting 1 hour.
    public static HashSet<int> FindOverlapping(IEnumerable<ActivityDto> activities)
    {
        var timed = activities
            .Where(a => a.Date is not null && a.StartTime is not null)
            .Select(a => (a.Id, Date: a.Date!.Value,
                          Start: a.StartTime!.Value,
                          End: a.EndTime ?? a.StartTime!.Value.AddHours(1)))
            .ToList();

        var result = new HashSet<int>();
        for (int i = 0; i < timed.Count; i++)
        for (int j = i + 1; j < timed.Count; j++)
        {
            var a = timed[i];
            var b = timed[j];
            if (a.Date == b.Date && a.Start < b.End && b.Start < a.End)
            {
                result.Add(a.Id);
                result.Add(b.Id);
            }
        }
        return result;
    }
}
