using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Tagalong.Contracts.Request;

namespace WebApi.Extensions;

public static class EmergencyContactValidation
{
    private const int MaxName = 100;
    private const int MaxRelation = 50;
    private static readonly Regex PhonePattern = new(@"\A\+?[0-9]{8,15}\z");

    public static bool Validate(this AddEmergencyContactRequest request, ModelStateDictionary modelState)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        var phone = (request.Phone ?? string.Empty).Replace(" ", "");

        if (name.Length == 0)
        {
            modelState.AddModelError(nameof(request.Name), "Navn er påkrævet.");
        }
        else if (name.Length > MaxName)
        {
            modelState.AddModelError(nameof(request.Name), $"Navn må højst være {MaxName} tegn.");
        }

        if (!PhonePattern.IsMatch(phone))
        {
            modelState.AddModelError(nameof(request.Phone), "Telefonnummer skal have 8-15 cifre.");
        }

        if (request.Relation is { } relation && relation.Trim().Length > MaxRelation)
        {
            modelState.AddModelError(nameof(request.Relation), $"Relation må højst være {MaxRelation} tegn.");
        }

        return modelState.IsValid;
    }
}