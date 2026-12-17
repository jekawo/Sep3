using System.Globalization;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Helpers;

/// <summary>The texts on a TravelCard and the day headings on the Travel list.</summary>
public static class TravelFormatting
{
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    /// <summary>"Fri 4 Dec"</summary>
    public static string DayHeading(DateOnly date) => date.ToString("ddd d MMM", Culture);

    /// <summary>"Copenhagen H → Berlin Hbf", or "Meet at Copenhagen H" for an agreement without a To.</summary>
    public static string Route(TravelBookingDto travel)
    {
        if (!string.IsNullOrWhiteSpace(travel.To))
            return $"{travel.From} → {travel.To}";

        return travel.Kind == TravelKind.Agreement ? $"Meet at {travel.From}" : travel.From;
    }

    /// <summary>
    /// "07:42 → 14:31" with both times. With only one: "Meet 09:30" for an agreement that goes
    /// somewhere ("Hotel Adlon → Brandenburger Tor"), else just "07:10". null without times.
    /// </summary>
    public static string? Times(TravelBookingDto travel)
    {
        if (travel.DepartureTime is not TimeOnly departure)
            return travel.ArrivalTime is TimeOnly arrival ? $"Arrives {Time(arrival)}" : null;

        if (travel.ArrivalTime is TimeOnly arrives)
            return $"{Time(departure)} → {Time(arrives)}";

        var isMeetUpToSomewhere = travel.Kind == TravelKind.Agreement && !string.IsNullOrWhiteSpace(travel.To);
        return isMeetUpToSomewhere ? $"Meet {Time(departure)}" : Time(departure);
    }

    /// <summary>Formats a time as hours and minutes.</summary>
    public static string Time(TimeOnly time) => time.ToString("HH:mm", Culture);

    /// <summary>"1 file", "3 files"</summary>
    public static string FilesLabel(int count) => count == 1 ? "1 file" : $"{count} files";

    /// <summary>"PDF · 240 KB" – the line under a file name in the form.</summary>
    public static string FileDetails(string fileName, long sizeBytes)
    {
        var extension = Path.GetExtension(fileName).TrimStart('.').ToUpperInvariant();
        var type = string.IsNullOrEmpty(extension) ? "File" : extension;
        return $"{type} · {FileSize(sizeBytes)}";
    }

    /// <summary>"240 KB", "1.2 MB"</summary>
    public static string FileSize(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} B",
        < 1024 * 1024 => $"{Math.Max(1, bytes / 1024)} KB",
        _ => (bytes / (1024d * 1024)).ToString("0.#", Culture) + " MB"
    };

    /// <summary>The cards in date order, earliest time first. A card without a time comes first that day.</summary>
    public static List<IGrouping<DateOnly, TravelBookingDto>> GroupByDay(IEnumerable<TravelBookingDto> travels) =>
        travels
            .OrderBy(t => t.Date)
            .ThenBy(t => t.DepartureTime ?? t.ArrivalTime)
            .ThenBy(t => t.Id)
            .GroupBy(t => t.Date)
            .ToList();
}
