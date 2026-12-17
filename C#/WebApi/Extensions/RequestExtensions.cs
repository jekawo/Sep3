using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Tagalong.Contracts.Request;

namespace WebApi.Extensions;

/// <summary>
/// Each Validate method records its failures in the model state and returns true
/// when the request is valid and the model state has no errors.
/// </summary>
public static class RequestExtensions
{
    private const string PasswordRule =
        "Password must be at least 6 characters with a lowercase letter, an uppercase letter, a digit and a symbol.";

    private const string EmailRule = "A valid email address is required.";
    private const string TimeOrderRule = "End time cannot be before start time.";
    private const string UsernameRule = "User name cannot contain @.";
    private const int MaxInviteValidDays = 365;

    // A rough shape check (something@something.something), not proof that the address exists.
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");

    // Each (?=...) is a lookahead: it requires a character type somewhere in the text without
    // consuming it, so the order does not matter. [^\w\s] is the symbol rule. Note that \w
    // includes the underscore, so "_" does not count as a symbol.
    private static readonly Regex PasswordRegex = new(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^\w\s]).{6,}$");

    // An extension block (C# 14) adds methods to a type from outside it, so the shared contract
    // classes stay free of server logic. The compiler picks the Validate matching the request type.
    extension(CreateUserRequest request)
    {
        /// <summary>Checks the request and records each problem in the model state.</summary>
        public bool Validate(ModelStateDictionary modelState)
        {
            Require(modelState, request.Name, nameof(request.Name), "Name is required.");
            Require(modelState, request.Username, nameof(request.Username), "User name is required.");
            RejectAtSign(modelState, request.Username, nameof(request.Username));

            if (string.IsNullOrWhiteSpace(request.Password) || !PasswordRegex.IsMatch(request.Password))
            {
                modelState.AddModelError(nameof(request.Password), PasswordRule);
            }

            if (string.IsNullOrWhiteSpace(request.Email) || !EmailRegex.IsMatch(request.Email))
            {
                modelState.AddModelError(nameof(request.Email), EmailRule);
            }

            return modelState.IsValid;
        }
    }

    extension(UpdateUserRequest request)
    {
        /// <summary>Checks the request and records each problem in the model state.</summary>
        public bool Validate(ModelStateDictionary modelState)
        {
            Require(modelState, request.PreviousPassword, nameof(request.PreviousPassword),
                "Previous password is required.");

            // Empty fields are left unchanged, so only provided values are checked.
            RejectAtSign(modelState, request.Username, nameof(request.Username));

            if (!string.IsNullOrWhiteSpace(request.Password) && !PasswordRegex.IsMatch(request.Password))
            {
                modelState.AddModelError(nameof(request.Password), PasswordRule);
            }

            if (!string.IsNullOrWhiteSpace(request.Email) && !EmailRegex.IsMatch(request.Email))
            {
                modelState.AddModelError(nameof(request.Email), EmailRule);
            }

            return modelState.IsValid;
        }
    }

    extension(RecoverAccountRequest request)
    {
        /// <summary>Checks the request and records each problem in the model state.</summary>
        public bool Validate(ModelStateDictionary modelState)
        {
            Require(modelState, request.UsernameOrEmail, nameof(request.UsernameOrEmail),
                "Username or email is required.");
            Require(modelState, request.RecoveryCode, nameof(request.RecoveryCode), "Recovery code is required.");

            if (string.IsNullOrWhiteSpace(request.NewPassword) || !PasswordRegex.IsMatch(request.NewPassword))
            {
                modelState.AddModelError(nameof(request.NewPassword), PasswordRule);
            }

            return modelState.IsValid;
        }
    }

    extension(NewRecoveryCodeRequest request)
    {
        /// <summary>Checks the request and records each problem in the model state.</summary>
        public bool Validate(ModelStateDictionary modelState)
        {
            Require(modelState, request.Password, nameof(request.Password), "Password is required.");

            return modelState.IsValid;
        }
    }

    extension(LoginRequest request)
    {
        /// <summary>Checks the request and records each problem in the model state.</summary>
        public bool Validate(ModelStateDictionary modelState)
        {
            Require(modelState, request.UsernameOrEmail, nameof(request.UsernameOrEmail),
                "Username or email is required.");
            Require(modelState, request.Password, nameof(request.Password), "Password is required.");

            return modelState.IsValid;
        }
    }

    extension(RefreshTokenRequest request)
    {
        /// <summary>Checks the request and records each problem in the model state.</summary>
        public bool Validate(ModelStateDictionary modelState)
        {
            Require(modelState, request.RefreshToken, nameof(request.RefreshToken), "Refresh token is required.");

            return modelState.IsValid;
        }
    }

    extension(DeleteUserRequest request)
    {
        /// <summary>Checks the request and records each problem in the model state.</summary>
        public bool Validate(ModelStateDictionary modelState)
        {
            Require(modelState, request.Password, nameof(request.Password), "Password is required.");

            return modelState.IsValid;
        }
    }

    extension(CreateTripRequest request)
    {
        /// <summary>Checks the request and records each problem in the model state.</summary>
        public bool Validate(ModelStateDictionary modelState)
        {
            Require(modelState, request.Title, nameof(request.Title), "Title is required.");
            // Comparing nullable values gives false if either side is null,
            // so the order is only checked when both dates are given.
            if (request.EndDate < request.StartDate)
            {
                modelState.AddModelError(nameof(request.EndDate), "End date cannot be before start date.");
            }

            RequireNotNegative(modelState, request.Budget, nameof(request.Budget));

            return modelState.IsValid;
        }
    }

    extension(UpdateTripRequest request)
    {
        /// <summary>Checks the request and records each problem in the model state.</summary>
        public bool Validate(ModelStateDictionary modelState)
        {
            Require(modelState, request.Title, nameof(request.Title), "Title is required.");
            if (request.EndDate < request.StartDate)
            {
                modelState.AddModelError(nameof(request.EndDate), "End date cannot be before start date.");
            }

            RequireNotNegative(modelState, request.Budget, nameof(request.Budget));

            return modelState.IsValid;
        }
    }

    extension(SetBudgetRequest request)
    {
        /// <summary>Checks the request and records each problem in the model state.</summary>
        public bool Validate(ModelStateDictionary modelState)
        {
            RequireNotNegative(modelState, request.Budget, nameof(request.Budget));

            return modelState.IsValid;
        }
    }

    extension(CreateActivityRequest request)
    {
        /// <summary>Checks the request and records each problem in the model state.</summary>
        public bool Validate(ModelStateDictionary modelState)
        {
            Require(modelState, request.Title, nameof(request.Title), "Title is required.");
            RequireTimeOrder(modelState, request.StartTime, request.EndTime, nameof(request.EndTime));
            RequireNotNegative(modelState, request.PricePerPerson, nameof(request.PricePerPerson));
            RequireValidLink(modelState, request.Link, nameof(request.Link));

            return modelState.IsValid;
        }
    }

    extension(UpdateActivityRequest request)
    {
        /// <summary>Checks the request and records each problem in the model state.</summary>
        public bool Validate(ModelStateDictionary modelState)
        {
            Require(modelState, request.Title, nameof(request.Title), "Title is required.");
            RequireTimeOrder(modelState, request.StartTime, request.EndTime, nameof(request.EndTime));
            RequireNotNegative(modelState, request.PricePerPerson, nameof(request.PricePerPerson));
            RequireValidLink(modelState, request.Link, nameof(request.Link));

            return modelState.IsValid;
        }
    }

    // Only the shape of the expense is checked here. ExpenseService checks that the payer
    // and the participants are on the trip, since that needs the trip's members.
    extension(CreateExpenseRequest request)
    {
        /// <summary>Checks the request and records each problem in the model state.</summary>
        public bool Validate(ModelStateDictionary modelState)
        {
            Require(modelState, request.Title, nameof(request.Title), "Description is required.");

            if (request.Amount <= 0)
            {
                modelState.AddModelError(nameof(request.Amount), "Amount must be greater than 0.");
            }
            else if (decimal.Round(request.Amount, 2) != request.Amount)
            {
                modelState.AddModelError(nameof(request.Amount), "Amount can have at most 2 decimals.");
            }

            // IsDefined also catches numbers that are not a split type, such as 7.
            if (request.SplitType is not { } splitType || !Enum.IsDefined(splitType))
            {
                modelState.AddModelError(nameof(request.SplitType), "Choose whether the amount is the total or per person.");
            }

            if (request.Date is null)
            {
                modelState.AddModelError(nameof(request.Date), "Date is required.");
            }

            if (request.PaidBy <= 0)
            {
                modelState.AddModelError(nameof(request.PaidBy), "Choose who paid.");
            }

            // The list itself is null if the client sends "participantIds": null.
            if (request.ParticipantIds is null || request.ParticipantIds.Count == 0)
            {
                modelState.AddModelError(nameof(request.ParticipantIds),
                    "Choose at least one person to split between.");
            }
            else if (request.ParticipantIds.Distinct().Count() != request.ParticipantIds.Count)
            {
                modelState.AddModelError(nameof(request.ParticipantIds), "A person can only be chosen once.");
            }

            return modelState.IsValid;
        }
    }

    // Also covers UpdateTravelBookingRequest, which inherits from it. The limits match the form.
    extension(CreateTravelBookingRequest request)
    {
        /// <summary>Checks the request and records each problem in the model state.</summary>
        public bool Validate(ModelStateDictionary modelState)
        {
            // IsDefined also catches numbers that are not a kind or transport, such as 7.
            if (!Enum.IsDefined(request.Kind))
            {
                modelState.AddModelError(nameof(request.Kind), "Choose whether this is a booking or an agreement.");
            }

            if (request.Transport is not { } transport || !Enum.IsDefined(transport))
            {
                modelState.AddModelError(nameof(request.Transport), "Choose how you travel.");
            }

            Require(modelState, request.From, nameof(request.From), "Enter where you start or meet.");
            RequireMaxLength(modelState, request.From, 120, nameof(request.From));
            RequireMaxLength(modelState, request.To, 120, nameof(request.To));
            RequireMaxLength(modelState, request.Place, 200, nameof(request.Place));
            RequireMaxLength(modelState, request.Reference, 60, nameof(request.Reference));
            RequireMaxLength(modelState, request.Comment, 500, nameof(request.Comment));

            if (request.Date is null)
            {
                modelState.AddModelError(nameof(request.Date), "Choose a date.");
            }

            // Arrival before departure is allowed: a night train or a flight can arrive the next day.

            // The list itself is null if the client sends "travellerIds": null.
            if (request.TravellerIds is null || request.TravellerIds.Count == 0)
            {
                modelState.AddModelError(nameof(request.TravellerIds), "Choose at least one person who is travelling.");
            }

            return modelState.IsValid;
        }
    }

    extension(CreateInviteLinkRequest request)
    {
        /// <summary>Checks the request and records each problem in the model state.</summary>
        public bool Validate(ModelStateDictionary modelState)
        {
            RequireTripId(modelState, request.TripId, nameof(request.TripId));
            RequireValidDays(modelState, request.ValidDays, nameof(request.ValidDays));

            return modelState.IsValid;
        }
    }

    extension(AcceptInviteLinkRequest request)
    {
        /// <summary>Checks the request and records each problem in the model state.</summary>
        public bool Validate(ModelStateDictionary modelState)
        {
            Require(modelState, request.Token, nameof(request.Token), "Invite token is required.");

            return modelState.IsValid;
        }
    }

    extension(CreateDirectInviteRequest request)
    {
        /// <summary>Checks the request and records each problem in the model state.</summary>
        public bool Validate(ModelStateDictionary modelState)
        {
            RequireTripId(modelState, request.TripId, nameof(request.TripId));
            RequireValidDays(modelState, request.ValidDays, nameof(request.ValidDays));

            // The list itself is null if the client sends "recipients": null.
            if (request.Recipients is null || request.Recipients.Count == 0)
            {
                modelState.AddModelError(nameof(request.Recipients), "At least one recipient is required.");
            }
            // A recipient with "@" is meant as an email, anything else as a username.
            else if (request.Recipients.Any(recipient =>
                         string.IsNullOrWhiteSpace(recipient) ||
                         (recipient.Contains('@') && !EmailRegex.IsMatch(recipient.Trim()))))
            {
                modelState.AddModelError(nameof(request.Recipients),
                    "Every recipient must be a username or a valid email address.");
            }

            return modelState.IsValid;
        }
    }

    private static void RequireTripId(ModelStateDictionary modelState, long tripId, string key)
    {
        if (tripId <= 0)
        {
            modelState.AddModelError(key, "Trip id is required.");
        }
    }

    // Null is allowed and means the default.
    private static void RequireValidDays(ModelStateDictionary modelState, int? validDays, string key)
    {
        if (validDays is < 1 or > MaxInviteValidDays)
        {
            modelState.AddModelError(key, $"Valid days must be between 1 and {MaxInviteValidDays}.");
        }
    }

    private static void RequireTimeOrder(ModelStateDictionary modelState, TimeOnly? startTime, TimeOnly? endTime,
        string key)
    {
        // False when either time is missing. Both times are on the same date,
        // so an activity cannot continue past midnight.
        if (endTime < startTime)
        {
            modelState.AddModelError(key, TimeOrderRule);
        }
    }

    private static void RequireNotNegative(ModelStateDictionary modelState, decimal? value, string key)
    {
        if (value < 0)
        {
            modelState.AddModelError(key, $"{key} cannot be negative.");
        }
    }

    // Login accepts a username or an email, so a username must not look like an email.
    private static void RejectAtSign(ModelStateDictionary modelState, string? username, string key)
    {
        if (username?.Contains('@') == true)
        {
            modelState.AddModelError(key, UsernameRule);
        }
    }

    private static void RequireMaxLength(ModelStateDictionary modelState, string? value, int maxLength, string key)
    {
        if (value?.Trim().Length > maxLength)
        {
            modelState.AddModelError(key, $"Keep it under {maxLength} characters.");
        }
    }

    private static void Require(ModelStateDictionary modelState, string? value, string key, string message)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            modelState.AddModelError(key, message);
        }
    }
    
    private static void RequireValidLink(
        ModelStateDictionary modelState, string? link, string key)
    {
        if (string.IsNullOrWhiteSpace(link))
        {
            return;
        }
        if (!Uri.TryCreate(link, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp
                && uri.Scheme != Uri.UriSchemeHttps)
            || string.IsNullOrEmpty(uri.Host))
        {
            modelState.AddModelError(key, "A valid link is required.");
        }
    }
}
