// File: PlayerContextTests.cs
// Purpose: Verifies how the signed-in player is resolved for a scope.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Web.Services;
using Microsoft.AspNetCore.Http;
using NUnit.Framework;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class PlayerContextTests
{
    [Test]
    public void UserId_HttpContextUser_ReturnsNameIdentifier()
    {
        var accessor = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext
            {
                User = FakeAuthenticationStateProvider.CreateUser("http-user")
            }
        };
        var context = new PlayerContext(
            new FakeAuthenticationStateProvider(FakeAuthenticationStateProvider.CreateUser("circuit-user")),
            accessor);

        Assert.That(context.UserId, Is.EqualTo("http-user"));
    }

    [Test]
    public void UserId_NoHttpContext_UsesAuthenticationState()
    {
        var context = new PlayerContext(
            new FakeAuthenticationStateProvider(FakeAuthenticationStateProvider.CreateUser("circuit-user")),
            new HttpContextAccessor());

        Assert.That(context.UserId, Is.EqualTo("circuit-user"));
    }

    [Test]
    public void UserId_Anonymous_Throws()
    {
        var context = new PlayerContext(
            new FakeAuthenticationStateProvider(FakeAuthenticationStateProvider.CreateUser(null)),
            new HttpContextAccessor());

        Assert.Throws<InvalidOperationException>(() => _ = context.UserId);
    }

    [Test]
    public void UserId_CalledTwice_ResolvesOnce()
    {
        var accessor = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext
            {
                User = FakeAuthenticationStateProvider.CreateUser("http-user")
            }
        };
        var context = new PlayerContext(
            new FakeAuthenticationStateProvider(FakeAuthenticationStateProvider.CreateUser(null)),
            accessor);

        var first = context.UserId;

        accessor.HttpContext = new DefaultHttpContext
        {
            User = FakeAuthenticationStateProvider.CreateUser("other-user")
        };

        Assert.That(context.UserId, Is.EqualTo(first));
    }
}
