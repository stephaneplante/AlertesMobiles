using AlertesMobiles.Client.Application;
using AlertesMobiles.Client.Domain;
using Xunit;

namespace AlertesMobiles.Client.Tests;

public sealed class ClientIdentityTests
{
    [Fact]
    public void Constructor_WhenNoClientIdIsStored_GeneratesAndPersistsOne()
    {
        var store = new InMemoryClientIdStore();

        var identity = new ClientIdentity(store);

        Assert.NotEqual(Guid.Empty, identity.Id.Value);
        Assert.Equal(identity.Id, store.ClientId);
    }

    [Fact]
    public void Constructor_WhenClientIdIsStored_ReusesIt()
    {
        var clientId = ClientId.New();
        var store = new InMemoryClientIdStore { ClientId = clientId };

        var identity = new ClientIdentity(store);

        Assert.Equal(clientId, identity.Id);
        Assert.Equal(clientId, store.ClientId);
    }

    [Fact]
    public void Constructor_WhenStoredClientIdIsEmpty_GeneratesAndPersistsOne()
    {
        var store = new InMemoryClientIdStore { ClientId = default };

        var identity = new ClientIdentity(store);

        Assert.NotEqual(Guid.Empty, identity.Id.Value);
        Assert.Equal(identity.Id, store.ClientId);
    }

    [Fact]
    public void Constructor_WhenCreatedAgainWithSameStore_ReusesPersistedClientId()
    {
        var store = new InMemoryClientIdStore();
        var firstIdentity = new ClientIdentity(store);

        var secondIdentity = new ClientIdentity(store);

        Assert.Equal(firstIdentity.Id, secondIdentity.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-guid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public void ClientId_TryParse_WhenValueIsNotAValidNonEmptyUuid_ReturnsFalse(string value)
    {
        Assert.False(ClientId.TryParse(value, out _));
    }

    [Fact]
    public void ClientId_TryParse_WhenValueIsValidUuid_ReturnsCanonicalClientId()
    {
        var expected = Guid.NewGuid();

        var parsed = ClientId.TryParse(expected.ToString("D"), out var clientId);

        Assert.True(parsed);
        Assert.Equal(expected, clientId.Value);
        Assert.Equal(expected.ToString("D"), clientId.ToString());
    }

    private sealed class InMemoryClientIdStore : IClientIdStore
    {
        public ClientId? ClientId { get; set; }

        public ClientId? GetClientId() => ClientId;

        public void SaveClientId(ClientId clientId) => ClientId = clientId;
    }
}
