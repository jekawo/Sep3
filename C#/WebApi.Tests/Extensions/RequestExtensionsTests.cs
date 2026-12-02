using Microsoft.AspNetCore.Mvc.ModelBinding;
using Tagalong.Contracts.Request;
using WebApi.Extensions;
using WebApi.Models.Trips;
using WebApi.Services;

namespace WebApi.Tests.Extensions;

// [Fact] is a single test. [Theory] runs the same test once for every [InlineData] line.
public class RequestExtensionsTests
{
    private const string ValidPassword = "Abc12!";

    // xUnit creates a new instance of the class for every test, so each test starts with no errors.
    private readonly ModelStateDictionary _modelState = new();

    private static readonly TimeOnly Noon = new(12, 0);

    private static CreateUserRequest ValidUser() =>
        new() { Username = "alice", Password = ValidPassword, Email = "alice@example.com" };

    private static CreateTripRequest ValidTrip() => new()
    {
        Title = "Summer",
        Destination = "Rome",
        StartDate = new DateOnly(2030, 7, 1),
        EndDate = new DateOnly(2030, 7, 8)
    };

    private void AssertOnlyError(bool valid, string key)
    {
        Assert.False(valid);
        Assert.Equal(key, Assert.Single(_modelState.Keys));
    }

    // CreateUserRequest

    [Fact]
    public void CreateUser_AcceptsValidRequest() => Assert.True(ValidUser().Validate(_modelState));

    [Fact]
    public void CreateUser_ReportsEveryMissingField()
    {
        Assert.False(new CreateUserRequest().Validate(_modelState));
        Assert.Equal(["Email", "Password", "Username"], _modelState.Keys.Order());
    }

    [Theory]
    [InlineData("Ab1!x")] // too short
    [InlineData("abc12!")] // no uppercase letter
    [InlineData("ABC12!")] // no lowercase letter
    [InlineData("Abcde!")] // no digit
    [InlineData("Abc123")] // no symbol
    [InlineData("Abc 12")] // a space is not a symbol
    [InlineData("      ")]
    public void CreateUser_RejectsWeakPassword(string password)
    {
        var request = ValidUser();
        request.Password = password;

        AssertOnlyError(request.Validate(_modelState), nameof(request.Password));
    }

    [Theory]
    [InlineData("alice")]
    [InlineData("alice@example")]
    [InlineData("@example.com")]
    [InlineData("alice@@example.com")]
    [InlineData("al ice@example.com")]
    public void CreateUser_RejectsInvalidEmail(string email)
    {
        var request = ValidUser();
        request.Email = email;

        AssertOnlyError(request.Validate(_modelState), nameof(request.Email));
    }

    [Fact]
    public void CreateUser_RejectsAtSignInUsername()
    {
        var request = ValidUser();
        request.Username = "alice@example.com";

        AssertOnlyError(request.Validate(_modelState), nameof(request.Username));
    }

    // UpdateUserRequest

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void UpdateUser_AllowsEmptyOptionalFields(string? empty)
    {
        var request = new UpdateUserRequest
        {
            PreviousPassword = ValidPassword, Username = empty, Password = empty, Email = empty
        };

        Assert.True(request.Validate(_modelState));
    }

    [Fact]
    public void UpdateUser_RequiresPreviousPassword()
    {
        var request = new UpdateUserRequest { Email = "alice@example.com" };

        AssertOnlyError(request.Validate(_modelState), nameof(request.PreviousPassword));
    }

    [Fact]
    public void UpdateUser_RejectsWeakNewPassword()
    {
        var request = new UpdateUserRequest { PreviousPassword = ValidPassword, Password = "weak" };

        AssertOnlyError(request.Validate(_modelState), nameof(request.Password));
    }

    [Fact]
    public void UpdateUser_RejectsInvalidNewEmail()
    {
        var request = new UpdateUserRequest { PreviousPassword = ValidPassword, Email = "nope" };

        AssertOnlyError(request.Validate(_modelState), nameof(request.Email));
    }

    [Fact]
    public void UpdateUser_RejectsAtSignInNewUsername()
    {
        var request = new UpdateUserRequest { PreviousPassword = ValidPassword, Username = "al@ce" };

        AssertOnlyError(request.Validate(_modelState), nameof(request.Username));
    }

    // LoginRequest

