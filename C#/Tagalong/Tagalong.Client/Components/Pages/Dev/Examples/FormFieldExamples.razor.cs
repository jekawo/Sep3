using Microsoft.AspNetCore.Components;

namespace Tagalong.Client.Components.Pages.Dev.Examples;

/// <summary>Component gallery examples for FormField.</summary>
public partial class FormFieldExamples : ComponentBase
{
    private readonly ExampleModel example = new();

    private class ExampleModel
    {
        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Please enter a name.")]
        public string? Name { get; set; }
        public string? Destination { get; set; }
    }
}
