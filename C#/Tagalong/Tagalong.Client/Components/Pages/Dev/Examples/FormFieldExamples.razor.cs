using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using Microsoft.JSInterop;
using Tagalong.Client;
using Tagalong.Client.Components.Layout;
using Tagalong.Client.Components.Shared;
using Tagalong.Client.Helpers;
using Tagalong.Client.Models;
using Tagalong.Client.Services;
using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Pages.Dev.Examples;

public partial class FormFieldExamples : ComponentBase
{
    private ExampleModel example = new();

    private class ExampleModel
    {
        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Please enter a name.")]
        public string? Name { get; set; }
        public string? Destination { get; set; }
    }
}