    [Theory]
    [InlineData("alice")]
    [InlineData("alice@example.com")]
    public void Login_AcceptsUsernameOrEmailWithoutPasswordStrengthRules(string usernameOrEmail)
    {
        var request = new LoginRequest { UsernameOrEmail = usernameOrEmail, Password = "x" };

        Assert.True(request.Validate(_modelState));
    }

    [Fact]
    public void Login_RequiresUsernameOrEmailAndPassword()
    {
        Assert.False(new LoginRequest().Validate(_modelState));
        Assert.Equal(["Password", "UsernameOrEmail"], _modelState.Keys.Order());
    }

    // RefreshTokenRequest

    [Fact]
    public void RefreshToken_AcceptsToken() =>
        Assert.True(new RefreshTokenRequest { RefreshToken = "token" }.Validate(_modelState));

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void RefreshToken_RequiresToken(string? token)
    {
        var request = new RefreshTokenRequest { RefreshToken = token! };

        AssertOnlyError(request.Validate(_modelState), nameof(request.RefreshToken));
    }

    // CreateTripRequest

    [Fact]
    public void CreateTrip_AcceptsValidRequest() => Assert.True(ValidTrip().Validate(_modelState));

    [Fact]
    public void CreateTrip_AcceptsOneDayTrip()
    {
        var request = ValidTrip();
        request.EndDate = request.StartDate;

        Assert.True(request.Validate(_modelState));
    }

    [Fact]
    public void CreateTrip_OnlyTitleIsRequired() =>
        Assert.True(new CreateTripRequest { Title = "Summer" }.Validate(_modelState));

    [Fact]
    public void CreateTrip_RequiresTitle()
    {
        var request = ValidTrip();
        request.Title = " ";

        AssertOnlyError(request.Validate(_modelState), nameof(request.Title));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CreateTrip_AcceptsOnlyOneOfTheDates(bool onlyStart)
    {
        var request = ValidTrip();

        if (onlyStart)
        {
            request.EndDate = null;
        }
        else
        {
            request.StartDate = null;
        }

        Assert.True(request.Validate(_modelState));
    }

    [Fact]
    public void CreateTrip_RejectsEndBeforeStart()
    {
        var request = ValidTrip();
        request.EndDate = request.StartDate!.Value.AddDays(-1);

        AssertOnlyError(request.Validate(_modelState), nameof(request.EndDate));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(2500)]
    public void CreateTrip_BudgetIsOptionalAndNotNegative(int? budget)
    {
        var request = ValidTrip();
        request.Budget = budget;

        Assert.True(request.Validate(_modelState));
    }

    [Fact]
    public void CreateTrip_RejectsNegativeBudget()
    {
        var request = ValidTrip();
        request.Budget = -1;

        AssertOnlyError(request.Validate(_modelState), nameof(request.Budget));
    }

    // SetBudgetRequest

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(1200)]
    public void SetBudget_AcceptsNoBudgetZeroAndPositive(int? budget) =>
        Assert.True(new SetBudgetRequest { Budget = budget }.Validate(_modelState));

    [Fact]
    public void SetBudget_RejectsNegativeBudget()
    {
        var request = new SetBudgetRequest { Budget = -1 };

        AssertOnlyError(request.Validate(_modelState), nameof(request.Budget));
    }

    // CreateActivityRequest

    [Fact]
    public void CreateActivity_OnlyTitleIsRequired()
    {
        var request = new CreateActivityRequest { Title = "Tour" };

        Assert.True(request.Validate(_modelState));
    }

    [Fact]
    public void CreateActivity_RequiresTitle()
    {
        var request = new CreateActivityRequest { Title = " " };

        AssertOnlyError(request.Validate(_modelState), nameof(request.Title));
    }

    [Fact]
    public void CreateActivity_RejectsEndBeforeStart()
    {
        var request = new CreateActivityRequest
        {
            Title = "Tour", StartTime = Noon, EndTime = Noon.AddMinutes(-1)
        };

        AssertOnlyError(request.Validate(_modelState), nameof(request.EndTime));
    }

    [Fact]
    public void CreateActivity_RejectsNegativePrice()
    {
        var request = new CreateActivityRequest { Title = "Tour", PricePerPerson = -0.01m };

        AssertOnlyError(request.Validate(_modelState), nameof(request.PricePerPerson));
    }

    // UpdateActivityRequest

