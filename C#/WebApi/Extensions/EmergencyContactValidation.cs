using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Tagalong.Contracts.Request;

namespace WebApi.Extensions;

/// <summary>Input checks for emergency contact requests.</summary>
public static class EmergencyContactValidation
{
    private const int MaxName = 100;
    private const int MaxRelation = 50;
    private static readonly Regex PhonePattern = new(@"\A\+?[0-9]{8,15}\z");

    /// <summary>Checks the request and records each problem in the model state.</summary>
    public static bool Validate(this AddEmergencyContactRequest request, ModelStateDictionary modelState)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        var phone = (request.Phone ?? string.Empty).Replace(" ", "");

        if (name.Length == 0)
        {
            modelState.AddModelError(nameof(request.Name), "Name is required.");
        }
        else if (name.Length > MaxName)
        {
            modelState.AddModelError(nameof(request.Name), $"Name must be at most {MaxName} characters.");
        }

        if (!PhonePattern.IsMatch(phone))
        {
            modelState.AddModelError(nameof(request.Phone), "Phone number must have 8-15 digits.");
        }

        if (request.Relation is { } relation && relation.Trim().Length > MaxRelation)
        {
            modelState.AddModelError(nameof(request.Relation), $"Relation must be at most {MaxRelation} characters.");
        }

        return modelState.IsValid;
    }
}