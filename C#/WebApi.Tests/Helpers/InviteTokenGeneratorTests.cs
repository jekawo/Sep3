using System.Buffers.Text;
using WebApi.Helpers;

namespace WebApi.Tests.Helpers;

/// <summary>Tests for InviteTokenGenerator.</summary>
public class InviteTokenGeneratorTests
{
    [Fact]
    public void Generate_ReturnsADifferentTokenEveryTime() =>
        Assert.NotEqual(InviteTokenGenerator.Generate(), InviteTokenGenerator.Generate());

    [Fact]
    public void Generate_ReturnsAtLeast32RandomBytes() =>
        Assert.True(Base64Url.DecodeFromChars(InviteTokenGenerator.Generate()).Length >= 32);

    [Fact]
    public void Generate_ReturnsATokenThatIsSafeInALink() =>
        Assert.Matches("^[A-Za-z0-9_-]+$", InviteTokenGenerator.Generate());
}
