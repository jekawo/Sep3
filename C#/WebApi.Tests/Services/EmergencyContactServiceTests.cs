
using Grpc.Core;
using Tagalong.Contracts.Request;
using WebApi.Gateways.Interfaces;
using WebApi.Models;
using WebApi.Services;

namespace WebApi.Tests.Services;

/// <summary>Tests for EmergencyContactService.</summary>
public class EmergencyContactServiceTests
{
    private sealed class FakeGateway : IEmergencyContactGateway
    {
        public long RequestedTripId { get; private set; }
        public long RequestingUserId { get; private set; }
        public long AddedUserId { get; private set; }

        public List<ParticipantEmergencyContacts> Participants
        {
            get;
            set;
        } = new();

        public Exception? Error { get; set; }

        public Task<EmergencyContact> Add(
            long userId,
            string name,
            string phone,
            string? relation)
        {
            AddedUserId = userId;

            return Task.FromResult(
                new EmergencyContact(
                    userId, name, phone, relation));
        }

        public Task<List<ParticipantEmergencyContacts>> GetByTrip(
            long tripId,
            long requestingUserId)
        {
            RequestedTripId = tripId;
            RequestingUserId = requestingUserId;

            if (Error is not null)
            {
                return Task.FromException<
                    List<ParticipantEmergencyContacts>>(Error);
            }

            return Task.FromResult(Participants);
        }

        public long RequestedUserId { get; private set; }

        public List<EmergencyContact> UserContacts { get; set; } = new();

        public Task<List<EmergencyContact>> GetByUser(long userId)
        {
            RequestedUserId = userId;
            return Task.FromResult(UserContacts);
        }

        public (long UserId, string CurrentPhone, string Name, string Phone, string? Relation)? Updated
        {
            get;
            private set;
        }

        public Task<EmergencyContact> Update(
            long userId, string currentPhone, string name, string phone, string? relation)
        {
            Updated = (userId, currentPhone, name, phone, relation);
            return Task.FromResult(new EmergencyContact(userId, name, phone, relation));
        }

        public (long UserId, string Phone)? Deleted { get; private set; }

