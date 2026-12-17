using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Tagalong.Client.Components.Shared;

/// <summary>Shows a recovery code once, with a copy button and a warning.</summary>
public partial class RecoveryCodeNotice : ComponentBase
{
    public RecoveryCodeNotice(IJSRuntime jS)
    {
        JS = jS;
    }

    private readonly IJSRuntime JS;

    [Parameter, EditorRequired] public string Code { get; set; } = string.Empty;

    [Parameter] public EventCallback OnDone { get; set; }

    private bool copied;

    private async Task CopyAsync()
    {
        try
        {
            await JS.InvokeVoidAsync("navigator.clipboard.writeText", Code);
            copied = true;
        }
        catch (JSException)
        {
            // Not allowed by the browser. The code is on screen and can be selected by hand.
        }
    }
}
