
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Tagalong.Contracts.Request;
using WebApi.Extensions;

namespace WebApi.Tests.Extensions;

/// <summary>Tests for EmergencyContactValidation.</summary>
public class EmergencyContactValidationTests
{
    private static AddEmergencyContactRequest ValidRequest() =>
        new()
        {
            Name = "Test Contact",
            Phone = "+4512345678",
            Relation = "Friend"
        };

    [Theory]
    [InlineData("12345678")]
    [InlineData("+4512345678")]
    [InlineData("+45 12 34 56 78")]
    [InlineData("123456789012345")]
    public void Validate_AcceptsValidPhone(string phone)
    {
        var request = ValidRequest();
        request.Phone = phone;

        var modelState = new ModelStateDictionary();

        Assert.True(request.Validate(modelState));
        Assert.True(modelState.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("1234567")]
    [InlineData("1234567890123456")]
    [InlineData("abc123")]
    [InlineData("++4512345678")]
    [InlineData("1234-5678")]
    [InlineData("12345678\n")]
    [InlineData("１２３４５６７８")]
    public void Validate_RejectsInvalidPhone(string phone)
    {
        var request = ValidRequest();
        request.Phone = phone;

        var modelState = new ModelStateDictionary();

        Assert.False(request.Validate(modelState));
        Assert.Contains(nameof(request.Phone), modelState.Keys);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public void Validate_RejectsEmptyName(string name)
    {
        var request = ValidRequest();
        request.Name = name;

        var modelState = new ModelStateDictionary();

        Assert.False(request.Validate(modelState));
        Assert.Contains(nameof(request.Name), modelState.Keys);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(100, true)]
    [InlineData(101, false)]
    public void Validate_ChecksNameLength(
        int length, bool expected)
    {
        var request = ValidRequest();
        request.Name = new string('A', length);

        var modelState = new ModelStateDictionary();

        Assert.Equal(expected, request.Validate(modelState));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("Mother")]
    public void Validate_AllowsOptionalRelation(string? relation)
    {
        var request = ValidRequest();
        request.Relation = relation;

        var modelState = new ModelStateDictionary();

        Assert.True(request.Validate(modelState));
    }

    [Theory]
    [InlineData(50, true)]
    [InlineData(51, false)]
    public void Validate_ChecksRelationLength(
        int length, bool expected)
    {
        var request = ValidRequest();
        request.Relation = new string('A', length);

        var modelState = new ModelStateDictionary();

        Assert.Equal(expected, request.Validate(modelState));
    }

    [Fact]
    public void Validate_ReportsMultipleInvalidFields()
    {
        var request = new AddEmergencyContactRequest();
        var modelState = new ModelStateDictionary();

        Assert.False(request.Validate(modelState));
        Assert.Contains(nameof(request.Name), modelState.Keys);
        Assert.Contains(nameof(request.Phone), modelState.Keys);
    }
}
