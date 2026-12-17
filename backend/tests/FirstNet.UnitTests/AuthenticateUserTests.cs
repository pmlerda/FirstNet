using FirstNet.Application.UseCases.Authentication;
using FirstNet.Application.Common.Results;
using FirstNet.Application.Ports;
using FirstNet.Domain;
using Xunit;
namespace FirstNet.UnitTests;

public sealed class AuthenticateUserTests
{
    private static readonly User Admin = new(Guid.NewGuid(), "admin", "hash-del-puerto", "Administrador");

    [Fact]
    public async Task Valid_credentials_return_public_user_without_password_hash()
    {
        var result = await new AuthenticateUser(new StubUsers(Admin), new StubPasswords(true)).ExecuteAsync("admin", "admin");
        Assert.Equal(AuthenticationStatus.Success, result.Status);
        Assert.Equal(new AuthenticatedUser(Admin.Id, "admin", "Administrador"), result.User);
    }

    [Theory]
    [InlineData(null, "admin")]
    [InlineData("admin", null)]
    [InlineData("", "admin")]
    [InlineData("admin", "")]
    [InlineData("  ", "admin")]
    [InlineData("admin", "  ")]
    public async Task Empty_credentials_are_rejected_before_accessing_storage(string? username, string? password)
    {
        var repo = new StubUsers(Admin);
        var result = await new AuthenticateUser(repo, new StubPasswords(true)).ExecuteAsync(username, password);
        Assert.Equal(AuthenticationStatus.InvalidInput, result.Status);
        Assert.Null(result.User);
        Assert.Equal(0, repo.Calls);
    }

    [Theory]
    [InlineData(101, 5)]
    [InlineData(5, 201)]
    public async Task Oversized_credentials_are_rejected(int usernameLength, int passwordLength)
    {
        var result = await new AuthenticateUser(new StubUsers(Admin), new StubPasswords(true))
            .ExecuteAsync(new string('a', usernameLength), new string('b', passwordLength));
        Assert.Equal(AuthenticationStatus.InvalidInput, result.Status);
        Assert.Null(result.User);
    }

    [Fact]
    public async Task Wrong_password_returns_invalid_credentials()
    {
        var result = await new AuthenticateUser(new StubUsers(Admin), new StubPasswords(false)).ExecuteAsync("admin", "wrong");
        Assert.Equal(AuthenticationStatus.InvalidCredentials, result.Status);
        Assert.Null(result.User);
    }

    [Fact]
    public async Task Unknown_user_does_not_invoke_password_verification()
    {
        var passwords = new StubPasswords(true);
        var result = await new AuthenticateUser(new StubUsers(null), passwords).ExecuteAsync("unknown", "admin");
        Assert.Equal(AuthenticationStatus.InvalidCredentials, result.Status);
        Assert.Null(result.User);
        Assert.Equal(0, passwords.Calls);
    }

    [Fact]
    public async Task Cancellation_is_forwarded_to_repository()
    {
        using var cancellation = new CancellationTokenSource();
        var repo = new StubUsers(Admin);
        await new AuthenticateUser(repo, new StubPasswords(true)).ExecuteAsync("admin", "admin", cancellation.Token);
        Assert.Equal(cancellation.Token, repo.LastToken);
    }

    [Fact]
    public async Task Cancelled_request_does_not_access_storage()
    {
        var repo = new StubUsers(Admin);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new AuthenticateUser(repo, new StubPasswords(true)).ExecuteAsync("admin", "admin", new CancellationToken(true)));
        Assert.Equal(0, repo.Calls);
    }

    [Fact]
    public async Task Storage_failure_is_not_reported_as_bad_credentials()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new AuthenticateUser(new FailingUsers(), new StubPasswords(true)).ExecuteAsync("admin", "admin"));
    }

    private sealed class StubUsers(User? user) : IUserRepository
    {
        public int Calls { get; private set; }
        public CancellationToken LastToken { get; private set; }
        public Task<User?> FindByUsernameAsync(string username, CancellationToken cancellationToken = default)
        {
            Calls++; LastToken = cancellationToken;
            return Task.FromResult(user);
        }
    }
    private sealed class StubPasswords(bool valid) : IPasswordService
    {
        public int Calls { get; private set; }
        public string Hash(User user, string password) => throw new NotSupportedException();
        public bool Verify(User user, string password) { Calls++; return valid; }
    }
    private sealed class FailingUsers : IUserRepository
    {
        public Task<User?> FindByUsernameAsync(string username, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("Storage no disponible");
    }
}
