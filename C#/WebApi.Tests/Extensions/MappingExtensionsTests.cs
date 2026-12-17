using System.Globalization;
using WebApi.Extensions;
using WebApi.Models.Trips;
using Proto = Tagalong.Grpc;

namespace WebApi.Tests.Extensions;

/// <summary>Tests for MappingExtensions.</summary>
public class MappingExtensionsTests
{
    private static ActivityCreation FullActivity() => new(
        1, "Tour", "Old town", "https://example.com", new DateOnly(2030, 7, 2), new TimeOnly(9, 5), new TimeOnly(11, 0),
        "Rome", 25.50m, "Culture");

    [Fact]
    public void ActivityCreation_SendsDatesAndTimesAsText()
    {
        var request = FullActivity().ToProto(7);

        Assert.Equal(7, request.RequestingUserId);
        Assert.Equal("2030-07-02", request.Date);
        Assert.Equal("09:05:00", request.StartTime);
        Assert.Equal("11:00:00", request.EndTime);
        Assert.Equal(25.50, request.PricePerPerson);
    }

    // Danish formatting uses other separators, which the data server would not understand.
    [Fact]
    public void ActivityCreation_FormatDoesNotDependOnTheServerLanguage()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("da-DK");

        try
        {
            Assert.Equal("09:05:00", FullActivity().ToProto(7).StartTime);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void ActivityCreation_SendsMissingValuesAsEmpty()
    {
        var request = new ActivityCreation(1, "Tour", null, null, null, null, null, null, null, null).ToProto(7);

        Assert.Equal("", request.Description);
        Assert.Equal("", request.Date);
        Assert.Equal("", request.StartTime);
        Assert.False(request.HasPricePerPerson);
    }

    [Fact]
    public void Activity_ReadsEmptyValuesAsNull()
    {
        var model = new Proto.Activity { Id = 1, Title = "Tour" }.ToModel();

        Assert.Null(model.Description);
        Assert.Null(model.Link);
        Assert.Null(model.Date);
        Assert.Null(model.StartTime);
        Assert.Null(model.PricePerPerson);
    }
    
    [Fact]
    public void Activity_ReadsLink()
    {
        var model = new Proto.Activity
        {
            Title = "Tour",
            Link = "https://example.com"
        }.ToModel();

        Assert.Equal("https://example.com", model.Link);
    }
    
    [Fact]
    public void ActivityUpdate_SendsLink()
    {
        var activity = new TripActivity
        {
            Id = 1,
            Title = "Tour",
            Link = "https://example.com",
            SuggestedBy = new Participant(7, "alice")
        };

        var request = activity.ToProto(7);

        Assert.Equal("https://example.com", request.Link);
    }
    
    [Fact]
    public void ActivityUpdate_SendsMissingValuesAsEmpty()
    {
        var activity = new TripActivity
        {
            Id = 1,
            Title = "Tour",
            SuggestedBy = new Participant(7, "alice")
        };

        var request = activity.ToProto(7);

        Assert.Equal("", request.Description);
        Assert.Equal("", request.Link);
        Assert.Equal("", request.Location);
        Assert.Equal("", request.Category);
        Assert.Equal("", request.Date);
        Assert.Equal("", request.StartTime);
        Assert.Equal("", request.EndTime);
        Assert.False(request.HasPricePerPerson);
    }
    
    [Fact]
    public void ActivityUpdate_SendsDatesAndTimesAsText()
    {
        var activity = new TripActivity
        {
            Id = 1,
            Title = "Tour",
            Date = new DateOnly(2030, 7, 2),
            StartTime = new TimeOnly(9, 5),
            EndTime = new TimeOnly(11, 0),
            PricePerPerson = 25.50m,
            SuggestedBy = new Participant(7, "alice")
        };

        var request = activity.ToProto(7);

        Assert.Equal(7, request.RequestingUserId);
        Assert.Equal(1, request.ActivityId);
        Assert.Equal("2030-07-02", request.Date);
        Assert.Equal("09:05:00", request.StartTime);
        Assert.Equal("11:00:00", request.EndTime);
        Assert.True(request.HasPricePerPerson);
        Assert.Equal(25.50, request.PricePerPerson);
    }

    [Theory]
    [InlineData("09:05")]
    [InlineData("09:05:00")]
    public void Activity_ReadsTimesWithAndWithoutSeconds(string time)
    {
        var model = new Proto.Activity { Title = "Tour", StartTime = time }.ToModel();

        Assert.Equal(new TimeOnly(9, 5), model.StartTime);
    }

    [Fact]
    public void Activity_KeepsAPriceOfZero()
    {
        var model = new Proto.Activity { Title = "Tour", PricePerPerson = 0 }.ToModel();

        Assert.Equal(0m, model.PricePerPerson);
    }

    [Fact]
    public void ActivityWithVotes_OnlyCountsUpvotes()
    {
        var activity = new Proto.ActivityWithVotes
        {
            Activity = new Proto.Activity { Title = "Tour" },
            Votes = new Proto.ActivityVotes
            {
                Votes =
                {
                    new Proto.VoteInfo { UserId = 1, Username = "alice", Value = Proto.VoteValue.Up },
                    new Proto.VoteInfo { UserId = 2, Username = "bob", Value = Proto.VoteValue.Down }
                }
            }
        };

        Assert.Equal(new Participant(1, "alice"), Assert.Single(activity.ToModel().Upvoters));
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public void ActivityResponse_TellsWhetherTheCallerHasVoted(long userId, bool expected)
    {
        var activity = new TripActivity
        {
            Title = "Tour",
            SuggestedBy = new Participant(2, "bob"),
            Upvoters = [new Participant(1, "alice")]
        };

        var response = activity.ToResponse(userId);

        Assert.Equal(1, response.VoteCount);
        Assert.Equal(expected, response.HasCurrentUserVoted);
    }
    
    [Fact]
    public void ActivityResponse_ContainsLink()
    {
        var activity = new TripActivity
        {
            Title = "Tour",
            Link = "https://example.com",
            SuggestedBy = new Participant(7, "alice")
        };

        var response = activity.ToResponse(7);

        Assert.Equal("https://example.com", response.Link);
    }

    [Fact]
    public void TripCreation_LeavesOutAMissingBudget()
    {
        var request = new TripCreation(
            "Summer", null, "Rome", new DateOnly(2030, 7, 1), new DateOnly(2030, 7, 8), null, 7).ToProto();

        Assert.False(request.HasBudget);
        Assert.Equal("2030-07-01", request.StartDate);
    }

    [Fact]
    public void TripCreation_SendsMissingOptionalFieldsAsEmpty()
    {
        var request = new TripCreation("Summer", null, null, null, null, null, 7).ToProto();

        Assert.Equal("", request.Destination);
        Assert.Equal("", request.StartDate);
        Assert.Equal("", request.EndDate);
    }

    [Fact]
    public void Trip_ReadsBudgetAndMembers()
    {
        var trip = new Proto.Trip
        {
            Title = "Summer",
            Budget = 1234.56,
            CreatedBy = 1,
            Members = { new Proto.Member { UserId = 1, Username = "alice" } }
        }.ToModel();

        Assert.Equal(1234.56m, trip.Budget);
        Assert.Null(trip.StartDate);
        Assert.Equal(new Participant(1, "alice"), Assert.Single(trip.Participants));
    }
}