    [Fact]
    public void UpdateActivity_AcceptsEmptyRequest() =>
        Assert.True(new UpdateActivityRequest().Validate(_modelState));

    [Fact]
    public void UpdateActivity_RejectsEndBeforeStart()
    {
        var request = new UpdateActivityRequest { StartTime = Noon, EndTime = Noon.AddMinutes(-1) };

        AssertOnlyError(request.Validate(_modelState), nameof(request.EndTime));
    }

    [Fact]
    public void UpdateActivity_RejectsNegativePrice()
    {
        var request = new UpdateActivityRequest { PricePerPerson = -1 };

        AssertOnlyError(request.Validate(_modelState), nameof(request.PricePerPerson));
    }

    [Theory]
    [InlineData(null, -1, ServiceStatus.Invalid)] // new end before the stored start
    [InlineData(2, null, ServiceStatus.Invalid)] // new start after the stored end
    [InlineData(null, 0, ServiceStatus.Success)] // ending when it starts is allowed
    [InlineData(2, 3, ServiceStatus.Success)] // moving both past the stored times
    [InlineData(null, null, ServiceStatus.Success)]
    public void UpdateActivity_ValidatesTimesAgainstStoredActivity(int? startHours, int? endHours,
        ServiceStatus expected)
    {
        var stored = new TripActivity
        {
            Title = "Tour", StartTime = Noon, EndTime = Noon.AddHours(1), SuggestedBy = new Participant(1, "alice")
        };
        // Attributes cannot hold TimeOnly values, so the data gives hours relative to Noon.
        // "is { } start" means "is not null, and call the value start".
        var request = new UpdateActivityRequest
        {
            StartTime = startHours is { } start ? Noon.AddHours(start) : null,
            EndTime = endHours is { } end ? Noon.AddHours(end) : null
        };

        Assert.Equal(expected, request.ValidateAgainst(stored).Status);
    }

    // CreateInviteLinkRequest

    [Fact]
    public void CreateInviteLink_ValidDaysIsOptional() =>
        Assert.True(new CreateInviteLinkRequest { TripId = 1 }.Validate(_modelState));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void CreateInviteLink_RequiresTripId(long tripId)
    {
        var request = new CreateInviteLinkRequest { TripId = tripId };

        AssertOnlyError(request.Validate(_modelState), nameof(request.TripId));
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(365, true)]
    [InlineData(0, false)]
    [InlineData(366, false)]
    public void CreateInviteLink_LimitsValidDays(int validDays, bool expected)
    {
        var request = new CreateInviteLinkRequest { TripId = 1, ValidDays = validDays };

        Assert.Equal(expected, request.Validate(_modelState));
    }

    // AcceptInviteLinkRequest

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void AcceptInviteLink_RequiresToken(string? token)
    {
        var request = new AcceptInviteLinkRequest { Token = token! };

        AssertOnlyError(request.Validate(_modelState), nameof(request.Token));
    }

    // CreateDirectInviteRequest

    [Fact]
    public void CreateDirectInvite_AcceptsUsernamesAndEmails()
    {
        var request = new CreateDirectInviteRequest { TripId = 1, Recipients = ["bob", " carol@example.com "] };

        Assert.True(request.Validate(_modelState));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("carol@")]
    [InlineData("carol@example")]
    public void CreateDirectInvite_RejectsInvalidRecipient(string recipient)
    {
        var request = new CreateDirectInviteRequest { TripId = 1, Recipients = ["bob", recipient] };

        AssertOnlyError(request.Validate(_modelState), nameof(request.Recipients));
    }

    [Fact]
    public void CreateDirectInvite_RequiresARecipient()
    {
        var request = new CreateDirectInviteRequest { TripId = 1 };

        AssertOnlyError(request.Validate(_modelState), nameof(request.Recipients));
    }

    [Fact]
    public void CreateDirectInvite_RejectsNullRecipientList()
    {
        var request = new CreateDirectInviteRequest { TripId = 1, Recipients = null! };

        AssertOnlyError(request.Validate(_modelState), nameof(request.Recipients));
    }

    [Fact]
    public void CreateDirectInvite_ChecksTripIdAndValidDays()
    {
        var request = new CreateDirectInviteRequest { Recipients = ["bob"], ValidDays = 0 };

        Assert.False(request.Validate(_modelState));
        Assert.Equal(["TripId", "ValidDays"], _modelState.Keys.Order());
    }
}