        public Task Delete(long userId, string phone)
        {
            Deleted = (userId, phone);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task GetMine_ForwardsUserIdAndMapsContacts()
    {
        var gateway = new FakeGateway
        {
            UserContacts =
            [
                new EmergencyContact(7, "Anne Haritova", "+4512345678", "Mother"),
                new EmergencyContact(7, "Mikkel Jensen", "+4540506070", null)
            ]
        };
        var service = new EmergencyContactService(gateway);

        var result = await service.GetMine(7);

        Assert.Equal(7, gateway.RequestedUserId);
        Assert.Equal(2, result.Count);
        Assert.Equal("Anne Haritova", result[0].Name);
        Assert.Equal("Mother", result[0].Relation);
        Assert.Null(result[1].Relation);
    }

    [Fact]
    public async Task GetByTrip_ForwardsCorrectIds()
    {
        var gateway = new FakeGateway();
        var service = new EmergencyContactService(gateway);

        await service.GetByTrip(3, 2);

        Assert.Equal(3L, gateway.RequestedTripId);
        Assert.Equal(2L, gateway.RequestingUserId);
    }

    [Fact]
    public async Task GetByTrip_PreservesParticipantGrouping()
    {
        var gateway = new FakeGateway
        {
            Participants = new()
            {
                new ParticipantEmergencyContacts(
                    2, "alice", new()
                    {
                        new EmergencyContact(
                            2, "Contact A", "12345678", "Mother"),
                        new EmergencyContact(
                            2, "Contact B", "12345679", null)
                    }),

                new ParticipantEmergencyContacts(
                    3, "bob", new())
            }
        };

        var service = new EmergencyContactService(gateway);

        var response = await service.GetByTrip(3, 2);

        Assert.Equal(3L, response.TripId);
        Assert.Equal(2, response.Participants.Count);

        var alice = response.Participants[0];

        Assert.Equal(2L, alice.UserId);
        Assert.Equal("alice", alice.Username);
        Assert.Equal(2, alice.Contacts.Count);
        Assert.Equal("Contact A", alice.Contacts[0].Name);
        Assert.Equal("12345678", alice.Contacts[0].Phone);
        Assert.Equal("Mother", alice.Contacts[0].Relation);

        var bob = response.Participants[1];

        Assert.Equal(3L, bob.UserId);
        Assert.Equal("bob", bob.Username);
        Assert.Empty(bob.Contacts);
    }

    [Fact]
    public async Task GetByTrip_PreservesNullRelation()
    {
        var gateway = new FakeGateway
        {
            Participants = new()
            {
                new ParticipantEmergencyContacts(
                    2, "alice", new()
                    {
                        new EmergencyContact(
                            2, "Contact A", "12345678", null)
                    })
            }
        };

        var service = new EmergencyContactService(gateway);

        var response = await service.GetByTrip(3, 2);

        Assert.Null(
            response.Participants[0].Contacts[0].Relation);
    }

    [Fact]
    public async Task GetByTrip_PreservesParticipantsWithoutContacts()
    {
        var gateway = new FakeGateway
        {
            Participants = new()
            {
                new ParticipantEmergencyContacts(
                    2, "alice", new()),

                new ParticipantEmergencyContacts(
                    3, "bob", new())
            }
        };

        var service = new EmergencyContactService(gateway);

        var response = await service.GetByTrip(3, 2);

        Assert.Equal(2, response.Participants.Count);

        Assert.All(response.Participants,
            participant => Assert.Empty(participant.Contacts));
    }

    [Theory]
    [InlineData(StatusCode.PermissionDenied)]
    [InlineData(StatusCode.NotFound)]
    [InlineData(StatusCode.Internal)]
    public async Task GetByTrip_PropagatesGatewayError(
        StatusCode statusCode)
    {
        var gateway = new FakeGateway
        {
            Error = new RpcException(
                new Status(statusCode, "Test error"))
        };

        var service = new EmergencyContactService(gateway);

        var exception = await Assert.ThrowsAsync<RpcException>(
            () => service.GetByTrip(3, 2));

        Assert.Equal(statusCode, exception.StatusCode);
    }

    [Fact]
    public async Task Add_PreservesUserIdAndTrimsText()
    {
        var gateway = new FakeGateway();
        var service = new EmergencyContactService(gateway);

        var request = new AddEmergencyContactRequest
        {
            Name = " Contact A ",
            Phone = "12345678",
            Relation = " Friend "
        };

        var response = await service.Add(2, request);

        Assert.Equal(2L, gateway.AddedUserId);
        Assert.Equal("Contact A", response.Name);
        Assert.Equal("12345678", response.Phone);
        Assert.Equal("Friend", response.Relation);
    }

    [Fact]
    public async Task Add_ConvertsEmptyRelationToNull()
    {
        var gateway = new FakeGateway();
        var service = new EmergencyContactService(gateway);

        var request = new AddEmergencyContactRequest
        {
            Name = "Contact A",
            Phone = "12345678",
            Relation = " "
        };

        var response = await service.Add(2, request);

        Assert.Null(response.Relation);
    }

    [Fact]
    public async Task Update_TrimsAndForwardsCurrentPhone()
    {
        var gateway = new FakeGateway();
        var service = new EmergencyContactService(gateway);

        var response = await service.Update(2, "+4512345678", new UpdateEmergencyContactRequest
        {
            Name = "  Anne Haritova ",
            Phone = "+4587654321",
            Relation = " "
        });

        Assert.Equal((2L, "+4512345678", "Anne Haritova", "+4587654321", (string?)null), gateway.Updated);
        Assert.Equal("Anne Haritova", response.Name);
        Assert.Null(response.Relation);
    }

    [Fact]
    public async Task Delete_ForwardsUserIdAndPhone()
    {
        var gateway = new FakeGateway();
        var service = new EmergencyContactService(gateway);

        await service.Delete(2, "+4512345678");

        Assert.Equal((2L, "+4512345678"), gateway.Deleted);
    }
}
