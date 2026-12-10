using System.Globalization;

namespace Tagalong.Client.Helpers;

/// <summary>
/// Formats amounts in kroner the Danish way: "." between thousands, "," before decimals.
/// </summary>
/// <remarks>
/// The separators are set by hand instead of using the "da-DK" culture. The app runs with
/// InvariantGlobalization, so it does not download any culture data, which makes WebAssembly
/// start faster. The result is the same on every computer, whatever language it is set to.
/// </remarks>
public static class Kroner
{
    private static readonly NumberFormatInfo Danish = new()
    {
        NumberGroupSeparator = ".",
        NumberDecimalSeparator = ",",
        NegativeSign = "-"
    };

    /// <summary>Whole kroner: 1720 → "1.720", -160 → "-160", 1234.5 → "1.235".</summary>
    public static string Whole(decimal amount) =>
        Math.Round(amount, 0, MidpointRounding.AwayFromZero).ToString("N0", Danish);
}
