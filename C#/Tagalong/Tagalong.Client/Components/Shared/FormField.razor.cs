using System.Linq.Expressions;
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

public partial class FormField<TValue> : ComponentBase
{
    /// <summary>The label text, e.g. "Trip name".</summary>
    [Parameter, EditorRequired] public string Label { get; set; } = "";

    /// <summary>Same id as the input inside – clicking the label then focuses the input.</summary>
    [Parameter] public string? Id { get; set; }

    /// <summary>Shows a cherry * after the label.</summary>
    [Parameter] public bool Required { get; set; }

    /// <summary>Shows "(optional)" when not required. Turn off on Log in / Sign up, where everything is required anyway.</summary>
    [Parameter] public bool ShowOptional { get; set; } = true;

    /// <summary>Small grey text under the input, e.g. "Everyone in the trip can see the destination."</summary>
    [Parameter] public string? Hint { get; set; }

    /// <summary>The model property, e.g. () => model.Name – shows its validation error under the field.</summary>
    [Parameter] public Expression<Func<TValue>>? For { get; set; }

    /// <summary>The input itself (InputText, InputDate, InputNumber, InputTextArea …).</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }
}
