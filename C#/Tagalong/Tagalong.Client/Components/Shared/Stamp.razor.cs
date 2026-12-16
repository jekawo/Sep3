using System.Net.Http;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using Microsoft.JSInterop;
using Tagalong.Client;
using Tagalong.Client.Components.Layout;
using Tagalong.Client.Components.Pages.Dev.Examples;
using Tagalong.Client.Helpers;
using Tagalong.Client.Models;
using Tagalong.Client.Services;
using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Shared;

public partial class Stamp : ComponentBase
{
    public enum StampColor { Pink, Cyan, Lime, Cherry }

    public enum StampSize { Small, Medium, Large }

    [Parameter] public string Label { get; set; } = "";

    [Parameter] public StampColor Color { get; set; } = StampColor.Pink;

    [Parameter] public StampSize Size { get; set; } = StampSize.Medium;
    
    [Parameter] public int Rotation { get; set; } = -6;

    private string SizeClass => Size.ToString().ToLowerInvariant();

    private string ColorClass => Color.ToString().ToLowerInvariant();

    // The CSS shrinks the label so its longest word always fits, since words are never split.
    private int LongestWord => Label.Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Select(word => word.Length)
        .DefaultIfEmpty(1)
        .Max();

    private static readonly StampColor[] Colors = Enum.GetValues<StampColor>();

    // Same trip id always gives the same colour.
    public static StampColor ColorFor(long id)
    {
        var index = ((id % Colors.Length) + Colors.Length) % Colors.Length;

        return Colors[(int)index];
    }

    // "Berlin, Tyskland" → "BERLIN". Without a destination, uses the first word
    // of the fallback: "Weekend somewhere" → "WEEKEND".
    public static string LabelFor(string? destination, string fallback)
    {
        if (!string.IsNullOrWhiteSpace(destination))
            return destination.Split(',')[0].Trim().ToUpperInvariant();

        var words = (fallback ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return words.Length > 0 ? words[0].ToUpperInvariant() : "";
    }
}
