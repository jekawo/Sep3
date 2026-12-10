
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;
using WebApi.Controllers;
using WebApi.Services.Interfaces;

namespace WebApi.Tests.Controllers;

public class EmergencyContactsControllerTests
{
    private sealed class FakeService : IEmergencyContactService
    {
        public long RequestedTripId { get; private set; }
        public long RequestingUserId { get; private set; }
        public bool GetCalled { get; private set; }

        public Task<EmergencyContactDto> Add(
            long userId, AddEmergencyContactRequest request)
        {
            return Task.FromResult(
                new EmergencyContactDto(
                    request.Name,
                    request.Phone,
                    request.Relation));
        }

        public Task<TripEmergencyContactsResponse> GetByTrip(
            long tripId, long requestingUserId)
        {
            GetCalled = true;
            RequestedTripId = tripId;
            RequestingUserId = requestingUserId;

            return Task.FromResult(
                new TripEmergencyContactsResponse(
                    tripId, new()));
        }

        public long MineUserId { get; private set; }

        public Task<List<EmergencyContactDto>> GetMine(long userId)
        {
            MineUserId = userId;

            return Task.FromResult(new List<EmergencyContactDto>
            {
                new("Anne Haritova", "+4512345678", "Mother")
            });
        }
    }

    [Fact]
    public async Task GetMine_ReturnsContactsOfAuthenticatedUser()
    {
        var service = new FakeService();
        var controller = CreateController(service);

        var result = await controller.GetMyEmergencyContacts();

        var ok = Assert.IsType<OkObjectResult>(result);
        var contacts = Assert.IsType<List<EmergencyContactDto>>(ok.Value);
        Assert.Single(contacts);
        Assert.Equal(2L, service.MineUserId);
    }

    private static EmergencyContactsController CreateController(
        FakeService service)
    {
        return new EmergencyContactsController(service)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(
                        new ClaimsIdentity(
                            new[]
                            {
                                new Claim(
                                    ClaimTypes.NameIdentifier,
                                    "2")
                            },
                            "TestAuthentication"))
                }
            }
        };
    }

    [Fact]
    public void Controller_RequiresAuthorization()
    {
        Assert.True(Attribute.IsDefined(
            typeof(EmergencyContactsController),
            typeof(AuthorizeAttribute)));
    }

    [Fact]
    public async Task GetTrip_ReturnsOkResponse()
    {
        var service = new FakeService();
        var controller = CreateController(service);

        var result =
            await controller.GetTripEmergencyContacts(3);

        var ok = Assert.IsType<OkObjectResult>(result);

        var response =
            Assert.IsType<TripEmergencyContactsResponse>(ok.Value);

        Assert.Equal(3L, response.TripId);
    }

    [Fact]
    public async Task GetTrip_UsesAuthenticatedUserId()
    {
        var service = new FakeService();
        var controller = CreateController(service);

        await controller.GetTripEmergencyContacts(3);

        Assert.Equal(2L, service.RequestingUserId);
        Assert.Equal(3L, service.RequestedTripId);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    public async Task GetTrip_RejectsInvalidTripId(long tripId)
    {
        var service = new FakeService();
        var controller = CreateController(service);

        var result =
            await controller.GetTripEmergencyContacts(tripId);

        Assert.IsType<UnprocessableEntityObjectResult>(result);

        Assert.False(service.GetCalled);
    }
}
