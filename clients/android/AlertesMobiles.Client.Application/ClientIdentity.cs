using AlertesMobiles.Client.Domain;

namespace AlertesMobiles.Client.Application;

public sealed class ClientIdentity : IClientIdentity
{
    public ClientIdentity(IClientIdStore clientIdStore)
    {
        ArgumentNullException.ThrowIfNull(clientIdStore);

        var storedClientId = clientIdStore.GetClientId();
        if (storedClientId is { } existingClientId && existingClientId.Value != Guid.Empty)
        {
            Id = existingClientId;
            return;
        }

        Id = ClientId.New();
        clientIdStore.SaveClientId(Id);
    }

    public ClientId Id { get; }
}
