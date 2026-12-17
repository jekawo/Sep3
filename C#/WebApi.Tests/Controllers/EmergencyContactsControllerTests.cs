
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

/// <summary>Tests for EmergencyContactsController.</summary>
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

        public string? UpdatedPhone { get; private set; }

        public Task<EmergencyContactDto> Update(
            long userId, string currentPhone, UpdateEmergencyContactRequest request)
        {
            UpdatedPhone = currentPhone;
            return Task.FromResult(new EmergencyContactDto(request.Name, request.Phone, request.Relation));
        }

        public (long UserId, string Phone)? Deleted { get; private set; }

        public Task Delete(long userId, string phone)
        {
            Deleted = (userId, phone);
            return Task.CompletedTask;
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

    [Fact]
    public async Task Update_ReturnsUpdatedContact()
    {
        var service = new FakeService();
        var controller = CreateController(service);

        var result = await controller.UpdateEmergencyContact("+4512345678", new UpdateEmergencyContactRequest
        {
            Name = "Anne Haritova",
            Phone = "+4587654321"
        });

        var ok = Assert.IsType<OkObjectResult>(result);
        var contact = Assert.IsType<EmergencyContactDto>(ok.Value);
        Assert.Equal("+4587654321", contact.Phone);
        Assert.Equal("+4512345678", service.UpdatedPhone);
    }

    [Fact]
    public async Task Update_RejectsInvalidPhone()
    {
        var service = new FakeService();
        var controller = CreateController(service);

        var result = await controller.UpdateEmergencyContact("+4512345678", new UpdateEmergencyContactRequest
        {
            Name = "Anne Haritova",
            Phone = "123"
        });

        Assert.IsType<UnprocessableEntityObjectResult>(result);
        Assert.Null(service.UpdatedPhone);
    }

    [Fact]
    public async Task Delete_UsesAuthenticatedUserId()
    {
        var service = new FakeService();
        var controller = CreateController(service);

        var result = await controller.DeleteEmergencyContact("+4512345678");

        Assert.IsType<NoContentResult>(result);
        Assert.Equal((2L, "+4512345678"), service.Deleted);
    }
}
