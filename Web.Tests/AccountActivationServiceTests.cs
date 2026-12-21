// File: AccountActivationServiceTests.cs
// Purpose: Verifies activation-code issuing, hashing, expiry and attempt limits.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Web.Identity;
using ElementalSynthesis.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class AccountActivationServiceTests
{
    [Test]
    public async Task IssueCodeAsync_StoresOnlyAHashWithExpiry()
    {
        var fixture = CreateFixture();

        var code = await fixture.Service.IssueCodeAsync(fixture.User);

        Assert.That(code, Does.Match("^[0-9]{6}$"));
        Assert.That(fixture.User.ActivationCodeHash, Is.Not.Null.And.Not.EqualTo(code));
        Assert.That(fixture.User.ActivationCodeExpiresAt, Is.GreaterThan(DateTimeOffset.UtcNow));
        Assert.That(fixture.User.ActivationAttempts, Is.Zero);
    }

    [Test]
    public async Task ActivateAsync_CorrectCode_ActivatesAccount()
    {
        var fixture = CreateFixture();
        var code = await fixture.Service.IssueCodeAsync(fixture.User);

        var result = await fixture.Service.ActivateAsync(fixture.User.Email!, code);

        Assert.That(result.Outcome, Is.EqualTo(ActivationOutcome.Success));
        Assert.That(fixture.User.EmailConfirmed, Is.True);
        Assert.That(fixture.User.ActivationCodeHash, Is.Null);
        Assert.That(fixture.User.ActivationCodeExpiresAt, Is.Null);
        Assert.That(fixture.User.ActivationAttempts, Is.Zero);
    }

    [Test]
    public async Task ActivateAsync_WrongCode_IncrementsAttemptsAndKeepsAccountInactive()
    {
        var fixture = CreateFixture();
        var code = await fixture.Service.IssueCodeAsync(fixture.User);

        var result = await fixture.Service.ActivateAsync(fixture.User.Email!, DifferentCode(code));

        Assert.That(result.Outcome, Is.EqualTo(ActivationOutcome.InvalidCode));
        Assert.That(result.AttemptsRemaining,
            Is.EqualTo(AccountActivationService.MaxAttempts - 1));
        Assert.That(fixture.User.EmailConfirmed, Is.False);
        Assert.That(fixture.User.ActivationAttempts, Is.EqualTo(1));
    }

    [Test]
    public async Task ActivateAsync_ExpiredCode_ReturnsExpired()
    {
        var fixture = CreateFixture();
        var code = await fixture.Service.IssueCodeAsync(fixture.User);
        fixture.User.ActivationCodeExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1);

        var result = await fixture.Service.ActivateAsync(fixture.User.Email!, code);

        Assert.That(result.Outcome, Is.EqualTo(ActivationOutcome.Expired));
        Assert.That(fixture.User.EmailConfirmed, Is.False);
    }

    [Test]
    public async Task ActivateAsync_AfterMaxAttempts_ReturnsTooManyAttempts()
    {
        var fixture = CreateFixture();
        var code = await fixture.Service.IssueCodeAsync(fixture.User);
        fixture.User.ActivationAttempts = AccountActivationService.MaxAttempts;

        var result = await fixture.Service.ActivateAsync(fixture.User.Email!, code);

        Assert.That(result.Outcome, Is.EqualTo(ActivationOutcome.TooManyAttempts));
        Assert.That(fixture.User.EmailConfirmed, Is.False);
    }

    [Test]
    public async Task ActivateAsync_AlreadyConfirmed_ReturnsAlreadyActive()
    {
        var fixture = CreateFixture();
        fixture.User.EmailConfirmed = true;

        var result = await fixture.Service.ActivateAsync(fixture.User.Email!, "123456");

        Assert.That(result.Outcome, Is.EqualTo(ActivationOutcome.AlreadyActive));
    }

    [Test]
    public async Task ActivateAsync_UnknownEmail_ReturnsInvalidCode()
    {
        var fixture = CreateFixture();

        var result = await fixture.Service.ActivateAsync("missing@example.com", "123456");

        Assert.That(result.Outcome, Is.EqualTo(ActivationOutcome.InvalidCode));
    }

    [Test]
    public async Task ActivateAsync_NoPendingCode_ReturnsInvalidCode()
    {
        var fixture = CreateFixture();

        var result = await fixture.Service.ActivateAsync(fixture.User.Email!, "123456");

        Assert.That(result.Outcome, Is.EqualTo(ActivationOutcome.InvalidCode));
    }

    [Test]
    public async Task IssueCodeAsync_SecondCall_ReplacesPreviousCode()
    {
        var fixture = CreateFixture();
        var first = await fixture.Service.IssueCodeAsync(fixture.User);
        var second = await fixture.Service.IssueCodeAsync(fixture.User);

        var firstResult = await fixture.Service.ActivateAsync(fixture.User.Email!, first);
        var secondResult = await fixture.Service.ActivateAsync(fixture.User.Email!, second);

        if (first == second)
        {
            Assert.Pass("The random codes collided, so the replacement cannot be distinguished.");
        }

        Assert.That(firstResult.Outcome, Is.EqualTo(ActivationOutcome.InvalidCode));
        Assert.That(secondResult.Outcome, Is.EqualTo(ActivationOutcome.Success));
    }

    private static string DifferentCode(string code) => code == "000000" ? "000001" : "000000";

    private static Fixture CreateFixture()
    {
        var store = new InMemoryUserStore();
        var user = new ApplicationUser
        {
            UserName = "player@example.com",
            Email = "player@example.com",
            NormalizedUserName = "PLAYER@EXAMPLE.COM",
            NormalizedEmail = "PLAYER@EXAMPLE.COM"
        };
        store.Seed(user);

        var hasher = new PasswordHasher<ApplicationUser>();
        var userManager = new UserManager<ApplicationUser>(
            store,
            Options.Create(new IdentityOptions()),
            hasher,
            Array.Empty<IUserValidator<ApplicationUser>>(),
            Array.Empty<IPasswordValidator<ApplicationUser>>(),
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            new ServiceCollection().BuildServiceProvider(),
            NullLogger<UserManager<ApplicationUser>>.Instance);

        return new Fixture(new AccountActivationService(userManager, hasher), user);
    }

    private sealed record Fixture(AccountActivationService Service, ApplicationUser User);

    /// <summary>Minimal user store covering what activation touches.</summary>
    private sealed class InMemoryUserStore : IUserEmailStore<ApplicationUser>
    {
        private readonly Dictionary<string, ApplicationUser> _users = new(StringComparer.Ordinal);

        public void Seed(ApplicationUser user) => _users[user.Id] = user;

        public Task<IdentityResult> CreateAsync(ApplicationUser user, CancellationToken cancellationToken)
        {
            _users[user.Id] = user;
            return Task.FromResult(IdentityResult.Success);
        }

        public Task<IdentityResult> DeleteAsync(ApplicationUser user, CancellationToken cancellationToken)
        {
            _users.Remove(user.Id);
            return Task.FromResult(IdentityResult.Success);
        }

        public Task<ApplicationUser?> FindByIdAsync(string userId, CancellationToken cancellationToken) =>
            Task.FromResult(_users.GetValueOrDefault(userId));

        public Task<ApplicationUser?> FindByNameAsync(string normalizedUserName, CancellationToken cancellationToken) =>
            Task.FromResult(_users.Values.FirstOrDefault(user => user.NormalizedUserName == normalizedUserName));

        public Task<string?> GetNormalizedUserNameAsync(ApplicationUser user, CancellationToken cancellationToken) =>
            Task.FromResult(user.NormalizedUserName);

        public Task<string> GetUserIdAsync(ApplicationUser user, CancellationToken cancellationToken) =>
            Task.FromResult(user.Id);

        public Task<string?> GetUserNameAsync(ApplicationUser user, CancellationToken cancellationToken) =>
            Task.FromResult(user.UserName);

        public Task SetNormalizedUserNameAsync(ApplicationUser user, string? normalizedName, CancellationToken cancellationToken)
        {
            user.NormalizedUserName = normalizedName;
            return Task.CompletedTask;
        }

        public Task SetUserNameAsync(ApplicationUser user, string? userName, CancellationToken cancellationToken)
        {
            user.UserName = userName;
            return Task.CompletedTask;
        }

        public Task<IdentityResult> UpdateAsync(ApplicationUser user, CancellationToken cancellationToken)
        {
            _users[user.Id] = user;
            return Task.FromResult(IdentityResult.Success);
        }

        public Task<ApplicationUser?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken) =>
            Task.FromResult(_users.Values.FirstOrDefault(user => user.NormalizedEmail == normalizedEmail));

        public Task<string?> GetEmailAsync(ApplicationUser user, CancellationToken cancellationToken) =>
            Task.FromResult(user.Email);

        public Task<bool> GetEmailConfirmedAsync(ApplicationUser user, CancellationToken cancellationToken) =>
            Task.FromResult(user.EmailConfirmed);

        public Task<string?> GetNormalizedEmailAsync(ApplicationUser user, CancellationToken cancellationToken) =>
            Task.FromResult(user.NormalizedEmail);

        public Task SetEmailAsync(ApplicationUser user, string? email, CancellationToken cancellationToken)
        {
            user.Email = email;
            return Task.CompletedTask;
        }

        public Task SetEmailConfirmedAsync(ApplicationUser user, bool confirmed, CancellationToken cancellationToken)
        {
            user.EmailConfirmed = confirmed;
            return Task.CompletedTask;
        }

        public Task SetNormalizedEmailAsync(ApplicationUser user, string? normalizedEmail, CancellationToken cancellationToken)
        {
            user.NormalizedEmail = normalizedEmail;
            return Task.CompletedTask;
        }

        public void Dispose()
        {
        }
    }
}
